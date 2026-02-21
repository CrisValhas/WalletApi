using WalletApi.Domain.Enums;

namespace WalletApi.Domain.Entities;

public class ProviderAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PartnerId { get; set; } = "default";
    public ProviderType Provider { get; set; } = ProviderType.Fake;
    public string ExternalCustomerId { get; set; } = string.Empty;
    public string? ExternalWalletId { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
