using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WalletApi.Application.DTOs.Partner;
using WalletApi.Application.Services;

namespace WalletApi.Api.Controllers;

/// <summary>Partner (tenant) info and configuration</summary>
[Tags("Partner")]
public class PartnerController : ApiBaseController
{
    private readonly IPartnerService _partner;

    public PartnerController(IPartnerService partner) => _partner = partner;

    /// <summary>List all available partners — for welcome screen / admin console</summary>
    [HttpGet("partners")]
    [ProducesResponseType(typeof(List<PartnerSummaryResponse>), 200)]
    public async Task<IActionResult> GetAll()
    {
        var result = await _partner.GetAllPartnersAsync();
        return Ok(result);
    }

    /// <summary>Get the resolved partner info (theme, mode, locale)</summary>
    [HttpGet("partner/me")]
    [ProducesResponseType(typeof(PartnerResponse), 200)]
    public async Task<IActionResult> GetMe()
    {
        try
        {
            var result = await _partner.GetPartnerAsync(PartnerId);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>Update partner theme (PartnerAdmin only)</summary>
    [HttpPatch("partners/{id}/theme")]
    [Authorize(Roles = "PartnerAdmin")]
    [ProducesResponseType(typeof(PartnerResponse), 200)]
    public async Task<IActionResult> UpdateTheme(string id, [FromBody] UpdateThemeRequest request)
    {
        // Ensure PartnerAdmin only manages their own partner
        if (CurrentUserPartnerId != id)
            return Forbid();

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        try
        {
            var result = await _partner.UpdateThemeAsync(id, request);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
