using System.Text;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerGen;
using WalletApi.Api.Middleware;
using WalletApi.Application.Interfaces;
using WalletApi.Application.Services;
using WalletApi.Infrastructure.Data;
using WalletApi.Infrastructure.Providers;
using WalletApi.Infrastructure.Repositories;
using WalletApi.Infrastructure.Seed;

// ─────────────────────────────────────────────────
// Serilog bootstrap
// ─────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ─── Serilog ──────────────────────────────────
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithEnvironmentName()
        .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
        .WriteTo.File("logs/walletapi-.log", rollingInterval: RollingInterval.Day));

    // ─── Database ─────────────────────────────────
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString));

    // ─── Repositories ─────────────────────────────
    builder.Services.AddScoped<WalletApi.Application.Interfaces.IUserRepository, UserRepository>();
    builder.Services.AddScoped<WalletApi.Application.Interfaces.IPartnerRepository, PartnerRepository>();
    builder.Services.AddScoped<WalletApi.Application.Interfaces.IWalletRepository, WalletRepository>();
    builder.Services.AddScoped<WalletApi.Application.Interfaces.IMonthlySummaryRepository, MonthlySummaryRepository>();
    builder.Services.AddScoped<WalletApi.Application.Interfaces.IRefreshTokenRepository, RefreshTokenRepository>();
    builder.Services.AddScoped<WalletApi.Application.Interfaces.IAuditLogRepository, AuditLogRepository>();
    builder.Services.AddScoped<WalletApi.Application.Interfaces.IProviderAccountRepository, ProviderAccountRepository>();
    builder.Services.AddScoped<WalletApi.Application.Interfaces.IWebhookEventRepository, WebhookEventRepository>();

    // ─── Provider Adapters ────────────────────────
    builder.Services.AddScoped<IPaymentsProviderAdapter, FakeProviderAdapter>();

    // ─── Application Services ─────────────────────
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IWalletService, WalletService>();
    builder.Services.AddScoped<IExpenseService, ExpenseService>();
    builder.Services.AddScoped<IPartnerService, PartnerService>();

    // ─── Seed ─────────────────────────────────────
    builder.Services.AddScoped<DatabaseSeeder>();

    // ─── JWT Authentication ───────────────────────
    var jwtKey = builder.Configuration["Jwt:Key"]
                 ?? throw new InvalidOperationException("Jwt:Key not configured.");
    var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "WalletApi";
    var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "WalletApiClient";

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtIssuer,
                ValidAudience = jwtAudience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ClockSkew = TimeSpan.FromSeconds(30)
            };
            options.Events = new JwtBearerEvents
            {
                OnChallenge = ctx =>
                {
                    ctx.HandleResponse();
                    ctx.Response.StatusCode = 401;
                    ctx.Response.ContentType = "application/json";
                    return ctx.Response.WriteAsync("{\"error\":\"Unauthorized — valid JWT required.\"}");
                },
                OnForbidden = ctx =>
                {
                    ctx.Response.StatusCode = 403;
                    ctx.Response.ContentType = "application/json";
                    return ctx.Response.WriteAsync("{\"error\":\"Forbidden — insufficient permissions.\"}");
                }
            };
        });

    builder.Services.AddAuthorization();

    // ─── CORS ─────────────────────────────────────
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins")
                                .Get<string[]>() ?? new[] { "http://localhost:5173", "http://localhost:3000" };

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("WalletCors", policy =>
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .WithExposedHeaders("x-partner-id");
        });
    });

    // ─── Rate Limiting ────────────────────────────
    builder.Services.AddMemoryCache();
    builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
    builder.Services.Configure<IpRateLimitPolicies>(builder.Configuration.GetSection("IpRateLimitPolicies"));
    builder.Services.AddInMemoryRateLimiting();
    builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

    // ─── Health Checks ────────────────────────────
    builder.Services.AddHealthChecks()
        .AddNpgSql(connectionString, name: "postgres", tags: new[] { "db", "ready" });

    // ─── Swagger / OpenAPI ────────────────────────
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "WalletApi",
            Version = "v1",
            Description = "Multi-tenant Wallet & Expense Manager — supports SAAS (no-custodial) and BAAS (real wallet) modes.",
            Contact = new OpenApiContact { Name = "WalletApi Team" }
        });

        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Enter your JWT token (without 'Bearer ' prefix)."
        });

        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                },
                Array.Empty<string>()
            }
        });

        c.CustomOperationIds(apiDesc =>
            apiDesc.TryGetMethodInfo(out var mi) ? mi.Name : null);
    });

    // ─────────────────────────────────────────────
    var app = builder.Build();

    // ─── Auto-create schema + Seed ────────────────
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // EnsureCreated crea el schema desde el modelo EF sin necesitar archivos de migración.
        // Para producción con migraciones generadas via "dotnet ef migrations add", cambiar a MigrateAsync().
        await db.Database.EnsureCreatedAsync();

        if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == "Docker")
        {
            var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
            await seeder.SeedAsync();
        }
    }

    // ─── Security Headers ─────────────────────────
    app.UseMiddleware<SecurityHeadersMiddleware>();

    // ─── HTTPS Redirection (prod) ─────────────────
    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    // ─── Rate Limiting ────────────────────────────
    app.UseIpRateLimiting();

    // ─── Serilog request logging ──────────────────
    app.UseSerilogRequestLogging(opts =>
    {
        opts.MessageTemplate = "HTTP {RequestMethod} {RequestPath} -> {StatusCode} in {Elapsed:0.0000}ms";
    });

    // ─── Swagger ──────────────────────────────────
    app.UseSwagger(c => c.RouteTemplate = "api/docs/{documentName}/swagger.json");
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/api/docs/v1/swagger.json", "WalletApi v1");
        c.RoutePrefix = "api/docs";
        c.DocumentTitle = "WalletApi — Swagger";
    });

    // ─── CORS ─────────────────────────────────────
    app.UseCors("WalletCors");

    // ─── Tenant Middleware ────────────────────────
    app.UseMiddleware<TenantMiddleware>();

    // ─── Auth ─────────────────────────────────────
    app.UseAuthentication();
    app.UseAuthorization();

    // ─── Health Check endpoint ────────────────────
    app.MapHealthChecks("/api/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        ResponseWriter = async (context, report) =>
        {
            context.Response.ContentType = "application/json";
            var result = System.Text.Json.JsonSerializer.Serialize(new
            {
                status = report.Status.ToString(),
                checks = report.Entries.Select(e => new
                {
                    name = e.Key,
                    status = e.Value.Status.ToString(),
                    description = e.Value.Description
                }),
                duration = report.TotalDuration
            });
            await context.Response.WriteAsync(result);
        }
    });

    // ─── Controllers ──────────────────────────────
    app.MapControllers();

    Log.Information("WalletApi started on {Env}", app.Environment.EnvironmentName);
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "WalletApi terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
