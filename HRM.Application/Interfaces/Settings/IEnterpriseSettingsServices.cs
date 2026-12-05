using HRM.Core.DTOs.Settings;

namespace HRM.Application.Interfaces.Settings;

public interface IEnterpriseSettingsService
{
    // Registry & Resolution
    IReadOnlyList<SettingDefinitionDto> GetSettingDefinitions();
    IReadOnlyList<EffectiveSettingDto> ResolveEffectiveSettings(long organisationId, long userId, string? workspaceKey = null);
    EffectiveSettingDto ResolveSetting(long organisationId, long userId, string key, string? workspaceKey = null);
    string BuildCacheKey(long organisationId, long userId, string? workspaceKey = null);

    // Scoped Mutations & Personalisation Policies
    void SetPlatformSetting(long actorUserId, string key, string value, SettingOverridePolicy policy = SettingOverridePolicy.UserOverridable);
    void SetOrganisationSetting(long actorUserId, long organisationId, string key, string value, SettingOverridePolicy policy = SettingOverridePolicy.UserOverridable, string? reason = null);
    void SetUserGlobalPreference(long userId, string key, string value);
    void SetUserOrganisationPreference(long organisationId, long userId, string key, string value);
    void ResetUserOrganisationPreference(long organisationId, long userId, string key);

    // Theme Studio & Presets (Immutable Published Versions + WCAG 2.2 AA Validation)
    IReadOnlyList<ThemePresetDto> GetThemePresets();
    ThemeVersionDto GetActiveTheme(long organisationId);
    IReadOnlyList<ThemeVersionDto> ListThemeVersions(long organisationId);
    ThemeVersionDto SaveThemeDraft(long actorUserId, long organisationId, ThemeVersionDto draft);
    ThemeVersionDto PublishThemeDraft(long actorUserId, long organisationId, long themeVersionId, bool hasCustomBrandingEntitlement = true);
    ThemeVersionDto RollbackTheme(long actorUserId, long organisationId, int targetVersionNumber);
    double ComputeContrastRatio(string hexColorA, string hexColorB);
    BrandingAssetValidationResult ValidateBrandingAsset(string fileName, string contentType, long byteLength, string? textSnippet = null);

    // Configurable Dashboards, Favourites, Command Palette & History
    IReadOnlyList<DashboardWidgetDefinitionDto> GetWidgetRegistry();
    void SetMandatoryOrganisationWidgets(long actorUserId, long organisationId, IEnumerable<string> widgetIds);
    UserDashboardLayoutDto GetDashboardLayout(long organisationId, long userId, string workspaceKey);
    UserDashboardLayoutDto SaveDashboardLayout(long organisationId, long userId, UserDashboardLayoutDto layout);
    IReadOnlyList<string> GetUserFavourites(long organisationId, long userId);
    void ToggleUserFavourite(long organisationId, long userId, string route);
    IReadOnlyList<CommandPaletteItemDto> SearchCommandPalette(long organisationId, string query, bool isAdmin, bool isSuperAdmin);
    IReadOnlyList<SettingsChangeHistoryDto> ListChangeHistory(long? organisationId = null, int take = 100);
}
