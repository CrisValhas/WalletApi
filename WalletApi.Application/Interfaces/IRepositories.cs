using WalletApi.Domain.Entities;

namespace WalletApi.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetByEmailAsync(string email, string partnerId);
    Task<User?> GetByEmailGlobalAsync(string email);
    Task AddAsync(User user);
    Task UpdateAsync(User user);
    Task<bool> ExistsAsync(string email, string partnerId);
}

public interface IWalletRepository
{
    Task<Wallet?> GetByUserIdAsync(Guid userId);
    Task<List<Transaction>> GetTransactionsAsync(Guid walletId, int limit = 20, DateTime? from = null, DateTime? to = null, string? category = null);
    Task AddAsync(Wallet wallet);
    Task UpdateAsync(Wallet wallet);
    Task AddTransactionAsync(Transaction transaction);
    Task UpdateTransactionAsync(Transaction transaction);
}

public interface IPartnerRepository
{
    Task<Partner?> GetByIdAsync(string id);
    Task<List<Partner>> GetAllAsync();
    Task UpdateAsync(Partner partner);
}

public interface IMonthlySummaryRepository
{
    Task<MonthlySummary?> GetAsync(Guid userId, string partnerId, string month);
    Task<List<MonthlySummary>> GetByUserAsync(Guid userId, string partnerId);
    Task AddAsync(MonthlySummary summary);
    Task UpdateAsync(MonthlySummary summary);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenAsync(string token);
    Task AddAsync(RefreshToken token);
    Task RevokeAsync(string token);
    Task RevokeAllForUserAsync(Guid userId);
}

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog log);
}

public interface IProviderAccountRepository
{
    Task<ProviderAccount?> GetByUserAndProviderAsync(Guid userId, string partnerId);
    Task AddAsync(ProviderAccount account);
    Task UpdateAsync(ProviderAccount account);
}

public interface IWebhookEventRepository
{
    Task AddAsync(WebhookEvent evt);
    Task UpdateAsync(WebhookEvent evt);
    Task<WebhookEvent?> GetByIdAsync(Guid id);
}
