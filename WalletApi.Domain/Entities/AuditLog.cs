namespace WalletApi.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PartnerId { get; set; } = "default";
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string MetaJson { get; set; } = "{}";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
