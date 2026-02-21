using WalletApi.Domain.Enums;

namespace WalletApi.Application.Interfaces;

public interface IPaymentsProviderAdapter
{
    ProviderType ProviderType { get; }
    Task<CreateCustomerResult> CreateCustomerAsync(CreateCustomerRequest request);
    Task<GetBalanceResult> GetBalanceAsync(string externalCustomerId, string? externalWalletId);
    Task<CreateWithdrawIntentResult> CreateWithdrawIntentAsync(CreateWithdrawIntentRequest request);
    Task<HandleWebhookResult> HandleWebhookAsync(string eventType, string payloadJson);
}

public record CreateCustomerRequest(
    string PartnerId,
    string Email,
    string? ExternalRef = null);

public record CreateCustomerResult(
    bool Success,
    string ExternalCustomerId,
    string? Error = null);

public record GetBalanceResult(
    bool Success,
    decimal Balance,
    string Currency = "USD",
    string? Error = null);

public record CreateWithdrawIntentRequest(
    string ExternalCustomerId,
    string? ExternalWalletId,
    decimal Amount,
    string Description,
    string Currency = "USD");

public record CreateWithdrawIntentResult(
    bool Success,
    string? IntentId,
    string Status = "pending",
    string? Error = null);

public record HandleWebhookResult(
    bool Success,
    string? TransactionId = null,
    string? NewStatus = null,
    string? Error = null);
