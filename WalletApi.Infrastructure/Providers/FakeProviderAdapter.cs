using Microsoft.Extensions.Logging;
using WalletApi.Application.Interfaces;
using WalletApi.Domain.Enums;

namespace WalletApi.Infrastructure.Providers;

/// <summary>
/// Fake BaaS provider adapter — simulates a real payments provider.
/// Replace with real SDK implementation (e.g. Sila, Moov, Treasury Prime).
/// </summary>
public class FakeProviderAdapter : IPaymentsProviderAdapter
{
    private readonly ILogger<FakeProviderAdapter> _logger;
    private static readonly Random _rng = new();

    public ProviderType ProviderType => ProviderType.Fake;

    public FakeProviderAdapter(ILogger<FakeProviderAdapter> logger)
    {
        _logger = logger;
    }

    public Task<CreateCustomerResult> CreateCustomerAsync(CreateCustomerRequest request)
    {
        _logger.LogInformation("[FakeProvider] CreateCustomer for {Email} | Partner: {Partner}",
            request.Email, request.PartnerId);

        var externalId = $"fake_cust_{Guid.NewGuid():N}";
        return Task.FromResult(new CreateCustomerResult(true, externalId));
    }

    public Task<GetBalanceResult> GetBalanceAsync(string externalCustomerId, string? externalWalletId)
    {
        _logger.LogInformation("[FakeProvider] GetBalance for customer {CustomerId}", externalCustomerId);
        var fakeBalance = Math.Round((decimal)(_rng.NextDouble() * 10000), 2);
        return Task.FromResult(new GetBalanceResult(true, fakeBalance));
    }

    public async Task<CreateWithdrawIntentResult> CreateWithdrawIntentAsync(CreateWithdrawIntentRequest request)
    {
        _logger.LogInformation("[FakeProvider] CreateWithdrawIntent {Amount} for customer {CustomerId}",
            request.Amount, request.ExternalCustomerId);

        // Simulate async processing delay
        await Task.Delay(50);

        var intentId = $"fake_intent_{Guid.NewGuid():N}";

        // 90% success rate simulation
        var success = _rng.NextDouble() > 0.1;
        return new CreateWithdrawIntentResult(success, intentId, success ? "pending" : "failed",
            success ? null : "Simulated provider error");
    }

    public Task<HandleWebhookResult> HandleWebhookAsync(string eventType, string payloadJson)
    {
        _logger.LogInformation("[FakeProvider] HandleWebhook event: {EventType}", eventType);

        var newStatus = eventType switch
        {
            "transfer.settled" => "Settled",
            "transfer.failed" => "Failed",
            "transfer.pending" => "Pending",
            _ => "Unknown"
        };

        return Task.FromResult(new HandleWebhookResult(true, null, newStatus));
    }
}
