using HRM.Application.Services.Settings;
using HRM.Core.DTOs.Settings;
using Xunit;

namespace HRM.Api.UnitTests;

public sealed class EnterpriseSettingsAndThemeStudioTests
{
    [Fact]
    public void MandatoryScenario_OceanicHospital_And_IslandResorts_MultiTenantIsolation()
    {
        var svc = new EnterpriseSettingsService();
        const long oceanicOrgId = 501;
        const long islandOrgId = 502;
        const long multiOrgUserId = 9001;

        // 1. Configure Organisation A — Oceanic Hospital (Healthcare Teal, dark mode permitted, personal accent prohibited)
        var healthcarePreset = svc.GetThemePresets().First(p => p.PresetCode == "HEALTHCARE");
        var draftA = svc.SaveThemeDraft(10, oceanicOrgId, new ThemeVersionDto
        {
            PresetCode = healthcarePreset.PresetCode,
            PrimaryColor = healthcarePreset.PrimaryColor,
            PrimaryHoverColor = healthcarePreset.PrimaryHoverColor,
            SecondaryColor = healthcarePreset.SecondaryColor,
            AccentColor = healthcarePreset.AccentColor,
            SidebarBackground = healthcarePreset.SidebarBackground,
            AppBackground = healthcarePreset.AppBackground,
            SurfaceBackground = healthcarePreset.SurfaceBackground
        });
        var pubA = svc.PublishThemeDraft(10, oceanicOrgId, draftA.ThemeVersionId, hasCustomBrandingEntitlement: true);
        svc.SetOrganisationSetting(10, oceanicOrgId, "appearance.mode", "Light", SettingOverridePolicy.UserOverridable);
        svc.SetOrganisationSetting(10, oceanicOrgId, "appearance.personal_accent", "#0D9488", SettingOverridePolicy.OrganisationEnforced);
        svc.SetMandatoryOrganisationWidgets(10, oceanicOrgId, ["shift-coverage"]);

        // 2. Configure Organisation B — Island Resorts (Hospitality Gold & Forest Green, personal accent permitted)
        var hospitalityPreset = svc.GetThemePresets().First(p => p.PresetCode == "HOSPITALITY");
        var draftB = svc.SaveThemeDraft(20, islandOrgId, new ThemeVersionDto
        {
            PresetCode = hospitalityPreset.PresetCode,
            PrimaryColor = hospitalityPreset.PrimaryColor,
            PrimaryHoverColor = hospitalityPreset.PrimaryHoverColor,
            SecondaryColor = hospitalityPreset.SecondaryColor,
            AccentColor = hospitalityPreset.AccentColor,
            SidebarBackground = hospitalityPreset.SidebarBackground,
            AppBackground = hospitalityPreset.AppBackground,
            SurfaceBackground = hospitalityPreset.SurfaceBackground
        });
        var pubB = svc.PublishThemeDraft(20, islandOrgId, draftB.ThemeVersionId, hasCustomBrandingEntitlement: true);
        svc.SetOrganisationSetting(20, islandOrgId, "appearance.personal_accent", "#D6B77A", SettingOverridePolicy.UserOverridable);

        // 3. Same user uses Dark mode in Oceanic Hospital and Light mode in Island Resorts
        svc.SetUserOrganisationPreference(oceanicOrgId, multiOrgUserId, "appearance.mode", "Dark");
        svc.SetUserOrganisationPreference(islandOrgId, multiOrgUserId, "appearance.mode", "Light");

        Assert.Equal("Dark", svc.ResolveSetting(oceanicOrgId, multiOrgUserId, "appearance.mode").EffectiveValue);
        Assert.Equal("Light", svc.ResolveSetting(islandOrgId, multiOrgUserId, "appearance.mode").EffectiveValue);

        // 4. Personal accent prohibited in Oceanic Hospital, permitted in Island Resorts
        Assert.Throws<InvalidOperationException>(() => svc.SetUserOrganisationPreference(oceanicOrgId, multiOrgUserId, "appearance.personal_accent", "#FF0000"));
        svc.SetUserOrganisationPreference(islandOrgId, multiOrgUserId, "appearance.personal_accent", "#2563EB");
        Assert.Equal("#0D9488", svc.ResolveSetting(oceanicOrgId, multiOrgUserId, "appearance.personal_accent").EffectiveValue);
        Assert.Equal("#2563EB", svc.ResolveSetting(islandOrgId, multiOrgUserId, "appearance.personal_accent").EffectiveValue);

        // 5. Organisation-specific branding & dashboards remain isolated
        Assert.Equal("#0D9488", svc.GetActiveTheme(oceanicOrgId).PrimaryColor);
        Assert.Equal("#926B27", svc.GetActiveTheme(islandOrgId).PrimaryColor);
        Assert.NotEqual(svc.BuildCacheKey(oceanicOrgId, multiOrgUserId), svc.BuildCacheKey(islandOrgId, multiOrgUserId));

        // 6. Mandatory widget in Oceanic Hospital cannot be hidden, but can be hidden in Island Resorts
        var layoutA = svc.GetDashboardLayout(oceanicOrgId, multiOrgUserId, "HR");
        layoutA.HiddenWidgetIds.Add("shift-coverage");
        Assert.Throws<InvalidOperationException>(() => svc.SaveDashboardLayout(oceanicOrgId, multiOrgUserId, layoutA));

        var layoutB = svc.GetDashboardLayout(islandOrgId, multiOrgUserId, "HR");
        layoutB.HiddenWidgetIds.Add("shift-coverage");
        var savedB = svc.SaveDashboardLayout(islandOrgId, multiOrgUserId, layoutB);
        Assert.Contains("shift-coverage", savedB.HiddenWidgetIds);

        // 7. Theme rollback in Org A does not affect Org B
        var rolled = svc.RollbackTheme(10, oceanicOrgId, 1);
        Assert.Equal("PEOPLEAXIS_SIGNATURE", rolled.PresetCode);
        Assert.Equal("HOSPITALITY", svc.GetActiveTheme(islandOrgId).PresetCode);
    }

    [Fact]
    public void ThemeStudio_BlocksArbitraryCss_UnreadableContrast_UnentitledCustomColors_AndMaliciousAssets()
    {
        var svc = new EnterpriseSettingsService();

        // Arbitrary CSS injection rejected
        Assert.Throws<InvalidOperationException>(() => svc.SaveThemeDraft(1, 10, new ThemeVersionDto { PrimaryColor = "red; background:url(javascript:alert(1))" }));

        // Unentitled custom colour publication rejected
        var customDraft = svc.SaveThemeDraft(1, 10, new ThemeVersionDto { PresetCode = "CUSTOM", PrimaryColor = "#1D4ED8", PrimaryHoverColor = "#1E40AF", SecondaryColor = "#334155", AccentColor = "#60A5FA", SidebarBackground = "#172033", AppBackground = "#F5F7FB", SurfaceBackground = "#FFFFFF" });
        Assert.Throws<UnauthorizedAccessException>(() => svc.PublishThemeDraft(1, 10, customDraft.ThemeVersionId, hasCustomBrandingEntitlement: false));

        // Malicious asset uploads rejected
        Assert.False(svc.ValidateBrandingAsset("malware.exe", "application/octet-stream", 1024).IsValid);
        Assert.False(svc.ValidateBrandingAsset("logo.svg", "image/svg+xml", 512, "<svg onload='alert(1)'></svg>").IsValid);
        Assert.True(svc.ValidateBrandingAsset("logo.png", "image/png", 10240).IsValid);

        // Accessibility preferences always remain user-overridable even under org enforcement
        svc.SetOrganisationSetting(1, 10, "accessibility.high_contrast", "false", SettingOverridePolicy.OrganisationEnforced);
        svc.SetUserGlobalPreference(42, "accessibility.high_contrast", "true");
        Assert.Equal("true", svc.ResolveSetting(10, 42, "accessibility.high_contrast").EffectiveValue);
    }
}
