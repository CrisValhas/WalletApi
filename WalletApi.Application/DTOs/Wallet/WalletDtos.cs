using System.ComponentModel.DataAnnotations;

namespace WalletApi.Application.DTOs.Wallet;

public record WalletResponse(
    Guid WalletId,
    decimal Balance,
    decimal AnnualInterestRate,
    decimal ComputedInterest,
    WalletInfo WalletInfo,
    List<TransactionDto> LastTransactions
);

public record WalletInfo(
    Guid UserId,
    string Email,
    string PartnerId,
    DateTime CreatedAt
);

public record TransactionDto(
    Guid Id,
    decimal Amount,
    string Type,
    string Category,
    string Description,
    string Status,
    DateTime OccurredAt
);

public record DepositRequest(
    [Required, Range(0.01, double.MaxValue, ErrorMessage = "Amount must be positive")]
    decimal Amount,
    string Description = "",
    string? Category = null
);

public record WithdrawRequest(
    [Required, Range(0.01, double.MaxValue, ErrorMessage = "Amount must be positive")]
    decimal Amount,
    string Description = "",
    string? Category = null
);

public record TransactionListRequest(
    int Limit = 20,
    DateTime? From = null,
    DateTime? To = null,
    string? Category = null
);

public record CreateTransactionRequest(
    [Required] Guid WalletId,
    [Required, Range(0.01, double.MaxValue)] decimal Amount,
    [Required] string Type,
    string Category = "Uncategorized",
    string Description = ""
);
