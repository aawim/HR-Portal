using HRM.Application.Services.SaaS;
using HRM.Components;
using HRM.Core.Constants;
using HRM.Core.DTOs.SaaS;
using Xunit;

namespace HRM.UI.UnitTests;

public sealed class PeopleAxisBrandingAndIconTests
{
    [Fact]
    public void ThemeService_KeepsOnlineAdminSuperAdminAndDeveloperDistinct()
    {
        var themeService = new ThemeService();

        var online = themeService.GetPortalTheme("online");
        var admin = themeService.GetPortalTheme("admin");
        var superAdmin = themeService.GetPortalTheme("superadmin");
        var developer = themeService.GetPortalTheme("developer");

        Assert.Equal("portal-online", online.ShellCssClass);
        Assert.Equal("portal-admin", admin.ShellCssClass);
        Assert.Equal("portal-superadmin", superAdmin.ShellCssClass);
        Assert.Equal("portal-developer", developer.ShellCssClass);

        var distinctSidebarColors = new[]
        {
            online.SidebarColorLight,
            admin.SidebarColorLight,
            superAdmin.SidebarColorLight,
            developer.SidebarColorLight
        }.Distinct(StringComparer.OrdinalIgnoreCase).Count();

        Assert.Equal(4, distinctSidebarColors);
        Assert.Equal("#ADD8E6", superAdmin.SidebarColorLight, ignoreCase: true);
    }

    [Fact]
    public void AppIcon_ResolvesAllPeopleAxisModuleIcons()
    {
        foreach (var module in PeopleAxisModules.All)
        {
            var resolved = AppIcon.Resolve(module.IconName);
            Assert.StartsWith("bi-", resolved);
            Assert.NotEqual("bi-circle", resolved);
        }
    }

    [Fact]
    public void ThemeService_BuildsCssCustomPropertiesFromEffectiveBranding()
    {
        var themeService = new ThemeService();
        var vars = themeService.BuildCssVariables(
            new EffectiveBrandingDto
            {
                BrandNavyColor = "#101D36",
                PrimaryColor = "#2563EB",
                SecondaryColor = "#0D9488",
                AccentColor = "#60A5FA"
            },
            new UserAppearancePreferences { FontSizePercent = 105, CompactDensity = true });

        Assert.Equal("#101D36", vars["--pa-brand-navy"]);
        Assert.Equal("#2563EB", vars["--pa-primary"]);
        Assert.Equal("105%", vars["--pa-font-scale"]);
        Assert.Equal("0.5rem", vars["--pa-density-gap"]);
    }
}
