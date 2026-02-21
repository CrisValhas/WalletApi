using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WalletApi.Domain.Entities;
using WalletApi.Domain.Enums;
using WalletApi.Infrastructure.Data;

namespace WalletApi.Infrastructure.Seed;

public class DatabaseSeeder
{
    private readonly AppDbContext _db;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(AppDbContext db, ILogger<DatabaseSeeder> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        _logger.LogInformation("Starting database seed...");

        await CleanAllDataAsync();
        await SeedPartnersAsync();
        await SeedUsersAndWalletsAsync();
        await SeedMonthlySummariesAsync();

        _logger.LogInformation("Database seeding completed.");
    }

    // ─── Clean ────────────────────────────────────────────────────────────────
    private async Task CleanAllDataAsync()
    {
        // ExecuteDeleteAsync → single DELETE FROM, no entity loading needed.
        // Order respects FK constraints (ON DELETE RESTRICT on Partners).
        await _db.MonthlySummaries.ExecuteDeleteAsync();
        await _db.AuditLogs.ExecuteDeleteAsync();
        await _db.WebhookEvents.ExecuteDeleteAsync();
        await _db.Users.ExecuteDeleteAsync(); // cascades → Wallets, Transactions, RefreshTokens
        await _db.Partners.ExecuteDeleteAsync();
        _logger.LogInformation("Existing data cleared.");
    }

    // ─── Partners ─────────────────────────────────────────────────────────────
    private async Task SeedPartnersAsync()
    {
        var partners = new List<Partner>
        {
            new()
            {
                Id = "heineken",
                Name = "Heineken Wallet",
                Currency = "USD",
                Locale = "en-US",
                SettingsJson = """{"mode":"BAAS","companyName":"Heineken N.V.","theme":{"primaryColor":"#00853F","secondaryColor":"#F0FAF4","accentColor":"#D50000","backgroundColor":"#F8FAF8","surfaceColor":"#FFFFFF","textPrimary":"#1B2B1F","textSecondary":"#5A7060","textOnPrimary":"#FFFFFF","statusSuccess":"#00853F","statusError":"#D50000","statusWarning":"#F59E0B","statusInfo":"#0EA5E9","fontFamily":"Inter, -apple-system, BlinkMacSystemFont, Segoe UI, Roboto, sans-serif","logoUrl":"https://www.pngmart.com/files/23/Heineken-Logo-PNG-Isolated-File.png","bannerUrl":"https://images.unsplash.com/photo-1608270586620-248524c67de9?w=1200&q=80","faviconUrl":"/assets/favicons/heineken.ico","appName":"Heineken Wallet"},"copy":{"dashboard":{"title":"My Heineken Wallet","balanceLabel":"Available Balance","interestLabel":"Monthly Earnings","transactionsLabel":"Recent Transactions","releaseButton":"Transfer Funds","saveButton":"Add Funds"},"expenseManager":{"title":"Spending Overview","monthlyIncome":"Monthly Income","expenses":"Total Expenses","savings":"Savings","expensesByCategory":"Spending by Category","savingsPerformance":"Savings Evolution","recommendations":"Personalized Tips"}}}""",
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = "mercadolibre",
                Name = "Mercado Pago Alcancía",
                Currency = "ARS",
                Locale = "es-AR",
                SettingsJson = """{"mode":"SAAS","companyName":"Mercado Libre","theme":{"primaryColor":"#FFE600","secondaryColor":"#F5F5F5","accentColor":"#3D7CB8","backgroundColor":"#FFFEF0","surfaceColor":"#F9F9F9","textPrimary":"#333333","textSecondary":"#777777","textOnPrimary":"#333333","statusSuccess":"#4CAF50","statusError":"#F44336","statusWarning":"#FF9800","statusInfo":"#2196F3","fontFamily":"Proxima Nova, -apple-system, BlinkMacSystemFont, Segoe UI, sans-serif","logoUrl":"https://cdn.freelogovectors.net/wp-content/uploads/2023/11/mercado-libre-logo-freelogovectors.net_.png","bannerUrl":"https://s3-alpha.figma.com/hub/file/2687978069/086daafa-29da-4090-b5b6-26d2186006e1-cover.png","faviconUrl":"/assets/favicons/mercadolibre.ico","appName":"Mercado Pago Alcancía"},"copy":{"dashboard":{"title":"Alcancía Mercado Libre","balanceLabel":"Saldo Disponible","interestLabel":"Ganancias Mensuales","transactionsLabel":"Mis Movimientos","releaseButton":"Retirar Dinero","saveButton":"Nuevo ahorro"},"expenseManager":{"title":"Reporte de Gastos","monthlyIncome":"Dinero Recibido","expenses":"Total Gastado","savings":"Dinero Guardado","expensesByCategory":"Gasto por Categoría","savingsPerformance":"Análisis de Ahorros","recommendations":"Consejos para Ahorrar"}}}""",
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = "santander",
                Name = "Santander Alcancía",
                Currency = "USD",
                Locale = "es-AR",
                SettingsJson = """{"mode":"SAAS","companyName":"Banco Santander","theme":{"primaryColor":"#EC0000","secondaryColor":"#F7F7F7","accentColor":"#EC0000","backgroundColor":"#FFFFFF","surfaceColor":"#F5F5F5","textPrimary":"#222222","textSecondary":"#767676","textOnPrimary":"#FFFFFF","statusSuccess":"#00A650","statusError":"#EC0000","statusWarning":"#FF9500","statusInfo":"#0079C1","fontFamily":"Santander Headline, Santander Text, -apple-system, BlinkMacSystemFont, Segoe UI, Roboto, sans-serif","logoUrl":"https://logos-world.net/wp-content/uploads/2020/11/Santander-Emblem.png","bannerUrl":"https://images.unsplash.com/photo-1541354329998-f4d9a9f9297f?w=1200&q=80","faviconUrl":"/assets/favicons/santander.ico","appName":"Santander Alcancía"},"copy":{"dashboard":{"title":"Mi Alcancía Santander","balanceLabel":"Saldo Total","interestLabel":"Rendimiento Mensual","transactionsLabel":"Transacciones Recientes","releaseButton":"Transferir Fondos","saveButton":"Nuevo ahorro"},"expenseManager":{"title":"Análisis de Gastos","monthlyIncome":"Ingresos Mensuales","expenses":"Gastos Totales","savings":"Ahorros Logrados","expensesByCategory":"Gastos por Categoría","savingsPerformance":"Desempeño de Ahorros","recommendations":"Recomendaciones Personalizadas"}}}""",
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = "ypf",
                Name = "YPF Billetera",
                Currency = "ARS",
                Locale = "es-AR",
                SettingsJson = """{"mode":"SAAS","companyName":"YPF S.A.","theme":{"primaryColor":"#003F8A","secondaryColor":"#E8EEF6","accentColor":"#FFB81C","backgroundColor":"#F0F4FA","surfaceColor":"#FFFFFF","textPrimary":"#1A1A2E","textSecondary":"#637083","textOnPrimary":"#FFFFFF","statusSuccess":"#22C55E","statusError":"#EF4444","statusWarning":"#F59E0B","statusInfo":"#3B82F6","fontFamily":"Source Sans 3, -apple-system, BlinkMacSystemFont, Segoe UI, Roboto, sans-serif","logoUrl":"https://yca.org.ar/wp-content/uploads/sites/4/2016/03/ypf-logo.jpg","bannerUrl":"https://images.unsplash.com/photo-1561494861-aef7a5c2be52?w=1200&q=80","faviconUrl":"/assets/favicons/ypf.ico","appName":"YPF Billetera"},"copy":{"dashboard":{"title":"Mi Billetera YPF","balanceLabel":"Saldo Disponible","interestLabel":"Beneficio Mensual","transactionsLabel":"Últimos Movimientos","releaseButton":"Transferir Fondos","saveButton":"Nuevo depósito"},"expenseManager":{"title":"Control de Gastos","monthlyIncome":"Ingresos Mensuales","expenses":"Gastos del Mes","savings":"Ahorro Acumulado","expensesByCategory":"Gastos por Categoría","savingsPerformance":"Evolución de Ahorros","recommendations":"Recomendaciones Personalizadas"}}}""",
                CreatedAt = DateTime.UtcNow
            }
        };

        _db.Partners.AddRange(partners);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Partners seeded: {Ids}", string.Join(", ", partners.Select(p => p.Id)));
    }

    // ─── Users ────────────────────────────────────────────────────────────────
    private async Task SeedUsersAndWalletsAsync()
    {
        var usersData = new[]
        {
            (email: "demo.heineken@test.com",      password: "Demo1234!",  role: UserRole.EndUser,      partnerId: "heineken"),
            (email: "admin.heineken@test.com",     password: "Admin1234!", role: UserRole.PartnerAdmin, partnerId: "heineken"),
            (email: "demo.mercadolibre@test.com",  password: "Demo1234!",  role: UserRole.EndUser,      partnerId: "mercadolibre"),
            (email: "admin.mercadolibre@test.com", password: "Admin1234!", role: UserRole.PartnerAdmin, partnerId: "mercadolibre"),
            (email: "demo.santander@test.com",     password: "Demo1234!",  role: UserRole.EndUser,      partnerId: "santander"),
            (email: "admin.santander@test.com",    password: "Admin1234!", role: UserRole.PartnerAdmin, partnerId: "santander"),
            (email: "demo.ypf@test.com",           password: "Demo1234!",  role: UserRole.EndUser,      partnerId: "ypf"),
            (email: "admin.ypf@test.com",          password: "Admin1234!", role: UserRole.PartnerAdmin, partnerId: "ypf"),
        };

        var now = DateTime.UtcNow;

        foreach (var (email, password, role, partnerId) in usersData)
        {
            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = role,
                PartnerId = partnerId,
                CreatedAt = now.AddMonths(-6)
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            var wallet = new Wallet
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Balance = 5250.75m,
                AnnualInterestRate = 0.07m,
                CreatedAt = now.AddMonths(-6)
            };
            _db.Wallets.Add(wallet);
            await _db.SaveChangesAsync();

            var transactions = BuildDemoTransactions(wallet.Id, now);
            _db.Transactions.AddRange(transactions);
            await _db.SaveChangesAsync();
        }

        _logger.LogInformation("Users, wallets and transactions seeded.");
    }

    private static List<Transaction> BuildDemoTransactions(Guid walletId, DateTime now)
    {
        return new List<Transaction>
        {
            new() { Id = Guid.NewGuid(), WalletId = walletId, Amount = 3500m,   Type = TransactionType.In,  Category = TransactionCategory.Income,        Description = "Salary",                Status = TransactionStatus.Settled, OccurredAt = now.AddDays(-30), CreatedAt = now.AddDays(-30) },
            new() { Id = Guid.NewGuid(), WalletId = walletId, Amount = 850m,    Type = TransactionType.Out, Category = TransactionCategory.Housing,       Description = "Rent",                  Status = TransactionStatus.Settled, OccurredAt = now.AddDays(-29), CreatedAt = now.AddDays(-29) },
            new() { Id = Guid.NewGuid(), WalletId = walletId, Amount = 220m,    Type = TransactionType.Out, Category = TransactionCategory.Food,          Description = "Groceries",             Status = TransactionStatus.Settled, OccurredAt = now.AddDays(-15), CreatedAt = now.AddDays(-15) },
            new() { Id = Guid.NewGuid(), WalletId = walletId, Amount = 65m,     Type = TransactionType.Out, Category = TransactionCategory.Transport,     Description = "Uber / Metro",          Status = TransactionStatus.Settled, OccurredAt = now.AddDays(-10), CreatedAt = now.AddDays(-10) },
            new() { Id = Guid.NewGuid(), WalletId = walletId, Amount = 500m,    Type = TransactionType.In,  Category = TransactionCategory.Income,        Description = "Freelance project",     Status = TransactionStatus.Settled, OccurredAt = now.AddDays(-5),  CreatedAt = now.AddDays(-5)  },
            new() { Id = Guid.NewGuid(), WalletId = walletId, Amount = 45.25m,  Type = TransactionType.Out, Category = TransactionCategory.Entertainment, Description = "Netflix + Spotify",    Status = TransactionStatus.Settled, OccurredAt = now.AddDays(-2),  CreatedAt = now.AddDays(-2)  },
        };
    }

    private async Task SeedMonthlySummariesAsync()
    {
        var users = await _db.Users.Where(u => u.Role == UserRole.EndUser).ToListAsync();
        var now = DateTime.UtcNow;

        var months = new[]
        {
            now.AddMonths(-2).ToString("yyyy-MM"),
            now.AddMonths(-1).ToString("yyyy-MM"),
            now.ToString("yyyy-MM")
        };

        var monthData = new[]
        {
            (income: 4000m, expenses: 2500m, savings: 1500m),
            (income: 4200m, expenses: 2800m, savings: 1400m),
            (income: 4000m, expenses: 2300m, savings: 1700m)
        };

        foreach (var user in users)
        {
            for (int i = 0; i < months.Length; i++)
            {
                var (income, expenses, savings) = monthData[i];
                var summary = new MonthlySummary
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    PartnerId = user.PartnerId,
                    Month = months[i],
                    Income = income,
                    Expenses = expenses,
                    Savings = savings
                };

                summary.Breakdowns = BuildBreakdowns(summary.Id, expenses);
                summary.Recommendations = BuildRecommendations(summary.Id, savings, expenses);

                _db.MonthlySummaries.Add(summary);
            }
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("Monthly summaries seeded.");
    }

    private static List<CategoryBreakdown> BuildBreakdowns(Guid summaryId, decimal totalExpenses)
    {
        var splits = new[]
        {
            (TransactionCategory.Housing,       0.38m),
            (TransactionCategory.Food,          0.22m),
            (TransactionCategory.Transport,     0.10m),
            (TransactionCategory.Entertainment, 0.08m),
            (TransactionCategory.Health,        0.07m),
            (TransactionCategory.Shopping,      0.09m),
            (TransactionCategory.Other,         0.06m)
        };

        return splits.Select(s => new CategoryBreakdown
        {
            Id = Guid.NewGuid(),
            MonthlySummaryId = summaryId,
            Category = s.Item1,
            Amount = Math.Round(totalExpenses * s.Item2, 2)
        }).ToList();
    }

    private static List<Recommendation> BuildRecommendations(Guid summaryId, decimal savings, decimal expenses)
    {
        var recs = new List<Recommendation>();

        var savingsRate = expenses == 0 ? 0 : savings / expenses;

        if (savingsRate < 0.2m)
            recs.Add(new Recommendation
            {
                Id = Guid.NewGuid(),
                MonthlySummaryId = summaryId,
                Title = "Increase your savings rate",
                Detail = "You are saving less than 20% of your income. Consider reducing discretionary spending.",
                Severity = Severity.Warning
            });
        else
            recs.Add(new Recommendation
            {
                Id = Guid.NewGuid(),
                MonthlySummaryId = summaryId,
                Title = "Great savings habit!",
                Detail = $"You are saving {Math.Round(savingsRate * 100, 0)}% of your income. Keep it up!",
                Severity = Severity.Info
            });

        recs.Add(new Recommendation
        {
            Id = Guid.NewGuid(),
            MonthlySummaryId = summaryId,
            Title = "Emergency fund reminder",
            Detail = "Ensure you have 3-6 months of expenses in an emergency fund.",
            Severity = Severity.Info
        });

        if (expenses > 2700m)
            recs.Add(new Recommendation
            {
                Id = Guid.NewGuid(),
                MonthlySummaryId = summaryId,
                Title = "High expenses detected",
                Detail = "Your expenses this month exceeded $2,700. Review entertainment and shopping categories.",
                Severity = Severity.Warning
            });

        return recs;
    }
}
