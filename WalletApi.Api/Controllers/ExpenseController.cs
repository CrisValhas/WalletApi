using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WalletApi.Application.DTOs.Expense;
using WalletApi.Application.Services;

namespace WalletApi.Api.Controllers;

/// <summary>Expense analytics: monthly summaries, breakdowns, trends, recommendations</summary>
[Tags("Expense")]
[Authorize]
public class ExpenseController : ApiBaseController
{
    private readonly IExpenseService _expense;

    public ExpenseController(IExpenseService expense) => _expense = expense;

    /// <summary>List available months with expense data for the current user</summary>
    [HttpGet("expense/months")]
    [ProducesResponseType(typeof(List<string>), 200)]
    public async Task<IActionResult> GetMonths()
    {
        var months = await _expense.GetMonthsAsync(CurrentUserId, PartnerId);
        return Ok(months);
    }

    /// <summary>
    /// Get full monthly summary: income, expenses, savings, breakdown by category, trend, recommendations.
    /// query param: month=YYYY-MM (defaults to current month if omitted)
    /// </summary>
    [HttpGet("expense/summary")]
    [ProducesResponseType(typeof(MonthlySummaryResponse), 200)]
    public async Task<IActionResult> GetSummary([FromQuery] string? month = null)
    {
        var targetMonth = month ?? DateTime.UtcNow.ToString("yyyy-MM");
        try
        {
            var result = await _expense.GetSummaryAsync(CurrentUserId, PartnerId, targetMonth);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>Import transactions from CSV (stub — returns 202 Accepted)</summary>
    [HttpPost("expense/import/csv")]
    [ProducesResponseType(202)]
    public IActionResult ImportCsv(IFormFile file)
    {
        // TODO: implement CSV parsing and transaction creation
        return Accepted(new { message = "CSV import queued (stub implementation).", fileName = file?.FileName });
    }
}
