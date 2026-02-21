using System.ComponentModel.DataAnnotations;

namespace WalletApi.Application.DTOs.Partner;

/// <summary>Versión completa — usada en GET /api/partner/me y PATCH theme</summary>
public record PartnerResponse(
    string Id,
    string Name,
    string Currency,
    string Locale,
    string Mode,
    string CompanyName,
    ThemeDto Theme,
    CopyDto Copy
);

/// <summary>Versión resumida — usada en GET /api/partners (listado para admin/welcome screen)</summary>
public record PartnerSummaryResponse(
    string Id,
    string Name,
    string CompanyName,
    string Currency,
    string Locale,
    string Mode,
    string PrimaryColor,
    string LogoUrl,
    string AppName,
    string BannerUrl,
    string FaviconUrl
);

public record ThemeDto(
    string PrimaryColor,
    string SecondaryColor,
    string AccentColor,
    string BackgroundColor,
    string SurfaceColor,
    string TextPrimary,
    string TextSecondary,
    string TextOnPrimary,
    string StatusSuccess,
    string StatusError,
    string StatusWarning,
    string StatusInfo,
    string FontFamily,
    string LogoUrl,
    string BannerUrl,
    string FaviconUrl,
    string AppName
);

public record CopyDto(
    DashboardCopyDto Dashboard,
    ExpenseManagerCopyDto ExpenseManager
);

public record DashboardCopyDto(
    string Title,
    string BalanceLabel,
    string InterestLabel,
    string TransactionsLabel,
    string ReleaseButton,
    string SaveButton
);

public record ExpenseManagerCopyDto(
    string Title,
    string MonthlyIncome,
    string Expenses,
    string Savings,
    string ExpensesByCategory,
    string SavingsPerformance,
    string Recommendations
);

public record UpdateThemeRequest(
    [Required] string PrimaryColor,
    string LogoUrl = "",
    string AppName = ""
);
