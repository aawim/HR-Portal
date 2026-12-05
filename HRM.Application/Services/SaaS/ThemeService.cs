using System.Text.RegularExpressions;
using HRM.Application.Interfaces.SaaS;
using HRM.Core.DTOs.SaaS;

namespace HRM.Application.Services.SaaS;

public sealed partial class ThemeService : IThemeService
{
    private static readonly IReadOnlyList<PortalThemeDescriptor> PortalThemes =
    [
        new("online", "Employee Portal", "portal-online", "#075985", "#0C2A3E", "#2563EB", "#EFF6FF", "#1D4ED8"),
        new("admin", "Admin Portal", "portal-admin", "#008080", "#0B3536", "#0D9488", "#F0FDFA", "#0F766E"),
        new("superadmin", "SuperAdmin Portal", "portal-superadmin", "#ADD8E6", "#163A4A", "#0369A1", "#EEF8FC", "#0C4A6E"),
        new("developer", "Developer Portal", "portal-developer", "#92400E", "#451A03", "#D97706", "#FFFBEB", "#92400E"),
        new("audit", "Audit Portal", "portal-audit", "#334155", "#1E293B", "#475569", "#F1F5F9", "#334155")
    ];

    // Accessible identification-only team accents (never override semantic status colours).
    private static readonly IReadOnlyList<TeamAccentColor> TeamColors =
    [
        new("cobalt", "Cobalt Blue", "#2563EB", "#EFF6FF", "#1E40AF"),
        new("teal", "Ocean Teal", "#0D9488", "#F0FDFA", "#115E59"),
        new("indigo", "Deep Indigo", "#4F46E5", "#EEF2FF", "#3730A3"),
        new("violet", "Royal Violet", "#7C3AED", "#F5F3FF", "#5B21B6"),
        new("cyan", "Arctic Cyan", "#0891B2", "#ECFEFF", "#155E75"),
        new("emerald", "Forest Emerald", "#059669", "#ECFDF5", "#065F46"),
        new("slate", "Executive Slate", "#475569", "#F1F5F9", "#1E293B"),
        new("plum", "Enterprise Plum", "#9333EA", "#FAF5FF", "#6B21A8")
    ];

    public PortalThemeDescriptor GetPortalTheme(string portalKey)
    {
        var key = portalKey?.Trim().ToLowerInvariant() ?? "online";
        return PortalThemes.FirstOrDefault(p => p.PortalKey == key) ?? PortalThemes[0];
    }

    public IReadOnlyList<PortalThemeDescriptor> GetAllPortalThemes() => PortalThemes;

    public IReadOnlyList<TeamAccentColor> GetTeamColorPalette() => TeamColors;

    public IReadOnlyDictionary<string, string> BuildCssVariables(
        EffectiveBrandingDto branding,
        UserAppearancePreferences? userPreferences = null)
    {
        ArgumentNullException.ThrowIfNull(branding);

        var primary = IsValidHexColor(branding.PrimaryColor) ? branding.PrimaryColor : "#2563EB";
        var primaryHover = IsValidHexColor(branding.PrimaryHoverColor) ? branding.PrimaryHoverColor : "#1D4ED8";
        var secondary = IsValidHexColor(branding.SecondaryColor) ? branding.SecondaryColor : "#0D9488";
        var accent = IsValidHexColor(branding.AccentColor) ? branding.AccentColor : "#60A5FA";
        var navy = IsValidHexColor(branding.BrandNavyColor) ? branding.BrandNavyColor : "#101D36";

        var vars = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["--pa-brand-navy"] = navy,
            ["--pa-primary"] = primary,
            ["--pa-primary-hover"] = primaryHover,
            ["--pa-secondary"] = secondary,
            ["--pa-accent"] = accent,
            ["--pa-tenant-primary"] = primary,
            ["--pa-tenant-secondary"] = secondary,
            ["--pa-tenant-accent"] = accent
        };

        if (userPreferences is not null)
        {
            var clampedFont = Math.Clamp(userPreferences.FontSizePercent, 85, 130);
            vars["--pa-font-scale"] = $"{clampedFont}%";
            vars["--pa-density-gap"] = userPreferences.CompactDensity ? "0.5rem" : "0.75rem";
        }

        return vars;
    }

    public bool IsValidHexColor(string? value)
        => !string.IsNullOrWhiteSpace(value) && HexColorRegex().IsMatch(value.Trim());

    [GeneratedRegex("^#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{3})$", RegexOptions.Compiled)]
    private static partial Regex HexColorRegex();
}
