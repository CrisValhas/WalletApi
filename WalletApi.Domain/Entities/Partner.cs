using System.Text.Json;
using System.Text.Json.Serialization;

namespace WalletApi.Domain.Entities;

public class Partner
{
    public string Id { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string Currency { get; set; } = "USD";
    public string Locale { get; set; } = "en-US";
    public string SettingsJson { get; set; } = "{}"; // full JSON: mode, companyName, theme, copy
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<User> Users { get; set; } = new List<User>();

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public PartnerSettings GetSettings()
    {
        return JsonSerializer.Deserialize<PartnerSettings>(SettingsJson, _jsonOptions)
               ?? new PartnerSettings();
    }

    public static JsonSerializerOptions JsonOptions => _jsonOptions;
}

public class PartnerSettings
{
    public string Mode { get; set; } = "SAAS";
    public string CompanyName { get; set; } = "";
    public ThemeSettings Theme { get; set; } = new();
    public CopySettings Copy { get; set; } = new();
}

public class ThemeSettings
{
    public string PrimaryColor { get; set; } = "#6C63FF";
    public string SecondaryColor { get; set; } = "";
    public string AccentColor { get; set; } = "";
    public string BackgroundColor { get; set; } = "";
    public string SurfaceColor { get; set; } = "";
    public string TextPrimary { get; set; } = "";
    public string TextSecondary { get; set; } = "";
    public string TextOnPrimary { get; set; } = "";
    public string StatusSuccess { get; set; } = "";
    public string StatusError { get; set; } = "";
    public string StatusWarning { get; set; } = "";
    public string StatusInfo { get; set; } = "";
    public string FontFamily { get; set; } = "";
    public string LogoUrl { get; set; } = "";
    public string BannerUrl { get; set; } = "";
    public string FaviconUrl { get; set; } = "";
    public string AppName { get; set; } = "WalletApp";
}

public class CopySettings
{
    public DashboardCopy Dashboard { get; set; } = new();
    public ExpenseManagerCopy ExpenseManager { get; set; } = new();
}

public class DashboardCopy
{
    public string Title { get; set; } = "";
    public string BalanceLabel { get; set; } = "";
    public string InterestLabel { get; set; } = "";
    public string TransactionsLabel { get; set; } = "";
    public string ReleaseButton { get; set; } = "";
    public string SaveButton { get; set; } = "";
}

public class ExpenseManagerCopy
{
    public string Title { get; set; } = "";
    public string MonthlyIncome { get; set; } = "";
    public string Expenses { get; set; } = "";
    public string Savings { get; set; } = "";
    public string ExpensesByCategory { get; set; } = "";
    public string SavingsPerformance { get; set; } = "";
    public string Recommendations { get; set; } = "";
}
