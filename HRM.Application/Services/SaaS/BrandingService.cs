using HRM.Application.Interfaces.SaaS;
using HRM.Core.DTOs.SaaS;
using Microsoft.Extensions.Options;

namespace HRM.Application.Services.SaaS;

/// <summary>
/// Platform-level branding resolver with optional tenant override delegate for strict tenant isolation.
/// </summary>
public class BrandingService : IBrandingService
{
    private readonly IOptionsMonitor<BrandingOptions> _optionsMonitor;
    private readonly IThemeService _themeService;

    public BrandingService(IOptionsMonitor<BrandingOptions> optionsMonitor, IThemeService themeService)
    {
        _optionsMonitor = optionsMonitor;
        _themeService = themeService;
    }

    public BrandingOptions GetPlatformBranding() => _optionsMonitor.CurrentValue;

    public virtual Task<TenantBrandingOptions?> GetTenantBrandingAsync(
        int tenantId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<TenantBrandingOptions?>(null);

    public virtual async Task<EffectiveBrandingDto> ResolveForTenantAsync(
        int? tenantId,
        int? organisationId = null,
        CancellationToken cancellationToken = default)
    {
        var platform = GetPlatformBranding();
        TenantBrandingOptions? tenant = null;

        if (tenantId is > 0)
        {
            tenant = await GetTenantBrandingAsync(tenantId.Value, cancellationToken);
            // Enforce strict tenant isolation: never apply another tenant's branding record.
            if (tenant is not null && tenant.TenantId != tenantId.Value)
            {
                tenant = null;
            }
        }

        return MergeBranding(platform, tenant, tenantId, organisationId);
    }

    public virtual Task<EffectiveBrandingDto> SaveTenantBrandingAsync(
        int tenantId,
        TenantBrandingOptions options,
        int actorUserId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Tenant branding persistence is handled by the backend API service.");

    protected EffectiveBrandingDto MergeBranding(
        BrandingOptions platform,
        TenantBrandingOptions? tenant,
        int? tenantId,
        int? organisationId)
    {
        var hasTenant = tenant is not null && tenantId is > 0 && tenant.TenantId == tenantId.Value;

        string SafeColor(string? candidate, string fallback) =>
            _themeService.IsValidHexColor(candidate) ? candidate!.Trim() : fallback;

        string SafeUrl(string? candidate, string fallback)
        {
            if (string.IsNullOrWhiteSpace(candidate)) return fallback;
            var trimmed = candidate.Trim();
            if (trimmed.StartsWith("/", StringComparison.Ordinal) ||
                trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }

            return fallback;
        }

        return new EffectiveBrandingDto
        {
            TenantId = tenantId,
            OrganisationId = organisationId ?? tenant?.OrganisationId,
            IsTenantBranded = hasTenant,
            ProductName = platform.ProductName,
            ProductShortName = platform.ProductShortName,
            DisplayName = hasTenant && !string.IsNullOrWhiteSpace(tenant!.DisplayName)
                ? tenant.DisplayName.Trim()
                : platform.ProductName,
            Tagline = hasTenant && !string.IsNullOrWhiteSpace(tenant!.Tagline)
                ? tenant.Tagline.Trim()
                : platform.Tagline,
            ProductDescription = platform.ProductDescription,
            CompanyName = platform.CompanyName,
            LogoUrl = hasTenant ? SafeUrl(tenant!.LogoUrl, platform.LogoUrl) : platform.LogoUrl,
            LightLogoUrl = hasTenant ? SafeUrl(tenant!.LogoUrl, platform.LightLogoUrl) : platform.LightLogoUrl,
            DarkLogoUrl = hasTenant ? SafeUrl(tenant!.DarkLogoUrl, platform.DarkLogoUrl) : platform.DarkLogoUrl,
            CompactLogoUrl = hasTenant ? SafeUrl(tenant!.CompactLogoUrl, platform.CompactLogoUrl) : platform.CompactLogoUrl,
            SymbolLogoUrl = platform.SymbolLogoUrl,
            MonochromeLogoUrl = platform.MonochromeLogoUrl,
            FaviconUrl = hasTenant ? SafeUrl(tenant!.FaviconUrl, platform.FaviconUrl) : platform.FaviconUrl,
            BrandNavyColor = SafeColor(platform.BrandNavyColor, "#101D36"),
            PrimaryColor = hasTenant ? SafeColor(tenant!.PrimaryColor, platform.PrimaryColor) : SafeColor(platform.PrimaryColor, "#2563EB"),
            PrimaryHoverColor = SafeColor(platform.PrimaryHoverColor, "#1D4ED8"),
            SecondaryColor = hasTenant ? SafeColor(tenant!.SecondaryColor, platform.SecondaryColor) : SafeColor(platform.SecondaryColor, "#0D9488"),
            AccentColor = hasTenant ? SafeColor(tenant!.AccentColor, platform.AccentColor) : SafeColor(platform.AccentColor, "#60A5FA"),
            SupportEmail = hasTenant && !string.IsNullOrWhiteSpace(tenant!.SupportEmail) ? tenant.SupportEmail.Trim() : platform.SupportEmail,
            SupportUrl = hasTenant && !string.IsNullOrWhiteSpace(tenant!.SupportUrl) ? tenant.SupportUrl.Trim() : platform.SupportUrl,
            DocumentationUrl = platform.DocumentationUrl,
            WebsiteUrl = platform.WebsiteUrl,
            CopyrightText = platform.CopyrightText,
            TermsOfServiceUrl = platform.TermsOfServiceUrl,
            PrivacyPolicyUrl = platform.PrivacyPolicyUrl,
            ShowPoweredByPeopleAxis = !hasTenant || tenant!.ShowPoweredByPeopleAxis,
            EnableEfaasIdentityProvider = platform.EnableEfaasIdentityProvider,
            PrimaryIdentityProviderName = platform.PrimaryIdentityProviderName
        };
    }
}
