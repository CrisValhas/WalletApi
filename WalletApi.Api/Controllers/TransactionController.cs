using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WalletApi.Application.DTOs.Wallet;
using WalletApi.Application.Services;

namespace WalletApi.Api.Controllers;

/// <summary>Transaction listing and creation (admin/demo)</summary>
[Tags("Transactions")]
[Authorize]
public class TransactionController : ApiBaseController
{
    private readonly IWalletService _wallet;

    public TransactionController(IWalletService wallet) => _wallet = wallet;

    /// <summary>List transactions with optional filters: limit, from, to, category</summary>
    [HttpGet("transactions")]
    [ProducesResponseType(typeof(List<TransactionDto>), 200)]
    public async Task<IActionResult> GetTransactions(
        [FromQuery] int limit = 20,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] string? category = null)
    {
        try
        {
            var result = await _wallet.GetTransactionsAsync(CurrentUserId,
                new TransactionListRequest(limit, from, to, category));
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>Create a transaction manually (admin/demo only)</summary>
    [HttpPost("transactions")]
    [Authorize(Roles = "PartnerAdmin,Support")]
    [ProducesResponseType(typeof(TransactionDto), 201)]
    public async Task<IActionResult> CreateTransaction([FromBody] CreateTransactionRequest request)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var result = await _wallet.CreateTransactionAsync(CurrentUserId, request);
            return StatusCode(201, result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
