using HRM.Application.Interfaces.SaaS;
using HRM.Application.Interfaces.Settings;
using HRM.Core.Constants;
using HRM.Core.DTOs.Settings;
using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers.Settings;

[ApiController]
[Route("api/settings")]
[Authorize]
public sealed class EnterpriseSettingsController : ControllerBase
{
    private readonly IEnterpriseSettingsService _settings;
    private readonly IFeatureEntitlementService _entitlements;
    private readonly IUserAccessService _userAccess;

    public EnterpriseSettingsController(
        IEnterpriseSettingsService settings,
        IFeatureEntitlementService entitlements,
        IUserAccessService userAccess)
    {
        _settings = settings;
        _entitlements = entitlements;
        _userAccess = userAccess;
    }

    private async Task<(long UserId, long OrgId, bool IsAdmin, bool IsSuperAdmin)> RequireActorAsync()
    {
        var actor = await _userAccess.RequireContextAsync();
        var userId = actor.UserId > 0 ? actor.UserId : 1;
        var orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.BusinessEntityId;
        if (orgId <= 0) orgId = 1;
        var isAdmin = actor.IsSuperAdministrator || await _userAccess.HasPermissionAsync("Admin");
        return (userId, orgId, isAdmin, actor.IsSuperAdministrator);
    }

    [HttpGet("definitions")]
    public ActionResult<IReadOnlyList<SettingDefinitionDto>> GetDefinitions() => Ok(_settings.GetSettingDefinitions());

    [HttpGet("effective")]
    public async Task<ActionResult<IReadOnlyList<EffectiveSettingDto>>> GetEffectiveSettings([FromQuery] string? workspaceKey = null)
    {
        var (userId, orgId, _, _) = await RequireActorAsync();
        return Ok(_settings.ResolveEffectiveSettings(orgId, userId, workspaceKey));
    }

    [HttpPut("platform")]
    public async Task<IActionResult> SetPlatformSetting([FromBody] UpdatePolicySettingRequest request)
    {
        var (userId, _, _, isSuper) = await RequireActorAsync();
        if (!isSuper) return Forbid();
        _settings.SetPlatformSetting(userId, request.Key, request.Value, request.Policy);
        return Ok();
    }

    [HttpPut("organisation")]
    public async Task<IActionResult> SetOrganisationSetting([FromBody] UpdatePolicySettingRequest request)
    {
        var (userId, orgId, isAdmin, _) = await RequireActorAsync();
        if (!isAdmin) return Forbid();
        _settings.SetOrganisationSetting(userId, orgId, request.Key, request.Value, request.Policy, request.Reason);
        return Ok();
    }

    [HttpPut("user/global")]
    public async Task<IActionResult> SetUserGlobal([FromBody] UpdatePreferenceRequest request)
    {
        var (userId, _, _, _) = await RequireActorAsync();
        _settings.SetUserGlobalPreference(userId, request.Key, request.Value);
        return Ok();
    }

    [HttpPut("user/organisation")]
    public async Task<IActionResult> SetUserOrg([FromBody] UpdatePreferenceRequest request)
    {
        var (userId, orgId, _, _) = await RequireActorAsync();
        _settings.SetUserOrganisationPreference(orgId, userId, request.Key, request.Value);
        return Ok();
    }

    [HttpDelete("user/organisation/{key}")]
    public async Task<IActionResult> ResetUserOrg(string key)
    {
        var (userId, orgId, _, _) = await RequireActorAsync();
        _settings.ResetUserOrganisationPreference(orgId, userId, key);
        return Ok();
    }

    // --- Theme Studio ---
    [HttpGet("themes/presets")]
    public ActionResult<IReadOnlyList<ThemePresetDto>> GetPresets() => Ok(_settings.GetThemePresets());

    [HttpGet("themes/active")]
    public async Task<ActionResult<ThemeVersionDto>> GetActiveTheme()
    {
        var (_, orgId, _, _) = await RequireActorAsync();
        return Ok(_settings.GetActiveTheme(orgId));
    }

    [HttpGet("themes/versions")]
    public async Task<ActionResult<IReadOnlyList<ThemeVersionDto>>> ListThemeVersions()
    {
        var (_, orgId, _, _) = await RequireActorAsync();
        return Ok(_settings.ListThemeVersions(orgId));
    }

    [HttpPost("themes/drafts")]
    public async Task<ActionResult<ThemeVersionDto>> SaveThemeDraft([FromBody] ThemeVersionDto draft)
    {
        var (userId, orgId, isAdmin, _) = await RequireActorAsync();
        if (!isAdmin) return Forbid();
        return Ok(_settings.SaveThemeDraft(userId, orgId, draft));
    }

    [HttpPost("themes/drafts/{themeVersionId:long}/publish")]
    public async Task<ActionResult<ThemeVersionDto>> PublishThemeDraft(long themeVersionId, CancellationToken ct)
    {
        var (userId, orgId, isAdmin, _) = await RequireActorAsync();
        if (!isAdmin) return Forbid();
        var ent = await _entitlements.EvaluateAsync((int)orgId, FeatureKeys.EnterpriseCustomBranding, true, ct);
        return Ok(_settings.PublishThemeDraft(userId, orgId, themeVersionId, ent.IsSubscriptionEnabled));
    }

    [HttpPost("themes/rollback/{versionNumber:int}")]
    public async Task<ActionResult<ThemeVersionDto>> RollbackTheme(int versionNumber)
    {
        var (userId, orgId, isAdmin, _) = await RequireActorAsync();
        if (!isAdmin) return Forbid();
        return Ok(_settings.RollbackTheme(userId, orgId, versionNumber));
    }

    // --- Dashboards, Favourites, Command Palette & History ---
    [HttpGet("widgets")]
    public ActionResult<IReadOnlyList<DashboardWidgetDefinitionDto>> GetWidgets() => Ok(_settings.GetWidgetRegistry());

    [HttpGet("dashboards/{workspaceKey}")]
    public async Task<ActionResult<UserDashboardLayoutDto>> GetDashboardLayout(string workspaceKey)
    {
        var (userId, orgId, _, _) = await RequireActorAsync();
        return Ok(_settings.GetDashboardLayout(orgId, userId, workspaceKey));
    }

    [HttpPut("dashboards")]
    public async Task<ActionResult<UserDashboardLayoutDto>> SaveDashboardLayout([FromBody] UserDashboardLayoutDto layout)
    {
        var (userId, orgId, _, _) = await RequireActorAsync();
        return Ok(_settings.SaveDashboardLayout(orgId, userId, layout));
    }

    [HttpGet("command-palette")]
    public async Task<ActionResult<IReadOnlyList<CommandPaletteItemDto>>> SearchCommandPalette([FromQuery] string? q = null)
    {
        var (_, orgId, isAdmin, isSuper) = await RequireActorAsync();
        return Ok(_settings.SearchCommandPalette(orgId, q ?? string.Empty, isAdmin, isSuper));
    }

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<SettingsChangeHistoryDto>>> GetHistory([FromQuery] int take = 100)
    {
        var (_, orgId, isAdmin, isSuper) = await RequireActorAsync();
        if (!isAdmin && !isSuper) return Forbid();
        return Ok(_settings.ListChangeHistory(isSuper ? null : orgId, take));
    }

    public sealed record UpdatePolicySettingRequest(string Key, string Value, SettingOverridePolicy Policy = SettingOverridePolicy.UserOverridable, string? Reason = null);
    public sealed record UpdatePreferenceRequest(string Key, string Value);
}
