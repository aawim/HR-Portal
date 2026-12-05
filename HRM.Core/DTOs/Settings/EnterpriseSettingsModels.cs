namespace HRM.Core.DTOs.Settings;

public enum SettingScope
{
    Platform = 1,
    Organisation = 2,
    RoleWorkspace = 3,
    UserGlobal = 4,
    UserOrganisation = 5
}

public enum SettingOverridePolicy
{
    Inherited = 1,
    UserOverridable = 2,
    RoleOverridable = 3,
    OrganisationEnforced = 4,
    PlatformEnforced = 5,
    SubscriptionRestricted = 6
}

public enum SettingValueType
{
    Boolean = 1,
    Integer = 2,
    Decimal = 3,
    String = 4,
    Enum = 5,
    Json = 6
}

public sealed class SettingDefinitionDto
{
    public string Key { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public SettingValueType ValueType { get; set; } = SettingValueType.String;
    public string DefaultValue { get; set; } = string.Empty;
    public List<string> AllowedValues { get; set; } = [];
    public string? RequiredFeatureKey { get; set; }
    public bool AllowUserOverride { get; set; } = true;
    public bool IsAccessibilitySetting { get; set; }
    public bool IsSecuritySensitive { get; set; }
    public bool RequiresAudit { get; set; } = true;
}

public sealed class EffectiveSettingDto
{
    public string Key { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string EffectiveValue { get; set; } = string.Empty;
    public SettingScope SourceScope { get; set; }
    public SettingOverridePolicy AppliedPolicy { get; set; }
    public bool IsInherited { get; set; }
    public bool IsLocked { get; set; }
    public string? LockReason { get; set; }
    public bool CanUserOverride { get; set; }
}

public sealed class ThemePresetDto
{
    public string PresetCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PrimaryColor { get; set; } = "#4F46E5";
    public string PrimaryHoverColor { get; set; } = "#4338CA";
    public string SecondaryColor { get; set; } = "#334155";
    public string AccentColor { get; set; } = "#818CF8";
    public string SidebarBackground { get; set; } = "#172033";
    public string AppBackground { get; set; } = "#F5F7FB";
    public string SurfaceBackground { get; set; } = "#FFFFFF";
    public bool IsDarkPreset { get; set; }
}

public sealed class ThemeVersionDto
{
    public long ThemeVersionId { get; set; }
    public long OrganisationId { get; set; }
    public int VersionNumber { get; set; } = 1;
    public string PresetCode { get; set; } = "PEOPLEAXIS_SIGNATURE";
    public string PrimaryColor { get; set; } = "#4F46E5";
    public string PrimaryHoverColor { get; set; } = "#4338CA";
    public string SecondaryColor { get; set; } = "#334155";
    public string AccentColor { get; set; } = "#818CF8";
    public string SidebarBackground { get; set; } = "#172033";
    public string AppBackground { get; set; } = "#F5F7FB";
    public string SurfaceBackground { get; set; } = "#FFFFFF";
    public string FontFamily { get; set; } = "Inter";
    public string DefaultDensity { get; set; } = "Comfortable"; // Compact | Comfortable | Spacious
    public string DefaultAppearanceMode { get; set; } = "Light"; // Light | Dark | System
    public string? CustomAppName { get; set; }
    public string? LogoUrl { get; set; }
    public string? CompactLogoUrl { get; set; }
    public string? FaviconUrl { get; set; }
    public bool WhiteLabelEnabled { get; set; }
    public string Status { get; set; } = "Draft"; // Draft | Published | Superseded | Archived
    public double PrimaryContrastRatio { get; set; } = 7.0;
    public long PublishedByUserId { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed record BrandingAssetValidationResult(bool IsValid, string? ErrorMessage, string? SanitisedMimeType = null);

public sealed class DashboardWidgetDefinitionDto
{
    public string WidgetId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Category { get; set; } = "Operations";
    public List<string> SupportedWorkspaces { get; set; } = [];
    public string? RequiredPermission { get; set; }
    public string? RequiredFeatureKey { get; set; }
    public bool IsMandatoryByDefault { get; set; }
}

public sealed class UserDashboardLayoutDto
{
    public long OrganisationId { get; set; }
    public long UserId { get; set; }
    public string WorkspaceKey { get; set; } = "HR";
    public List<string> OrderedWidgetIds { get; set; } = [];
    public HashSet<string> HiddenWidgetIds { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SettingsChangeHistoryDto
{
    public string ChangeId { get; set; } = Guid.NewGuid().ToString("N");
    public long? OrganisationId { get; set; }
    public long ActorUserId { get; set; }
    public SettingScope Scope { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string? PreviousValue { get; set; }
    public string? NewValue { get; set; }
    public string? Reason { get; set; }
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
}

public sealed record CommandPaletteItemDto(
    string Id,
    string Title,
    string Category,
    string Route,
    string Description,
    string IconName);
