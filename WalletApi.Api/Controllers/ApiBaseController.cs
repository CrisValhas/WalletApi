using Microsoft.AspNetCore.Mvc;
using WalletApi.Application.Common;

namespace WalletApi.Api.Controllers;

[ApiController]
[Route("api")]
public abstract class ApiBaseController : ControllerBase
{
    protected string PartnerId =>
        HttpContext.Items.TryGetValue(TenantContextKeys.PartnerId, out var v) && v is string s
            ? s
            : "default";

    protected Guid CurrentUserId
    {
        get
        {
            var sub = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                      ?? User.FindFirst("sub")?.Value;
            return sub != null ? Guid.Parse(sub) : Guid.Empty;
        }
    }

    protected string CurrentUserPartnerId =>
        User.FindFirst("partner_id")?.Value ?? "default";

    protected IActionResult Problem(string message, int status = 400) =>
        StatusCode(status, new { error = message });
}
