using Microsoft.AspNetCore.Mvc;
using WalletApi.Application.Interfaces;
using WalletApi.Domain.Entities;
using WalletApi.Domain.Enums;
using WalletApi.Infrastructure.Data;

namespace WalletApi.Api.Controllers;

/// <summary>BaaS provider webhooks (mode B)</summary>
[Tags("Providers")]
public class ProviderController : ApiBaseController
{
    private readonly IEnumerable<IPaymentsProviderAdapter> _adapters;
    private readonly AppDbContext _db;
    private readonly ILogger<ProviderController> _logger;

    public ProviderController(
        IEnumerable<IPaymentsProviderAdapter> adapters,
        AppDbContext db,
        ILogger<ProviderController> logger)
    {
        _adapters = adapters;
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Receive webhook events from a provider.
    /// provider: fake | sila | treasury | moov
    /// </summary>
    [HttpPost("providers/webhooks/{provider}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> ReceiveWebhook(string provider)
    {
        if (!Enum.TryParse<ProviderType>(provider, ignoreCase: true, out var providerType))
            return BadRequest(new { error = $"Unknown provider: {provider}" });

        // Read raw payload
        using var sr = new StreamReader(Request.Body);
        var payload = await sr.ReadToEndAsync();

        var eventType = Request.Headers.TryGetValue("x-event-type", out var et)
                        ? et.ToString()
                        : "unknown";

        // Store event
        var webhookEvent = new WebhookEvent
        {
            Id = Guid.NewGuid(),
            Provider = providerType,
            EventType = eventType,
            PayloadJson = string.IsNullOrEmpty(payload) ? "{}" : payload,
            ReceivedAt = DateTime.UtcNow
        };

        _db.WebhookEvents.Add(webhookEvent);
        await _db.SaveChangesAsync();

        // Dispatch to adapter
        var adapter = _adapters.FirstOrDefault(a => a.ProviderType == providerType);
        if (adapter != null)
        {
            var result = await adapter.HandleWebhookAsync(eventType, webhookEvent.PayloadJson);
            webhookEvent.ProcessedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("Webhook {EventType} processed by {Provider}: {@Result}",
                eventType, providerType, result);
        }
        else
        {
            _logger.LogWarning("No adapter found for provider {Provider}", providerType);
        }

        return Ok(new { eventId = webhookEvent.Id, status = "received" });
    }
}
