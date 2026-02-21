using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using WalletApi.Application.DTOs.Auth;
using WalletApi.Application.Interfaces;
using WalletApi.Domain.Entities;
using WalletApi.Domain.Enums;

namespace WalletApi.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, string partnerId);
    Task<AuthResponse> LoginAsync(LoginRequest request, string partnerId);
    Task<AuthResponse> RefreshAsync(string refreshToken);
    Task<UserDto> GetMeAsync(Guid userId);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IWalletRepository _wallets;
    private readonly IAuditLogRepository _auditLogs;
    private readonly IConfiguration _config;

    public AuthService(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IWalletRepository wallets,
        IAuditLogRepository auditLogs,
        IConfiguration config)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _wallets = wallets;
        _auditLogs = auditLogs;
        _config = config;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, string partnerId)
    {
        var effectivePartnerId = request.PartnerId ?? partnerId;

        if (await _users.ExistsAsync(request.Email, effectivePartnerId))
            throw new InvalidOperationException($"Email already registered for partner '{effectivePartnerId}'.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = UserRole.EndUser,
            PartnerId = effectivePartnerId,
            CreatedAt = DateTime.UtcNow
        };

        await _users.AddAsync(user);

        // Create wallet automatically
        var wallet = new Wallet
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Balance = 0m,
            AnnualInterestRate = 0.07m,
            CreatedAt = DateTime.UtcNow
        };
        await _wallets.AddAsync(wallet);

        await _auditLogs.AddAsync(new AuditLog
        {
            PartnerId = effectivePartnerId,
            UserId = user.Id,
            Action = "USER_REGISTERED",
            MetaJson = $"{{\"email\":\"{user.Email}\"}}"
        });

        return await GenerateAuthResponseAsync(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string partnerId)
    {
        var user = await _users.GetByEmailAsync(request.Email.ToLowerInvariant(), partnerId)
                   ?? throw new UnauthorizedAccessException("Invalid credentials.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials.");

        await _auditLogs.AddAsync(new AuditLog
        {
            PartnerId = partnerId,
            UserId = user.Id,
            Action = "USER_LOGIN",
            MetaJson = $"{{\"email\":\"{user.Email}\"}}"
        });

        return await GenerateAuthResponseAsync(user);
    }

    public async Task<AuthResponse> RefreshAsync(string refreshTokenValue)
    {
        var stored = await _refreshTokens.GetByTokenAsync(refreshTokenValue)
                     ?? throw new UnauthorizedAccessException("Invalid refresh token.");

        if (!stored.IsActive)
            throw new UnauthorizedAccessException("Refresh token is expired or revoked.");

        await _refreshTokens.RevokeAsync(refreshTokenValue);

        var user = await _users.GetByIdAsync(stored.UserId)
                   ?? throw new UnauthorizedAccessException("User not found.");

        return await GenerateAuthResponseAsync(user);
    }

    public async Task<UserDto> GetMeAsync(Guid userId)
    {
        var user = await _users.GetByIdAsync(userId)
                   ?? throw new KeyNotFoundException("User not found.");
        return MapUserDto(user);
    }

    private async Task<AuthResponse> GenerateAuthResponseAsync(User user)
    {
        var accessToken = GenerateJwt(user, out var expiresAt);
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = GenerateSecureToken(),
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            CreatedAt = DateTime.UtcNow
        };

        await _refreshTokens.AddAsync(refreshToken);

        return new AuthResponse(
            accessToken,
            refreshToken.Token,
            expiresAt,
            MapUserDto(user));
    }

    private string GenerateJwt(User user, out DateTime expiresAt)
    {
        var jwtKey = _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key not configured");
        var jwtIssuer = _config["Jwt:Issuer"] ?? "WalletApi";
        var jwtAudience = _config["Jwt:Audience"] ?? "WalletApiClient";
        var expiryMinutes = int.Parse(_config["Jwt:ExpiryMinutes"] ?? "60");

        expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("partner_id", user.PartnerId),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }

    private static UserDto MapUserDto(User user) =>
        new(user.Id, user.Email, user.Role.ToString(), user.PartnerId);
}
