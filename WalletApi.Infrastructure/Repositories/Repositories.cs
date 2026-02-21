using Microsoft.EntityFrameworkCore;
using WalletApi.Application.Interfaces;
using WalletApi.Domain.Entities;
using WalletApi.Domain.Enums;
using WalletApi.Infrastructure.Data;

namespace WalletApi.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;
    public UserRepository(AppDbContext db) => _db = db;

    public Task<User?> GetByIdAsync(Guid id) =>
        _db.Users.Include(u => u.Partner).FirstOrDefaultAsync(u => u.Id == id);

    public Task<User?> GetByEmailAsync(string email, string partnerId) =>
        _db.Users.Include(u => u.Partner)
                 .FirstOrDefaultAsync(u => u.Email == email && u.PartnerId == partnerId);

    public Task<User?> GetByEmailGlobalAsync(string email) =>
        _db.Users.Include(u => u.Partner).FirstOrDefaultAsync(u => u.Email == email);

    public async Task AddAsync(User user)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(User user)
    {
        _db.Users.Update(user);
        await _db.SaveChangesAsync();
    }

    public Task<bool> ExistsAsync(string email, string partnerId) =>
        _db.Users.AnyAsync(u => u.Email == email && u.PartnerId == partnerId);
}

public class PartnerRepository : IPartnerRepository
{
    private readonly AppDbContext _db;
    public PartnerRepository(AppDbContext db) => _db = db;

    public Task<Partner?> GetByIdAsync(string id) =>
        _db.Partners.FirstOrDefaultAsync(p => p.Id == id);

    public Task<List<Partner>> GetAllAsync() =>
        _db.Partners.ToListAsync();

    public async Task UpdateAsync(Partner partner)
    {
        _db.Partners.Update(partner);
        await _db.SaveChangesAsync();
    }
}

public class WalletRepository : IWalletRepository
{
    private readonly AppDbContext _db;
    public WalletRepository(AppDbContext db) => _db = db;

    public Task<Wallet?> GetByUserIdAsync(Guid userId) =>
        _db.Wallets.Include(w => w.Transactions).FirstOrDefaultAsync(w => w.UserId == userId);

    public async Task<List<Transaction>> GetTransactionsAsync(Guid walletId, int limit = 20, DateTime? from = null, DateTime? to = null, string? category = null)
    {
        var query = _db.Transactions.Where(t => t.WalletId == walletId);

        if (from.HasValue) query = query.Where(t => t.OccurredAt >= from.Value);
        if (to.HasValue) query = query.Where(t => t.OccurredAt <= to.Value);

        if (!string.IsNullOrEmpty(category) && Enum.TryParse<TransactionCategory>(category, ignoreCase: true, out var cat))
            query = query.Where(t => t.Category == cat);

        return await query.OrderByDescending(t => t.OccurredAt).Take(limit).ToListAsync();
    }

    public async Task AddAsync(Wallet wallet)
    {
        _db.Wallets.Add(wallet);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(Wallet wallet)
    {
        _db.Wallets.Update(wallet);
        await _db.SaveChangesAsync();
    }

    public async Task AddTransactionAsync(Transaction transaction)
    {
        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateTransactionAsync(Transaction transaction)
    {
        _db.Transactions.Update(transaction);
        await _db.SaveChangesAsync();
    }
}

public class MonthlySummaryRepository : IMonthlySummaryRepository
{
    private readonly AppDbContext _db;
    public MonthlySummaryRepository(AppDbContext db) => _db = db;

    public Task<MonthlySummary?> GetAsync(Guid userId, string partnerId, string month) =>
        _db.MonthlySummaries
           .Include(m => m.Breakdowns)
           .Include(m => m.Recommendations)
           .FirstOrDefaultAsync(m => m.UserId == userId && m.PartnerId == partnerId && m.Month == month);

    public Task<List<MonthlySummary>> GetByUserAsync(Guid userId, string partnerId) =>
        _db.MonthlySummaries
           .Include(m => m.Breakdowns)
           .Include(m => m.Recommendations)
           .Where(m => m.UserId == userId && m.PartnerId == partnerId)
           .OrderByDescending(m => m.Month)
           .ToListAsync();

    public async Task AddAsync(MonthlySummary summary)
    {
        _db.MonthlySummaries.Add(summary);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(MonthlySummary summary)
    {
        _db.MonthlySummaries.Update(summary);
        await _db.SaveChangesAsync();
    }
}

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _db;
    public RefreshTokenRepository(AppDbContext db) => _db = db;

    public Task<RefreshToken?> GetByTokenAsync(string token) =>
        _db.RefreshTokens.Include(rt => rt.User).FirstOrDefaultAsync(rt => rt.Token == token);

    public async Task AddAsync(RefreshToken token)
    {
        _db.RefreshTokens.Add(token);
        await _db.SaveChangesAsync();
    }

    public async Task RevokeAsync(string token)
    {
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(rt => rt.Token == token);
        if (stored != null)
        {
            stored.IsRevoked = true;
            await _db.SaveChangesAsync();
        }
    }

    public async Task RevokeAllForUserAsync(Guid userId)
    {
        var tokens = await _db.RefreshTokens.Where(rt => rt.UserId == userId && !rt.IsRevoked).ToListAsync();
        tokens.ForEach(t => t.IsRevoked = true);
        await _db.SaveChangesAsync();
    }
}

public class AuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _db;
    public AuditLogRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(AuditLog log)
    {
        _db.AuditLogs.Add(log);
        await _db.SaveChangesAsync();
    }
}

public class ProviderAccountRepository : IProviderAccountRepository
{
    private readonly AppDbContext _db;
    public ProviderAccountRepository(AppDbContext db) => _db = db;

    public Task<ProviderAccount?> GetByUserAndProviderAsync(Guid userId, string partnerId) =>
        _db.ProviderAccounts.FirstOrDefaultAsync(p => p.UserId == userId && p.PartnerId == partnerId);

    public async Task AddAsync(ProviderAccount account)
    {
        _db.ProviderAccounts.Add(account);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(ProviderAccount account)
    {
        _db.ProviderAccounts.Update(account);
        await _db.SaveChangesAsync();
    }
}

public class WebhookEventRepository : IWebhookEventRepository
{
    private readonly AppDbContext _db;
    public WebhookEventRepository(AppDbContext db) => _db = db;

    public Task<WebhookEvent?> GetByIdAsync(Guid id) =>
        _db.WebhookEvents.FindAsync(id).AsTask();

    public async Task AddAsync(WebhookEvent evt)
    {
        _db.WebhookEvents.Add(evt);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(WebhookEvent evt)
    {
        _db.WebhookEvents.Update(evt);
        await _db.SaveChangesAsync();
    }
}
