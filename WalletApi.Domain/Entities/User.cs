using WalletApi.Domain.Enums;

namespace WalletApi.Domain.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public UserRole Role { get; set; } = UserRole.EndUser;
    public string PartnerId { get; set; } = "default";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Partner Partner { get; set; } = default!;
    public Wallet? Wallet { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
