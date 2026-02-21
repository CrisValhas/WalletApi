using WalletApi.Domain.Enums;

namespace WalletApi.Domain.Entities;

public class CategoryBreakdown
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MonthlySummaryId { get; set; }
    public TransactionCategory Category { get; set; }
    public decimal Amount { get; set; }

    // Navigation
    public MonthlySummary MonthlySummary { get; set; } = default!;
}
