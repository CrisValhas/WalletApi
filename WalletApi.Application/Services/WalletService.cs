using WalletApi.Application.DTOs.Wallet;
using WalletApi.Application.Interfaces;
using WalletApi.Domain.Entities;
using WalletApi.Domain.Enums;

namespace WalletApi.Application.Services;

public interface IWalletService
{
    Task<WalletResponse> GetWalletAsync(Guid userId, string partnerId);
    Task<TransactionDto> DepositAsync(Guid userId, string partnerId, DepositRequest request);
    Task<TransactionDto> WithdrawAsync(Guid userId, string partnerId, WithdrawRequest request);
    Task<List<TransactionDto>> GetTransactionsAsync(Guid userId, TransactionListRequest query);
    Task<TransactionDto> CreateTransactionAsync(Guid requestedByUserId, CreateTransactionRequest request);
}

public class WalletService : IWalletService
{
    private readonly IWalletRepository _wallets;
    private readonly IUserRepository _users;
    private readonly IPartnerRepository _partners;
    private readonly IAuditLogRepository _auditLogs;
    private readonly IEnumerable<IPaymentsProviderAdapter> _providerAdapters;

    public WalletService(
        IWalletRepository wallets,
        IUserRepository users,
        IPartnerRepository partners,
        IAuditLogRepository auditLogs,
        IEnumerable<IPaymentsProviderAdapter> providerAdapters)
    {
        _wallets = wallets;
        _users = users;
        _partners = partners;
        _auditLogs = auditLogs;
        _providerAdapters = providerAdapters;
    }

    public async Task<WalletResponse> GetWalletAsync(Guid userId, string partnerId)
    {
        var wallet = await _wallets.GetByUserIdAsync(userId)
                     ?? throw new KeyNotFoundException("Wallet not found.");

        var user = await _users.GetByIdAsync(userId)
                   ?? throw new KeyNotFoundException("User not found.");

        var lastTransactions = await _wallets.GetTransactionsAsync(wallet.Id, 10);

        var computedInterest = wallet.Balance * wallet.AnnualInterestRate;

        return new WalletResponse(
            wallet.Id,
            wallet.Balance,
            wallet.AnnualInterestRate,
            Math.Round(computedInterest, 2),
            new WalletInfo(user.Id, user.Email, user.PartnerId, wallet.CreatedAt),
            lastTransactions.Select(MapTransactionDto).ToList()
        );
    }

    public async Task<TransactionDto> DepositAsync(Guid userId, string partnerId, DepositRequest request)
    {
        var wallet = await _wallets.GetByUserIdAsync(userId)
                     ?? throw new KeyNotFoundException("Wallet not found.");

        var category = ParseCategory(request.Category);
        var tx = new Transaction
        {
            Id = Guid.NewGuid(),
            WalletId = wallet.Id,
            Amount = request.Amount,
            Type = TransactionType.In,
            Category = category == TransactionCategory.Uncategorized ? TransactionCategory.Income : category,
            Description = request.Description,
            Status = TransactionStatus.Settled,
            OccurredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        wallet.Balance += request.Amount;
        await _wallets.UpdateAsync(wallet);
        await _wallets.AddTransactionAsync(tx);

        await _auditLogs.AddAsync(new AuditLog
        {
            PartnerId = partnerId,
            UserId = userId,
            Action = "WALLET_DEPOSIT",
            MetaJson = $"{{\"amount\":{request.Amount},\"txId\":\"{tx.Id}\"}}"
        });

        return MapTransactionDto(tx);
    }

    public async Task<TransactionDto> WithdrawAsync(Guid userId, string partnerId, WithdrawRequest request)
    {
        var wallet = await _wallets.GetByUserIdAsync(userId)
                     ?? throw new KeyNotFoundException("Wallet not found.");

        var partner = await _partners.GetByIdAsync(partnerId);
        var settings = partner?.GetSettings();
        var isBaas = settings?.Mode?.ToUpper() == "BAAS";

        if (!isBaas && wallet.Balance < request.Amount)
            throw new InvalidOperationException("Insufficient balance.");

        var category = ParseCategory(request.Category);
        var status = isBaas ? TransactionStatus.Pending : TransactionStatus.Settled;

        var tx = new Transaction
        {
            Id = Guid.NewGuid(),
            WalletId = wallet.Id,
            Amount = request.Amount,
            Type = TransactionType.Out,
            Category = category == TransactionCategory.Uncategorized ? TransactionCategory.Other : category,
            Description = request.Description,
            Status = status,
            OccurredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        if (!isBaas)
        {
            wallet.Balance -= request.Amount;
            await _wallets.UpdateAsync(wallet);
        }

        await _wallets.AddTransactionAsync(tx);

        // BaaS mode: call provider adapter
        if (isBaas)
        {
            var adapter = _providerAdapters.FirstOrDefault(a => a.ProviderType == ProviderType.Fake);
            if (adapter != null)
            {
                _ = adapter.CreateWithdrawIntentAsync(new(
                    ExternalCustomerId: userId.ToString(),
                    ExternalWalletId: wallet.Id.ToString(),
                    Amount: request.Amount,
                    Description: request.Description
                ));
            }
        }

        await _auditLogs.AddAsync(new AuditLog
        {
            PartnerId = partnerId,
            UserId = userId,
            Action = "WALLET_WITHDRAW",
            MetaJson = $"{{\"amount\":{request.Amount},\"txId\":\"{tx.Id}\",\"status\":\"{status}\"}}"
        });

        return MapTransactionDto(tx);
    }

    public async Task<List<TransactionDto>> GetTransactionsAsync(Guid userId, TransactionListRequest query)
    {
        var wallet = await _wallets.GetByUserIdAsync(userId)
                     ?? throw new KeyNotFoundException("Wallet not found.");

        var transactions = await _wallets.GetTransactionsAsync(
            wallet.Id, query.Limit, query.From, query.To, query.Category);

        return transactions.Select(MapTransactionDto).ToList();
    }

    public async Task<TransactionDto> CreateTransactionAsync(Guid requestedByUserId, CreateTransactionRequest request)
    {
        var wallet = await _wallets.GetByUserIdAsync(requestedByUserId)
                     ?? throw new KeyNotFoundException("Wallet not found for user.");

        if (!Enum.TryParse<TransactionType>(request.Type, ignoreCase: true, out var txType))
            throw new ArgumentException($"Invalid transaction type: {request.Type}");

        var category = ParseCategory(request.Category);

        var tx = new Transaction
        {
            Id = Guid.NewGuid(),
            WalletId = wallet.Id,
            Amount = request.Amount,
            Type = txType,
            Category = category,
            Description = request.Description,
            Status = TransactionStatus.Settled,
            OccurredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        if (txType == TransactionType.In) wallet.Balance += request.Amount;
        else wallet.Balance -= request.Amount;

        await _wallets.UpdateAsync(wallet);
        await _wallets.AddTransactionAsync(tx);

        return MapTransactionDto(tx);
    }

    private static TransactionDto MapTransactionDto(Transaction tx) => new(
        tx.Id,
        tx.Amount,
        tx.Type.ToString(),
        tx.Category.ToString(),
        tx.Description,
        tx.Status.ToString(),
        tx.OccurredAt
    );

    private static TransactionCategory ParseCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category)) return TransactionCategory.Uncategorized;
        return Enum.TryParse<TransactionCategory>(category, ignoreCase: true, out var cat)
            ? cat
            : TransactionCategory.Uncategorized;
    }
}
