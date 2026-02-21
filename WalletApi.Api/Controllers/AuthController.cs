using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WalletApi.Application.DTOs.Auth;
using WalletApi.Application.Services;

namespace WalletApi.Api.Controllers;

/// <summary>Authentication endpoints — Register, Login, Refresh, Me</summary>
[Tags("Auth")]
public class AuthController : ApiBaseController
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Register a new user (optional partnerId override in body)</summary>
    [HttpPost("auth/register")]
    [ProducesResponseType(typeof(AuthResponse), 201)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        try
        {
            var result = await _auth.RegisterAsync(request, PartnerId);
            return StatusCode(201, result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (DbUpdateException)
        {
            return Conflict(new { error = "Email already registered for this partner." });
        }
    }

    /// <summary>Login with email + password</summary>
    [HttpPost("auth/login")]
    [ProducesResponseType(typeof(AuthResponse), 200)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            var result = await _auth.LoginAsync(request, PartnerId);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = ex.Message });
        }
    }

    /// <summary>Exchange a refresh token for a new access token</summary>
    [HttpPost("auth/refresh")]
    [ProducesResponseType(typeof(AuthResponse), 200)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var result = await _auth.RefreshAsync(request.RefreshToken);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = ex.Message });
        }
    }

    /// <summary>Get the currently authenticated user</summary>
    [HttpGet("auth/me")]
    [Authorize]
    [ProducesResponseType(typeof(UserDto), 200)]
    public async Task<IActionResult> Me()
    {
        // Validate cross-tenant access
        if (CurrentUserPartnerId != PartnerId && PartnerId != "default")
            return Forbid();

        var user = await _auth.GetMeAsync(CurrentUserId);
        return Ok(user);
    }
}
