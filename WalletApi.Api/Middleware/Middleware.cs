using WalletApi.Application.Common;

namespace WalletApi.Api.Middleware;

/// <summary>
/// Resolves the current tenant/partner from:
/// 1. Header x-partner-id
/// 2. Query param ?partnerId=
/// 3. Fallback: 'default'
/// Stores the resolved value in HttpContext.Items["PartnerId"].
/// </summary>
public class TenantMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantMiddleware> _logger;

    public TenantMiddleware(RequestDelegate next, ILogger<TenantMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string partnerId = "default";

        // Priority 1: Header
        if (context.Request.Headers.TryGetValue("x-partner-id", out var headerValue)
            && !string.IsNullOrWhiteSpace(headerValue))
        {
            partnerId = headerValue.ToString().Trim().ToLowerInvariant();
        }
        // Priority 2: Query param
        else if (context.Request.Query.TryGetValue("partnerId", out var queryValue)
                 && !string.IsNullOrWhiteSpace(queryValue))
        {
            partnerId = queryValue.ToString().Trim().ToLowerInvariant();
        }

        context.Items[TenantContextKeys.PartnerId] = partnerId;
        _logger.LogDebug("Tenant resolved: {PartnerId} for {Path}", partnerId, context.Request.Path);

        await _next(context);
    }
}

/// <summary>
/// Adds security headers for production hardening.
/// </summary>
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        context.Response.Headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";

        await _next(context);
    }
}
