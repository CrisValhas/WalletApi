using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WalletApi.Application.Interfaces;
using WalletApi.Infrastructure.Data;
using WalletApi.Infrastructure.Providers;
using WalletApi.Infrastructure.Repositories;
using WalletApi.Infrastructure.Seed;

namespace WalletApi.Infrastructure;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPartnerRepository, PartnerRepository>();
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<IMonthlySummaryRepository, MonthlySummaryRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IProviderAccountRepository, ProviderAccountRepository>();
        services.AddScoped<IWebhookEventRepository, WebhookEventRepository>();

        // Provider Adapters
        services.AddScoped<IPaymentsProviderAdapter, FakeProviderAdapter>();

        // Seeder
        services.AddScoped<DatabaseSeeder>();

        return services;
    }
}
