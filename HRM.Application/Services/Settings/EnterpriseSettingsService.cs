using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;
using HRM.Application.Interfaces.Settings;
using HRM.Core.Constants;
using HRM.Core.DTOs.Settings;

namespace HRM.Application.Services.Settings;

public sealed partial class EnterpriseSettingsService : IEnterpriseSettingsService
{
    private static readonly IReadOnlyList<SettingDefinitionDto> Definitions = BuildDefinitions();
    private static readonly IReadOnlyDictionary<string, SettingDefinitionDto> DefinitionsByKey =
        Definitions.ToDictionary(d => d.Key, StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlyList<ThemePresetDto> Presets = BuildPresets();
    private static readonly IReadOnlyList<DashboardWidgetDefinitionDto> Widgets = BuildWidgets();

    private readonly ConcurrentDictionary<string, (string Value, SettingOverridePolicy Policy)> _platformSettings = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<(long OrgId, string Key), (string Value, SettingOverridePolicy Policy)> _orgSettings = new();
    private readonly ConcurrentDictionary<(long UserId, string Key), string> _userGlobalPrefs = new();
    private readonly ConcurrentDictionary<(long OrgId, long UserId, string Key), string> _userOrgPrefs = new();
    private readonly ConcurrentDictionary<long, int> _orgPolicyVersions = new();

    private readonly ConcurrentDictionary<long, List<ThemeVersionDto>> _orgThemeVersions = new();
    private readonly ConcurrentDictionary<long, HashSet<string>> _orgMandatoryWidgets = new();
    private readonly ConcurrentDictionary<(long OrgId, long UserId, string Workspace), UserDashboardLayoutDto> _dashboardLayouts = new();
    private readonly ConcurrentDictionary<(long OrgId, long UserId), HashSet<string>> _userFavourites = new();
    private readonly ConcurrentQueue<SettingsChangeHistoryDto> _history = new();

    private long _nextThemeVersionId = 1000;

    public IReadOnlyList<SettingDefinitionDto> GetSettingDefinitions() => Definitions;
    public IReadOnlyList<ThemePresetDto> GetThemePresets() => Presets;
    public IReadOnlyList<DashboardWidgetDefinitionDto> GetWidgetRegistry() => Widgets;

    public string BuildCacheKey(long organisationId, long userId, string? workspaceKey = null)
    {
        var activeTheme = GetActiveTheme(organisationId);
        var polVer = _orgPolicyVersions.GetValueOrDefault(organisationId, 1);
        return $"pa:settings:org:{organisationId}:u:{userId}:ws:{workspaceKey ?? "default"}:tv:{activeTheme.VersionNumber}:pv:{polVer}";
    }

    public IReadOnlyList<EffectiveSettingDto> ResolveEffectiveSettings(long organisationId, long userId, string? workspaceKey = null) =>
        Definitions.Select(d => ResolveSetting(organisationId, userId, d.Key, workspaceKey)).ToList();

    public EffectiveSettingDto ResolveSetting(long organisationId, long userId, string key, string? workspaceKey = null)
    {
        if (!DefinitionsByKey.TryGetValue(key, out var def))
            throw new KeyNotFoundException($"Setting '{key}' is not registered in the PeopleAxis Settings Registry.");

        var effectiveValue = def.DefaultValue;
        var sourceScope = SettingScope.Platform;
        var appliedPolicy = def.AllowUserOverride ? SettingOverridePolicy.UserOverridable : SettingOverridePolicy.OrganisationEnforced;
        var isLocked = !def.AllowUserOverride;
        string? lockReason = isLocked ? "Managed by organisation configuration." : null;

        if (_platformSettings.TryGetValue(key, out var plat))
        {
            effectiveValue = plat.Value;
            appliedPolicy = plat.Policy;
            if (plat.Policy == SettingOverridePolicy.PlatformEnforced && !def.IsAccessibilitySetting)
            {
                return new EffectiveSettingDto
                {
                    Key = def.Key, DisplayName = def.DisplayName, Category = def.Category,
                    EffectiveValue = effectiveValue, SourceScope = SettingScope.Platform,
                    AppliedPolicy = plat.Policy, IsInherited = true, IsLocked = true,
                    LockReason = "Enforced by platform policy.", CanUserOverride = false
                };
            }
        }

        if (_orgSettings.TryGetValue((organisationId, key), out var org))
        {
            effectiveValue = org.Value;
            sourceScope = SettingScope.Organisation;
            appliedPolicy = org.Policy;
            if (org.Policy == SettingOverridePolicy.OrganisationEnforced && !def.IsAccessibilitySetting)
            {
                return new EffectiveSettingDto
                {
                    Key = def.Key, DisplayName = def.DisplayName, Category = def.Category,
                    EffectiveValue = effectiveValue, SourceScope = SettingScope.Organisation,
                    AppliedPolicy = org.Policy, IsInherited = true, IsLocked = true,
                    LockReason = "Enforced by your organisation administrator.", CanUserOverride = false
                };
            }
        }

        if (def.AllowUserOverride || def.IsAccessibilitySetting)
        {
            if (_userGlobalPrefs.TryGetValue((userId, key), out var ug))
            {
                effectiveValue = ug;
                sourceScope = SettingScope.UserGlobal;
            }
            if (_userOrgPrefs.TryGetValue((organisationId, userId, key), out var uo))
            {
                effectiveValue = uo;
                sourceScope = SettingScope.UserOrganisation;
            }
        }

        return new EffectiveSettingDto
        {
            Key = def.Key,
            DisplayName = def.DisplayName,
            Category = def.Category,
            EffectiveValue = effectiveValue,
            SourceScope = sourceScope,
            AppliedPolicy = appliedPolicy,
            IsInherited = sourceScope is SettingScope.Platform or SettingScope.Organisation,
            IsLocked = isLocked && !def.IsAccessibilitySetting,
            LockReason = def.IsAccessibilitySetting ? null : lockReason,
            CanUserOverride = def.IsAccessibilitySetting || (!isLocked && appliedPolicy is SettingOverridePolicy.UserOverridable or SettingOverridePolicy.Inherited)
        };
    }

    public void SetPlatformSetting(long actorUserId, string key, string value, SettingOverridePolicy policy = SettingOverridePolicy.UserOverridable)
    {
        var def = ValidateSettingValue(key, value);
        var prev = _platformSettings.TryGetValue(key, out var existing) ? existing.Value : def.DefaultValue;
        _platformSettings[key] = (value, policy);
        RecordHistory(null, actorUserId, SettingScope.Platform, key, prev, value, $"Platform policy: {policy}");
    }

    public void SetOrganisationSetting(long actorUserId, long organisationId, string key, string value, SettingOverridePolicy policy = SettingOverridePolicy.UserOverridable, string? reason = null)
    {
        var def = ValidateSettingValue(key, value);
        if (_platformSettings.TryGetValue(key, out var plat) && plat.Policy == SettingOverridePolicy.PlatformEnforced)
            throw new InvalidOperationException($"Setting '{key}' is enforced at the platform level and cannot be overridden by an organisation.");

        var prev = _orgSettings.TryGetValue((organisationId, key), out var existing) ? existing.Value : def.DefaultValue;
        _orgSettings[(organisationId, key)] = (value, policy);
        _orgPolicyVersions.AddOrUpdate(organisationId, 2, (_, v) => v + 1);
        RecordHistory(organisationId, actorUserId, SettingScope.Organisation, key, prev, value, reason ?? $"Policy: {policy}");
    }

    public void SetUserGlobalPreference(long userId, string key, string value)
    {
        var def = ValidateSettingValue(key, value);
        if (!def.AllowUserOverride && !def.IsAccessibilitySetting)
            throw new InvalidOperationException($"Setting '{key}' is organisation-owned and cannot be modified as a personal preference.");
        _userGlobalPrefs[(userId, key)] = value;
    }

    public void SetUserOrganisationPreference(long organisationId, long userId, string key, string value)
    {
        var def = ValidateSettingValue(key, value);
        var current = ResolveSetting(organisationId, userId, key);
        if (current.IsLocked && !def.IsAccessibilitySetting)
            throw new InvalidOperationException($"Preference '{key}' is locked: {current.LockReason ?? "Enforced by organisation policy."}");

        _userOrgPrefs[(organisationId, userId, key)] = value;
    }

    public void ResetUserOrganisationPreference(long organisationId, long userId, string key)
    {
        _userOrgPrefs.TryRemove((organisationId, userId, key), out _);
    }

    // -------------------------------------------------------------------------
    // Theme Studio (Immutable Published Versions + WCAG 2.2 AA Contrast)
    // -------------------------------------------------------------------------
    public ThemeVersionDto GetActiveTheme(long organisationId)
    {
        var list = _orgThemeVersions.GetOrAdd(organisationId, id =>
        [
            new ThemeVersionDto
            {
                ThemeVersionId = Interlocked.Increment(ref _nextThemeVersionId),
                OrganisationId = id,
                VersionNumber = 1,
                PresetCode = "PEOPLEAXIS_SIGNATURE",
                PrimaryColor = "#4F46E5",
                PrimaryHoverColor = "#4338CA",
                SecondaryColor = "#334155",
                AccentColor = "#818CF8",
                SidebarBackground = "#172033",
                AppBackground = "#F5F7FB",
                SurfaceBackground = "#FFFFFF",
                Status = "Published",
                PrimaryContrastRatio = ComputeContrastRatio("#4F46E5", "#FFFFFF"),
                PublishedAtUtc = DateTime.UtcNow
            }
        ]);

        lock (list)
        {
            return list.LastOrDefault(v => v.Status == "Published") ?? list[0];
        }
    }

    public IReadOnlyList<ThemeVersionDto> ListThemeVersions(long organisationId)
    {
        var active = GetActiveTheme(organisationId);
        var list = _orgThemeVersions[organisationId];
        lock (list) { return list.OrderByDescending(v => v.VersionNumber).ToList(); }
    }

    public ThemeVersionDto SaveThemeDraft(long actorUserId, long organisationId, ThemeVersionDto draft)
    {
        ValidateThemeColors(draft);
        var list = _orgThemeVersions.GetOrAdd(organisationId, _ => [GetActiveTheme(organisationId)]);
        lock (list)
        {
            var nextNum = list.Max(v => v.VersionNumber) + 1;
            var newDraft = new ThemeVersionDto
            {
                ThemeVersionId = Interlocked.Increment(ref _nextThemeVersionId),
                OrganisationId = organisationId,
                VersionNumber = nextNum,
                PresetCode = draft.PresetCode,
                PrimaryColor = draft.PrimaryColor,
                PrimaryHoverColor = draft.PrimaryHoverColor,
                SecondaryColor = draft.SecondaryColor,
                AccentColor = draft.AccentColor,
                SidebarBackground = draft.SidebarBackground,
                AppBackground = draft.AppBackground,
                SurfaceBackground = draft.SurfaceBackground,
                FontFamily = draft.FontFamily,
                DefaultDensity = draft.DefaultDensity,
                DefaultAppearanceMode = draft.DefaultAppearanceMode,
                CustomAppName = draft.CustomAppName,
                LogoUrl = draft.LogoUrl,
                CompactLogoUrl = draft.CompactLogoUrl,
                FaviconUrl = draft.FaviconUrl,
                WhiteLabelEnabled = draft.WhiteLabelEnabled,
                Status = "Draft",
                PrimaryContrastRatio = ComputeContrastRatio(draft.PrimaryColor, "#FFFFFF"),
                UpdatedAtUtc = DateTime.UtcNow
            };
            list.Add(newDraft);
            return newDraft;
        }
    }

    public ThemeVersionDto PublishThemeDraft(long actorUserId, long organisationId, long themeVersionId, bool hasCustomBrandingEntitlement = true)
    {
        var list = _orgThemeVersions.GetOrAdd(organisationId, _ => [GetActiveTheme(organisationId)]);
        lock (list)
        {
            var draft = list.FirstOrDefault(v => v.ThemeVersionId == themeVersionId)
                        ?? throw new KeyNotFoundException("Theme draft not found for this organisation.");

            if (draft.Status == "Published")
                throw new InvalidOperationException("Published theme versions are immutable and cannot be re-published in place.");

            var isBuiltInPreset = Presets.Any(p =>
                p.PresetCode.Equals(draft.PresetCode, StringComparison.OrdinalIgnoreCase) &&
                p.PrimaryColor.Equals(draft.PrimaryColor, StringComparison.OrdinalIgnoreCase) &&
                p.SidebarBackground.Equals(draft.SidebarBackground, StringComparison.OrdinalIgnoreCase));

            if (!isBuiltInPreset && !hasCustomBrandingEntitlement)
                throw new UnauthorizedAccessException("Custom brand colours and Theme Studio publication require an eligible branding subscription entitlement.");

            ValidateThemeColors(draft);

            // WCAG 2.2 AA readability validation (primary must have >= 3.0 large/UI contrast against white or dark foreground)
            var ratioWhite = ComputeContrastRatio(draft.PrimaryColor, "#FFFFFF");
            var ratioDark = ComputeContrastRatio(draft.PrimaryColor, "#0F172A");
            if (Math.Max(ratioWhite, ratioDark) < 3.5)
                throw new InvalidOperationException($"Primary colour '{draft.PrimaryColor}' fails WCAG readability validation.");

            foreach (var prev in list.Where(v => v.Status == "Published"))
                prev.Status = "Superseded";

            draft.Status = "Published";
            draft.PublishedByUserId = actorUserId;
            draft.PublishedAtUtc = DateTime.UtcNow;
            draft.PrimaryContrastRatio = Math.Round(Math.Max(ratioWhite, ratioDark), 2);
            _orgPolicyVersions.AddOrUpdate(organisationId, 2, (_, v) => v + 1);

            RecordHistory(organisationId, actorUserId, SettingScope.Organisation, "theme.published", null, $"v{draft.VersionNumber} ({draft.PresetCode} / {draft.PrimaryColor})", "Theme published");
            return draft;
        }
    }

    public ThemeVersionDto RollbackTheme(long actorUserId, long organisationId, int targetVersionNumber)
    {
        var list = _orgThemeVersions.GetOrAdd(organisationId, _ => [GetActiveTheme(organisationId)]);
        ThemeVersionDto clone;
        lock (list)
        {
            var target = list.FirstOrDefault(v => v.VersionNumber == targetVersionNumber)
                         ?? throw new KeyNotFoundException($"Theme version {targetVersionNumber} not found.");

            clone = new ThemeVersionDto
            {
                OrganisationId = organisationId,
                PresetCode = target.PresetCode,
                PrimaryColor = target.PrimaryColor,
                PrimaryHoverColor = target.PrimaryHoverColor,
                SecondaryColor = target.SecondaryColor,
                AccentColor = target.AccentColor,
                SidebarBackground = target.SidebarBackground,
                AppBackground = target.AppBackground,
                SurfaceBackground = target.SurfaceBackground,
                FontFamily = target.FontFamily,
                DefaultDensity = target.DefaultDensity,
                DefaultAppearanceMode = target.DefaultAppearanceMode,
                CustomAppName = target.CustomAppName,
                LogoUrl = target.LogoUrl,
                CompactLogoUrl = target.CompactLogoUrl,
                FaviconUrl = target.FaviconUrl,
                WhiteLabelEnabled = target.WhiteLabelEnabled
            };
        }

        var draft = SaveThemeDraft(actorUserId, organisationId, clone);
        var published = PublishThemeDraft(actorUserId, organisationId, draft.ThemeVersionId, hasCustomBrandingEntitlement: true);
        RecordHistory(organisationId, actorUserId, SettingScope.Organisation, "theme.rollback", null, $"Rolled back to v{targetVersionNumber} as v{published.VersionNumber}", "Auditable theme rollback");
        return published;
    }

    public double ComputeContrastRatio(string hexColorA, string hexColorB)
    {
        var l1 = RelativeLuminance(hexColorA);
        var l2 = RelativeLuminance(hexColorB);
        var lighter = Math.Max(l1, l2);
        var darker = Math.Min(l1, l2);
        return Math.Round((lighter + 0.05) / (darker + 0.05), 2);
    }

    public BrandingAssetValidationResult ValidateBrandingAsset(string fileName, string contentType, long byteLength, string? textSnippet = null)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return new(false, "Filename is required.");
        if (byteLength <= 0 || byteLength > 2 * 1024 * 1024)
            return new(false, "Branding assets must be between 1 byte and 2 MB.");

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp" or ".ico" or ".svg"))
            return new(false, $"Unsupported file extension '{ext}'. Executable, HTML, and script files are prohibited.");

        if (ext == ".svg" && !string.IsNullOrWhiteSpace(textSnippet))
        {
            if (textSnippet.Contains("<script", StringComparison.OrdinalIgnoreCase) ||
                textSnippet.Contains("onload=", StringComparison.OrdinalIgnoreCase) ||
                textSnippet.Contains("javascript:", StringComparison.OrdinalIgnoreCase))
            {
                return new(false, "Unsanitised SVG containing script or event handlers is prohibited.");
            }
        }

        return new(true, null, contentType);
    }

    // -------------------------------------------------------------------------
    // Dashboards, Favourites, Command Palette & History
    // -------------------------------------------------------------------------
    public void SetMandatoryOrganisationWidgets(long actorUserId, long organisationId, IEnumerable<string> widgetIds)
    {
        _orgMandatoryWidgets[organisationId] = new HashSet<string>(widgetIds, StringComparer.OrdinalIgnoreCase);
        RecordHistory(organisationId, actorUserId, SettingScope.Organisation, "dashboard.mandatory_widgets", null, string.Join(",", widgetIds), "Updated mandatory org widgets");
    }

    public UserDashboardLayoutDto GetDashboardLayout(long organisationId, long userId, string workspaceKey)
    {
        return _dashboardLayouts.GetOrAdd((organisationId, userId, workspaceKey), _ => new UserDashboardLayoutDto
        {
            OrganisationId = organisationId,
            UserId = userId,
            WorkspaceKey = workspaceKey,
            OrderedWidgetIds = Widgets
                .Where(w => w.SupportedWorkspaces.Contains(workspaceKey, StringComparer.OrdinalIgnoreCase))
                .Select(w => w.WidgetId)
                .ToList()
        });
    }

    public UserDashboardLayoutDto SaveDashboardLayout(long organisationId, long userId, UserDashboardLayoutDto layout)
    {
        var mandatory = _orgMandatoryWidgets.GetValueOrDefault(organisationId) ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var w in Widgets.Where(x => x.IsMandatoryByDefault))
            mandatory.Add(w.WidgetId);

        foreach (var hidden in layout.HiddenWidgetIds)
        {
            if (mandatory.Contains(hidden))
                throw new InvalidOperationException($"Widget '{hidden}' is mandated by your organisation and cannot be hidden.");
        }

        layout.OrganisationId = organisationId;
        layout.UserId = userId;
        layout.UpdatedAtUtc = DateTime.UtcNow;
        _dashboardLayouts[(organisationId, userId, layout.WorkspaceKey)] = layout;
        return layout;
    }

    public IReadOnlyList<string> GetUserFavourites(long organisationId, long userId) =>
        _userFavourites.TryGetValue((organisationId, userId), out var set) ? set.OrderBy(x => x).ToList() : [];

    public void ToggleUserFavourite(long organisationId, long userId, string route)
    {
        var set = _userFavourites.GetOrAdd((organisationId, userId), _ => new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        lock (set)
        {
            if (!set.Add(route)) set.Remove(route);
        }
    }

    public IReadOnlyList<CommandPaletteItemDto> SearchCommandPalette(long organisationId, string query, bool isAdmin, bool isSuperAdmin)
    {
        var all = new List<CommandPaletteItemDto>
        {
            new("my-settings", "My Settings & Appearance", "Personal", "/online/settings", "Manage theme, density, accessibility, language, and notifications", "Sliders"),
            new("my-home", "Employee Workspace", "Workspace", "/online", "Attendance, leave, payroll slips, and personal requests", "Home")
        };

        if (isAdmin || isSuperAdmin)
        {
            all.AddRange([
                new("org-settings", "Organisation Settings Centre", "Administration", "/admin/settings/enterprise", "Organisation profile, regional settings, personalisation policies, and audit history", "Settings"),
                new("theme-studio", "Organisation Theme Studio", "Branding", "/admin/settings/theme-studio", "Visual presets, live preview, WCAG validation, publish & rollback", "Palette"),
                new("org-iam", "Organisation IAM & Access Control", "Security", "/admin/administration", "Users, custom roles, permission matrix, invitations, and access reviews", "ShieldCheck"),
                new("template-centre", "Template Centre & Solution Packs", "Provisioning", "/admin/administration/templates", "Industry packs, rotation designer, 3-way upgrades, and assignment policies", "Layers"),
                new("onboarding-wizard", "10-Step Organisation Onboarding Wizard", "Provisioning", "/admin/onboarding/wizard", "Guided industry & work planning setup", "Sparkles"),
                new("industry-ws", "Multi-Industry Workspace", "Operations", "/admin/organisation/industry-workspace", "Hospitality, Academic, Expatriate, NGO & Retail operations", "PanelsTopLeft"),
                new("integrations", "Enterprise Integrations & SAP Hub", "Integrations", "/admin/integrations", "SAP S/4HANA, ECC, SuccessFactors, REST, and SFTP connectors", "Plug"),
                new("payroll", "Payroll Processing", "Finance", "/admin/payroll/payroll", "Payroll runs, adjustments, and SAP posting", "CreditCard")
            ]);
        }

        if (isSuperAdmin)
        {
            all.AddRange([
                new("platform-iam", "Platform IAM Governance", "Platform", "/platform/administration", "Administration modes, demo sandboxes, and controlled support access", "Shield"),
                new("platform-prov", "Platform Solution Packs & Global Templates", "Platform", "/platform/provisioning/dashboard", "Manage hierarchical industries, operating models, and published packs", "Boxes"),
                new("super-subs", "Platform Subscriptions & Billing", "Platform", "/superadmin/subscriptions", "Commercial plans, tenants, and invoices", "CreditCard")
            ]);
        }

        if (string.IsNullOrWhiteSpace(query))
            return all;

        return all.Where(x =>
            x.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            x.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            x.Description.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public IReadOnlyList<SettingsChangeHistoryDto> ListChangeHistory(long? organisationId = null, int take = 100) =>
        _history
            .Where(h => !organisationId.HasValue || h.OrganisationId == organisationId.Value)
            .OrderByDescending(h => h.TimestampUtc)
            .Take(Math.Clamp(take, 1, 500))
            .ToList();

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------
    private SettingDefinitionDto ValidateSettingValue(string key, string value)
    {
        if (!DefinitionsByKey.TryGetValue(key, out var def))
            throw new KeyNotFoundException($"Unknown setting key '{key}'.");

        if (def.AllowedValues.Count > 0 && !def.AllowedValues.Contains(value, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Invalid value '{value}' for setting '{key}'. Allowed: {string.Join(", ", def.AllowedValues)}.");

        return def;
    }

    private static void ValidateThemeColors(ThemeVersionDto t)
    {
        foreach (var (name, hex) in new[] { ("PrimaryColor", t.PrimaryColor), ("PrimaryHoverColor", t.PrimaryHoverColor), ("SecondaryColor", t.SecondaryColor), ("AccentColor", t.AccentColor), ("SidebarBackground", t.SidebarBackground), ("AppBackground", t.AppBackground), ("SurfaceBackground", t.SurfaceBackground) })
        {
            if (string.IsNullOrWhiteSpace(hex) || !HexRegex().IsMatch(hex.Trim()))
                throw new InvalidOperationException($"Theme token '{name}' must be a valid 6-digit hex colour (e.g. #4F46E5). Arbitrary CSS is prohibited.");
        }
    }

    private static double RelativeLuminance(string hex)
    {
        var clean = hex.Trim().TrimStart('#');
        var r = int.Parse(clean[..2], NumberStyles.HexNumber) / 255.0;
        var g = int.Parse(clean[2..4], NumberStyles.HexNumber) / 255.0;
        var b = int.Parse(clean[4..6], NumberStyles.HexNumber) / 255.0;
        static double Linear(double c) => c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        return 0.2126 * Linear(r) + 0.7152 * Linear(g) + 0.0722 * Linear(b);
    }

    private void RecordHistory(long? orgId, long actorUserId, SettingScope scope, string key, string? prev, string? next, string? reason)
    {
        _history.Enqueue(new SettingsChangeHistoryDto
        {
            OrganisationId = orgId,
            ActorUserId = actorUserId,
            Scope = scope,
            SettingKey = key,
            PreviousValue = prev,
            NewValue = next,
            Reason = reason,
            TimestampUtc = DateTime.UtcNow
        });
        while (_history.Count > 2000 && _history.TryDequeue(out _)) { }
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled)]
    private static partial Regex HexRegex();

    private static List<SettingDefinitionDto> BuildDefinitions() =>
    [
        new() { Key = "appearance.mode", DisplayName = "Appearance Mode", Description = "Light, Dark, or System appearance.", Category = "Appearance", ValueType = SettingValueType.Enum, DefaultValue = "Light", AllowedValues = ["Light", "Dark", "System"], AllowUserOverride = true },
        new() { Key = "appearance.personal_accent", DisplayName = "Personal Accent Colour", Description = "Optional personal accent colour where permitted by organisation.", Category = "Appearance", ValueType = SettingValueType.String, DefaultValue = "#4F46E5", AllowUserOverride = true },
        new() { Key = "appearance.density", DisplayName = "Display Density", Description = "Compact, Comfortable, or Spacious UI spacing.", Category = "Appearance", ValueType = SettingValueType.Enum, DefaultValue = "Comfortable", AllowedValues = ["Compact", "Comfortable", "Spacious"], AllowUserOverride = true },
        new() { Key = "appearance.font_size", DisplayName = "Text Size", Description = "Text scale percentage (90% - 125%).", Category = "Appearance", ValueType = SettingValueType.Enum, DefaultValue = "100%", AllowedValues = ["90%", "100%", "110%", "120%"], AllowUserOverride = true, IsAccessibilitySetting = true },
        new() { Key = "navigation.sidebar_collapsed", DisplayName = "Collapsed Sidebar Default", Description = "Start with icon-only sidebar.", Category = "Navigation", ValueType = SettingValueType.Boolean, DefaultValue = "false", AllowedValues = ["true", "false"], AllowUserOverride = true },
        new() { Key = "workspace.default", DisplayName = "Default Workspace", Description = "Preferred landing workspace.", Category = "Workspace", ValueType = SettingValueType.Enum, DefaultValue = "Employee", AllowedValues = ["Employee", "HR", "Manager", "Payroll", "Executive", "Organisation"], AllowUserOverride = true },
        new() { Key = "regional.language", DisplayName = "Display Language", Description = "English (LTR) or Dhivehi (RTL).", Category = "Regional", ValueType = SettingValueType.Enum, DefaultValue = "en", AllowedValues = ["en", "dv"], AllowUserOverride = true },
        new() { Key = "regional.business_timezone", DisplayName = "Official Business Timezone", Description = "Authoritative timezone for attendance & payroll.", Category = "Regional", ValueType = SettingValueType.String, DefaultValue = "Indian/Maldives", AllowUserOverride = false },
        new() { Key = "regional.display_timezone", DisplayName = "Personal Display Timezone", Description = "Optional UI display timezone.", Category = "Regional", ValueType = SettingValueType.String, DefaultValue = "Indian/Maldives", AllowUserOverride = true },
        new() { Key = "regional.payroll_currency", DisplayName = "Official Payroll Currency", Description = "Organisation payroll currency code.", Category = "Regional", ValueType = SettingValueType.String, DefaultValue = "MVR", AllowUserOverride = false },
        new() { Key = "accessibility.high_contrast", DisplayName = "High Contrast Mode", Description = "WCAG AAA high-contrast borders and text.", Category = "Accessibility", ValueType = SettingValueType.Boolean, DefaultValue = "false", AllowedValues = ["true", "false"], AllowUserOverride = true, IsAccessibilitySetting = true },
        new() { Key = "accessibility.reduced_motion", DisplayName = "Reduced Motion", Description = "Disables non-essential UI transitions.", Category = "Accessibility", ValueType = SettingValueType.Boolean, DefaultValue = "false", AllowedValues = ["true", "false"], AllowUserOverride = true, IsAccessibilitySetting = true },
        new() { Key = "notifications.digest_frequency", DisplayName = "Notification Digest", Description = "Instant, Hourly, or Daily summary.", Category = "Notifications", ValueType = SettingValueType.Enum, DefaultValue = "Instant", AllowedValues = ["Instant", "Hourly", "Daily"], AllowUserOverride = true }
    ];

    private static List<ThemePresetDto> BuildPresets() =>
    [
        new() { PresetCode = "PEOPLEAXIS_SIGNATURE", Name = "PeopleAxis Signature", Description = "Default modern enterprise indigo & slate identity.", PrimaryColor = "#4F46E5", PrimaryHoverColor = "#4338CA", SecondaryColor = "#334155", AccentColor = "#818CF8", SidebarBackground = "#172033", AppBackground = "#F5F7FB", SurfaceBackground = "#FFFFFF" },
        new() { PresetCode = "CORPORATE", Name = "Corporate", Description = "Crisp royal blue & navy enterprise styling.", PrimaryColor = "#2563EB", PrimaryHoverColor = "#1D4ED8", SecondaryColor = "#334155", AccentColor = "#60A5FA", SidebarBackground = "#172B4D", AppBackground = "#F4F7FA", SurfaceBackground = "#FFFFFF" },
        new() { PresetCode = "HEALTHCARE", Name = "Healthcare", Description = "Calming clinical teal & deep spruce sidebar.", PrimaryColor = "#0D9488", PrimaryHoverColor = "#0F766E", SecondaryColor = "#115E59", AccentColor = "#5EEAD4", SidebarBackground = "#123C3D", AppBackground = "#F1F8F7", SurfaceBackground = "#FFFFFF" },
        new() { PresetCode = "HOSPITALITY", Name = "Hospitality", Description = "Refined resort gold & forest-green elegance.", PrimaryColor = "#926B27", PrimaryHoverColor = "#78561D", SecondaryColor = "#243C34", AccentColor = "#D6B77A", SidebarBackground = "#243C34", AppBackground = "#FAF8F2", SurfaceBackground = "#FFFFFF" },
        new() { PresetCode = "EXECUTIVE", Name = "Executive", Description = "Understated charcoal & slate minimalism.", PrimaryColor = "#475569", PrimaryHoverColor = "#334155", SecondaryColor = "#1E293B", AccentColor = "#94A3B8", SidebarBackground = "#18181B", AppBackground = "#F4F4F5", SurfaceBackground = "#FFFFFF" },
        new() { PresetCode = "EDUCATION", Name = "Education", Description = "Academic violet & deep plum navigation.", PrimaryColor = "#7C3AED", PrimaryHoverColor = "#6D28D9", SecondaryColor = "#4C1D95", AccentColor = "#C4B5FD", SidebarBackground = "#30204F", AppBackground = "#F8F5FC", SurfaceBackground = "#FFFFFF" },
        new() { PresetCode = "MINIMAL_LIGHT", Name = "Minimal Light", Description = "Ultra-clean monochrome daylight surface.", PrimaryColor = "#18181B", PrimaryHoverColor = "#27272A", SecondaryColor = "#52525B", AccentColor = "#71717A", SidebarBackground = "#27272A", AppBackground = "#FAFAFA", SurfaceBackground = "#FFFFFF" },
        new() { PresetCode = "MODERN_DARK", Name = "Modern Dark", Description = "Low-glare dark workspace for continuous ops.", PrimaryColor = "#6366F1", PrimaryHoverColor = "#4F46E5", SecondaryColor = "#94A3B8", AccentColor = "#818CF8", SidebarBackground = "#0B1120", AppBackground = "#0F172A", SurfaceBackground = "#1E293B", IsDarkPreset = true },
        new() { PresetCode = "OCEAN", Name = "Ocean", Description = "Marine cyan & deep ocean navigation.", PrimaryColor = "#0284C7", PrimaryHoverColor = "#0369A1", SecondaryColor = "#0C4A6E", AccentColor = "#38BDF8", SidebarBackground = "#082F49", AppBackground = "#F0F9FF", SurfaceBackground = "#FFFFFF" },
        new() { PresetCode = "FOREST", Name = "Forest", Description = "Natural emerald & woodland slate.", PrimaryColor = "#059669", PrimaryHoverColor = "#047857", SecondaryColor = "#065F46", AccentColor = "#34D399", SidebarBackground = "#064E3B", AppBackground = "#ECFDF5", SurfaceBackground = "#FFFFFF" },
        new() { PresetCode = "SLATE", Name = "Slate", Description = "Balanced cool grey enterprise workspace.", PrimaryColor = "#334155", PrimaryHoverColor = "#1E293B", SecondaryColor = "#64748B", AccentColor = "#94A3B8", SidebarBackground = "#0F172A", AppBackground = "#F8FAFC", SurfaceBackground = "#FFFFFF" },
        new() { PresetCode = "HIGH_CONTRAST", Name = "High Contrast", Description = "WCAG AAA maximum readability preset.", PrimaryColor = "#000000", PrimaryHoverColor = "#1E293B", SecondaryColor = "#0F172A", AccentColor = "#1D4ED8", SidebarBackground = "#000000", AppBackground = "#FFFFFF", SurfaceBackground = "#FFFFFF" }
    ];

    private static List<DashboardWidgetDefinitionDto> BuildWidgets() =>
    [
        new() { WidgetId = "total-workforce", DisplayName = "Total Workforce", Category = "Workforce", SupportedWorkspaces = ["HR", "Executive", "Organisation"], IsMandatoryByDefault = true },
        new() { WidgetId = "present-employees", DisplayName = "Present Employees", Category = "Attendance", SupportedWorkspaces = ["HR", "Manager", "Executive"] },
        new() { WidgetId = "on-leave", DisplayName = "Employees on Leave", Category = "Leave", SupportedWorkspaces = ["HR", "Manager"] },
        new() { WidgetId = "shift-coverage", DisplayName = "Shift Coverage", Category = "Work Planning", SupportedWorkspaces = ["HR", "Manager"] },
        new() { WidgetId = "attendance-exceptions", DisplayName = "Attendance Exceptions", Category = "Attendance", SupportedWorkspaces = ["HR", "Manager"] },
        new() { WidgetId = "pending-approvals", DisplayName = "Pending Approvals", Category = "Workflows", SupportedWorkspaces = ["HR", "Manager", "Executive", "Employee"], IsMandatoryByDefault = true },
        new() { WidgetId = "payroll-status", DisplayName = "Payroll Run Status", Category = "Payroll", SupportedWorkspaces = ["Payroll", "Executive"], RequiredFeatureKey = FeatureKeys.PayrollProcessing },
        new() { WidgetId = "upcoming-holidays", DisplayName = "Upcoming Holidays & Events", Category = "Calendar", SupportedWorkspaces = ["Employee", "HR", "Manager"] },
        new() { WidgetId = "my-tasks", DisplayName = "My Tasks & Requests", Category = "Operations", SupportedWorkspaces = ["Employee", "Manager"] },
        new() { WidgetId = "announcements", DisplayName = "Organisation Announcements", Category = "Communications", SupportedWorkspaces = ["Employee", "HR", "Manager", "Executive"] },
        new() { WidgetId = "quick-actions", DisplayName = "Quick Actions", Category = "Productivity", SupportedWorkspaces = ["Employee", "HR", "Manager", "Organisation"] }
    ];
}
