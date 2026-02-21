namespace WalletApi.Domain.Entities;

public class MonthlySummary
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string PartnerId { get; set; } = "default";
    public string Month { get; set; } = default!; // YYYY-MM
    public decimal Income { get; set; }
    public decimal Expenses { get; set; }
    public decimal Savings { get; set; }

    // Navigation
    public ICollection<CategoryBreakdown> Breakdowns { get; set; } = new List<CategoryBreakdown>();
    public ICollection<Recommendation> Recommendations { get; set; } = new List<Recommendation>();
}
