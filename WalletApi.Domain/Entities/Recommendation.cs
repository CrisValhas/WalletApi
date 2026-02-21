using WalletApi.Domain.Enums;

namespace WalletApi.Domain.Entities;

public class Recommendation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MonthlySummaryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public Severity Severity { get; set; } = Severity.Info;

    // Navigation
    public MonthlySummary MonthlySummary { get; set; } = default!;
}
