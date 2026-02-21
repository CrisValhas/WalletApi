using WalletApi.Application.DTOs.Expense;
using WalletApi.Application.Interfaces;

namespace WalletApi.Application.Services;

public interface IExpenseService
{
    Task<List<string>> GetMonthsAsync(Guid userId, string partnerId);
    Task<MonthlySummaryResponse> GetSummaryAsync(Guid userId, string partnerId, string month);
}

public class ExpenseService : IExpenseService
{
    private readonly IMonthlySummaryRepository _summaries;

    public ExpenseService(IMonthlySummaryRepository summaries)
    {
        _summaries = summaries;
    }

    public async Task<List<string>> GetMonthsAsync(Guid userId, string partnerId)
    {
        var all = await _summaries.GetByUserAsync(userId, partnerId);
        return all.OrderByDescending(m => m.Month).Select(m => m.Month).ToList();
    }

    public async Task<MonthlySummaryResponse> GetSummaryAsync(Guid userId, string partnerId, string month)
    {
        var summary = await _summaries.GetAsync(userId, partnerId, month)
                      ?? throw new KeyNotFoundException($"No summary found for month '{month}'.");

        var totalExpenses = summary.Expenses == 0 ? 1 : summary.Expenses;

        var breakdown = summary.Breakdowns.Select(b => new CategoryBreakdownDto(
            b.Category.ToString(),
            b.Amount,
            Math.Round(b.Amount / totalExpenses * 100, 1)
        )).OrderByDescending(b => b.Amount).ToList();

        // Build trend: get all months for this user and build sorted data
        var allMonths = await _summaries.GetByUserAsync(userId, partnerId);
        var trend = allMonths
            .OrderBy(m => m.Month)
            .Select(m => new TrendPointDto(m.Month, m.Income, m.Expenses, m.Savings))
            .ToList();

        var recommendations = summary.Recommendations.Select(r => new RecommendationDto(
            r.Title, r.Detail, r.Severity.ToString()
        )).ToList();

        var savingsRate = summary.Income == 0 ? 0 : Math.Round(summary.Savings / summary.Income * 100, 1);

        return new MonthlySummaryResponse(
            summary.Month,
            summary.Income,
            summary.Expenses,
            summary.Savings,
            savingsRate,
            breakdown,
            trend,
            recommendations
        );
    }
}
