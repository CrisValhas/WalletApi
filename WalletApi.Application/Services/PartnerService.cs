using System.Text.Json;
using System.Text.Json.Serialization;
using WalletApi.Application.DTOs.Partner;
using WalletApi.Application.Interfaces;
using WalletApi.Domain.Entities;

namespace WalletApi.Application.Services;

public interface IPartnerService
{
    Task<PartnerResponse> GetPartnerAsync(string partnerId);
    Task<List<PartnerSummaryResponse>> GetAllPartnersAsync();
    Task<PartnerResponse> UpdateThemeAsync(string partnerId, UpdateThemeRequest request);
}

public class PartnerService : IPartnerService
{
    private readonly IPartnerRepository _partners;

    public PartnerService(IPartnerRepository partners)
    {
        _partners = partners;
    }

    public async Task<PartnerResponse> GetPartnerAsync(string partnerId)
    {
        var partner = await _partners.GetByIdAsync(partnerId)
                      ?? throw new KeyNotFoundException($"Partner '{partnerId}' not found.");
        return MapPartner(partner);
    }

    public async Task<List<PartnerSummaryResponse>> GetAllPartnersAsync()
    {
        var partners = await _partners.GetAllAsync();
        return partners
            .OrderBy(p => p.Name)
            .Select(p =>
            {
                var t = p.GetSettings();
                return new PartnerSummaryResponse(
                    p.Id,
                    p.Name,
                    t.CompanyName,
                    p.Currency,
                    p.Locale,
                    t.Mode,
                    t.Theme.PrimaryColor,
                    t.Theme.LogoUrl,
                    t.Theme.AppName,
                    t.Theme.BannerUrl,
                    t.Theme.FaviconUrl);
            })
            .ToList();
    }

    public async Task<PartnerResponse> UpdateThemeAsync(string partnerId, UpdateThemeRequest request)
    {
        var partner = await _partners.GetByIdAsync(partnerId)
                      ?? throw new KeyNotFoundException($"Partner '{partnerId}' not found.");

        var settings = partner.GetSettings();
        settings.Theme.PrimaryColor = request.PrimaryColor;
        settings.Theme.LogoUrl = request.LogoUrl;
        settings.Theme.AppName = request.AppName;

        partner.SettingsJson = JsonSerializer.Serialize(settings, Partner.JsonOptions);
        await _partners.UpdateAsync(partner);

        return MapPartner(partner);
    }

    private static PartnerResponse MapPartner(Partner partner)
    {
        var s = partner.GetSettings();
        var t = s.Theme;
        var c = s.Copy;
        return new PartnerResponse(
            partner.Id,
            partner.Name,
            partner.Currency,
            partner.Locale,
            s.Mode,
            s.CompanyName,
            new ThemeDto(
                t.PrimaryColor,
                t.SecondaryColor,
                t.AccentColor,
                t.BackgroundColor,
                t.SurfaceColor,
                t.TextPrimary,
                t.TextSecondary,
                t.TextOnPrimary,
                t.StatusSuccess,
                t.StatusError,
                t.StatusWarning,
                t.StatusInfo,
                t.FontFamily,
                t.LogoUrl,
                t.BannerUrl,
                t.FaviconUrl,
                t.AppName),
            new CopyDto(
                new DashboardCopyDto(
                    c.Dashboard.Title,
                    c.Dashboard.BalanceLabel,
                    c.Dashboard.InterestLabel,
                    c.Dashboard.TransactionsLabel,
                    c.Dashboard.ReleaseButton,
                    c.Dashboard.SaveButton),
                new ExpenseManagerCopyDto(
                    c.ExpenseManager.Title,
                    c.ExpenseManager.MonthlyIncome,
                    c.ExpenseManager.Expenses,
                    c.ExpenseManager.Savings,
                    c.ExpenseManager.ExpensesByCategory,
                    c.ExpenseManager.SavingsPerformance,
                    c.ExpenseManager.Recommendations)));
    }
}
