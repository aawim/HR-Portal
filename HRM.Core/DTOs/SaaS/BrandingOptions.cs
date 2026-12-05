namespace HRM.Core.DTOs.SaaS;

/// <summary>
/// Platform-level PeopleAxis branding configuration loaded from appsettings / environment configuration.
/// </summary>
public sealed class BrandingOptions
{
    public const string SectionName = "Branding";

    public string ProductName { get; set; } = "PeopleAxis";
    public string ProductShortName { get; set; } = "PA";
    public string Tagline { get; set; } = "People. Performance. Progress.";
    public string ProductDescription { get; set; } = "Enterprise Human Capital and Workforce Management Platform";
    public string CompanyName { get; set; } = "PeopleAxis";
    public string LogoUrl { get; set; } = "/brand/peopleaxis-logo.svg";
    public string LightLogoUrl { get; set; } = "/brand/peopleaxis-logo-light.svg";
    public string DarkLogoUrl { get; set; } = "/brand/peopleaxis-logo-dark.svg";
    public string VerticalLogoUrl { get; set; } = "/brand/peopleaxis-logo-vertical.svg";
    public string CompactLogoUrl { get; set; } = "/brand/peopleaxis-compact.svg";
    public string SymbolLogoUrl { get; set; } = "/brand/peopleaxis-symbol.svg";
    public string MonochromeLogoUrl { get; set; } = "/brand/peopleaxis-monochrome.svg";
    public string FaviconUrl { get; set; } = "/brand/favicon.svg";
    public string BrandNavyColor { get; set; } = "#101D36";
    public string PrimaryColor { get; set; } = "#2563EB";
    public string PrimaryHoverColor { get; set; } = "#1D4ED8";
    public string SecondaryColor { get; set; } = "#0D9488";
    public string AccentColor { get; set; } = "#60A5FA";
    public string LightBlueColor { get; set; } = "#DBEAFE";
    public string SupportEmail { get; set; } = "support@peopleaxis.example";
    public string SupportUrl { get; set; } = "";
    public string DocumentationUrl { get; set; } = "";
    public string WebsiteUrl { get; set; } = "";
    public string CopyrightText { get; set; } = "PeopleAxis Enterprise Human Capital Platform.";
    public string TermsOfServiceUrl { get; set; } = "";
    public string PrivacyPolicyUrl { get; set; } = "";
    public string PrimaryIdentityProviderName { get; set; } = "Single Sign-On";
    public bool EnableEfaasIdentityProvider { get; set; } = true;
    public bool ShowPlatformAttributionOnDocuments { get; set; } = true;
}

/// <summary>
/// Tenant-scoped organisation branding overrides. Strictly isolated per tenant.
/// </summary>
public sealed class TenantBrandingOptions
{
    public int TenantId { get; set; }
    public int? OrganisationId { get; set; }
    public string? DisplayName { get; set; }
    public string? Tagline { get; set; }
    public string? LogoUrl { get; set; }
    public string? DarkLogoUrl { get; set; }
    public string? CompactLogoUrl { get; set; }
    public string? FaviconUrl { get; set; }
    public string? PrimaryColor { get; set; }
    public string? SecondaryColor { get; set; }
    public string? AccentColor { get; set; }
    public string? SupportEmail { get; set; }
    public string? SupportUrl { get; set; }
    public string? CustomDomain { get; set; }
    public bool ShowPoweredByPeopleAxis { get; set; } = true;
    public DateTime? UpdatedAtUtc { get; set; }
}

/// <summary>
/// User-level appearance preferences (Level 3 of the branding hierarchy).
/// </summary>
public sealed class UserAppearancePreferences
{
    public string ThemeMode { get; set; } = "system"; // light | dark | system
    public bool HighContrast { get; set; }
    public bool CompactDensity { get; set; } = true;
    public int FontSizePercent { get; set; } = 100;
    public string Direction { get; set; } = "ltr"; // ltr | rtl
}

/// <summary>
/// Resolved branding combining Platform (PeopleAxis) + Tenant overrides.
/// </summary>
public sealed class EffectiveBrandingDto
{
    public int? TenantId { get; set; }
    public int? OrganisationId { get; set; }
    public bool IsTenantBranded { get; set; }
    public string ProductName { get; set; } = "PeopleAxis";
    public string ProductShortName { get; set; } = "PA";
    public string DisplayName { get; set; } = "PeopleAxis";
    public string Tagline { get; set; } = "People. Performance. Progress.";
    public string ProductDescription { get; set; } = "Enterprise Human Capital and Workforce Management Platform";
    public string CompanyName { get; set; } = "PeopleAxis";
    public string LogoUrl { get; set; } = "/brand/peopleaxis-logo.svg";
    public string LightLogoUrl { get; set; } = "/brand/peopleaxis-logo-light.svg";
    public string DarkLogoUrl { get; set; } = "/brand/peopleaxis-logo-dark.svg";
    public string CompactLogoUrl { get; set; } = "/brand/peopleaxis-compact.svg";
    public string SymbolLogoUrl { get; set; } = "/brand/peopleaxis-symbol.svg";
    public string MonochromeLogoUrl { get; set; } = "/brand/peopleaxis-monochrome.svg";
    public string FaviconUrl { get; set; } = "/brand/favicon.svg";
    public string BrandNavyColor { get; set; } = "#101D36";
    public string PrimaryColor { get; set; } = "#2563EB";
    public string PrimaryHoverColor { get; set; } = "#1D4ED8";
    public string SecondaryColor { get; set; } = "#0D9488";
    public string AccentColor { get; set; } = "#60A5FA";
    public string SupportEmail { get; set; } = "support@peopleaxis.example";
    public string SupportUrl { get; set; } = "";
    public string DocumentationUrl { get; set; } = "";
    public string WebsiteUrl { get; set; } = "";
    public string CopyrightText { get; set; } = "PeopleAxis Enterprise Human Capital Platform.";
    public string TermsOfServiceUrl { get; set; } = "";
    public string PrivacyPolicyUrl { get; set; } = "";
    public bool ShowPoweredByPeopleAxis { get; set; } = true;
    public bool EnableEfaasIdentityProvider { get; set; } = true;
    public string PrimaryIdentityProviderName { get; set; } = "Single Sign-On";
}

/// <summary>
/// Distinct portal visual identity descriptor preserving Online, Admin, SuperAdmin, and Developer themes.
/// </summary>
public sealed record PortalThemeDescriptor(
    string PortalKey,
    string DisplayName,
    string ShellCssClass,
    string SidebarColorLight,
    string SidebarColorDark,
    string AccentColor,
    string BadgeBackground,
    string BadgeTextColor);

/// <summary>
/// Predefined accessible team identification colour palette (never overrides semantic status colours).
/// </summary>
public sealed record TeamAccentColor(
    string Key,
    string Label,
    string Hex,
    string SoftBackgroundHex,
    string ForegroundHex);
