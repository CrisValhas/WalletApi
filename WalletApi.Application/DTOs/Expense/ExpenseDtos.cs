namespace WalletApi.Application.DTOs.Expense;

public record MonthlySummaryResponse(
    string Month,
    decimal Income,
    decimal Expenses,
    decimal Savings,
    decimal SavingsRate,
    List<CategoryBreakdownDto> BreakdownByCategory,
    List<TrendPointDto> TrendLineData,
    List<RecommendationDto> Recommendations
);

public record CategoryBreakdownDto(
    string Category,
    decimal Amount,
    decimal Percentage
);

public record TrendPointDto(
    string Month,
    decimal Income,
    decimal Expenses,
    decimal Savings
);

public record RecommendationDto(
    string Title,
    string Detail,
    string Severity
);

public record MonthListResponse(
    List<string> Months
);
