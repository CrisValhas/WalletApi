using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WalletApi.Application.DTOs.Wallet;
using WalletApi.Application.Services;

namespace WalletApi.Api.Controllers;

/// <summary>Wallet endpoints — balance, deposit, withdraw</summary>
[Tags("Wallet")]
[Authorize]
public class WalletController : ApiBaseController
{
    private readonly IWalletService _wallet;

    public WalletController(IWalletService wallet) => _wallet = wallet;

    /// <summary>Get wallet info: balance, interest, last transactions</summary>
    [HttpGet("wallet")]
    [ProducesResponseType(typeof(WalletResponse), 200)]
    public async Task<IActionResult> GetWallet()
    {
        EnsureTenantMatch();
        try
        {
            var result = await _wallet.GetWalletAsync(CurrentUserId, PartnerId);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>Deposit funds into the wallet (SAAS: immediate settlement)</summary>
    [HttpPost("wallet/deposit")]
    [ProducesResponseType(typeof(TransactionDto), 200)]
    public async Task<IActionResult> Deposit([FromBody] DepositRequest request)
    {
        EnsureTenantMatch();
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var result = await _wallet.DepositAsync(CurrentUserId, PartnerId, request);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>Withdraw funds (SAAS: immediate; BAAS: creates pending intent)</summary>
    [HttpPost("wallet/withdraw")]
    [ProducesResponseType(typeof(TransactionDto), 200)]
    public async Task<IActionResult> Withdraw([FromBody] WithdrawRequest request)
    {
        EnsureTenantMatch();
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var result = await _wallet.WithdrawAsync(CurrentUserId, PartnerId, request);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    private void EnsureTenantMatch()
    {
        if (CurrentUserPartnerId != PartnerId && PartnerId != "default")
            throw new UnauthorizedAccessException("Cross-tenant access denied.");
    }
}
