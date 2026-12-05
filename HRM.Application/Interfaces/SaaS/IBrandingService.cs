using HRM.Core.DTOs.SaaS;

namespace HRM.Application.Interfaces.SaaS;

/// <summary>
/// Centralised three-tier branding service: Platform (PeopleAxis) -> Tenant -> User preferences.
/// </summary>
public interface IBrandingService
{
    BrandingOptions GetPlatformBranding();

    Task<EffectiveBrandingDto> ResolveForTenantAsync(
        int? tenantId,
        int? organisationId = null,
        CancellationToken cancellationToken = default);

    Task<TenantBrandingOptions?> GetTenantBrandingAsync(
        int tenantId,
        CancellationToken cancellationToken = default);

    Task<EffectiveBrandingDto> SaveTenantBrandingAsync(
        int tenantId,
        TenantBrandingOptions options,
        int actorUserId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Theme and design-token service preserving distinct Online, Admin, SuperAdmin, and Developer portal identities.
/// </summary>
public interface IThemeService
{
    PortalThemeDescriptor GetPortalTheme(string portalKey);
    IReadOnlyList<PortalThemeDescriptor> GetAllPortalThemes();
    IReadOnlyList<TeamAccentColor> GetTeamColorPalette();
    IReadOnlyDictionary<string, string> BuildCssVariables(
        EffectiveBrandingDto branding,
        UserAppearancePreferences? userPreferences = null);
    bool IsValidHexColor(string? value);
}
