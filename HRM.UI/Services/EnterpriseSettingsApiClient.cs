using System.Net.Http.Json;
using HRM.Core.DTOs.Settings;

namespace HRM.UI.Services;

/// <summary>
/// Typed HTTP client bridging HRM.UI to HRM.Api (/api/settings) for Multi-Tenant Settings,
/// Theme Studio, Personalisation Policies, Configurable Dashboards, and Ctrl+K Command Palette.
/// </summary>
public sealed class EnterpriseSettingsApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<SettingDefinitionDto>> GetDefinitionsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<SettingDefinitionDto>>("api/settings/definitions", ct) ?? [];

    public async Task<IReadOnlyList<EffectiveSettingDto>> GetEffectiveSettingsAsync(string? workspaceKey = null, CancellationToken ct = default)
    {
        var url = string.IsNullOrWhiteSpace(workspaceKey) ? "api/settings/effective" : $"api/settings/effective?workspaceKey={Uri.EscapeDataString(workspaceKey)}";
        return await http.GetFromJsonAsync<List<EffectiveSettingDto>>(url, ct) ?? [];
    }

    public async Task SetOrganisationSettingAsync(string key, string value, SettingOverridePolicy policy, string? reason = null, CancellationToken ct = default)
    {
        var resp = await http.PutAsJsonAsync("api/settings/organisation", new { Key = key, Value = value, Policy = policy, Reason = reason }, ct);
        resp.EnsureSuccessStatusCode();
    }

    public async Task SetUserOrganisationPreferenceAsync(string key, string value, CancellationToken ct = default)
    {
        var resp = await http.PutAsJsonAsync("api/settings/user/organisation", new { Key = key, Value = value }, ct);
        resp.EnsureSuccessStatusCode();
    }

    public async Task SetUserGlobalPreferenceAsync(string key, string value, CancellationToken ct = default)
    {
        var resp = await http.PutAsJsonAsync("api/settings/user/global", new { Key = key, Value = value }, ct);
        resp.EnsureSuccessStatusCode();
    }

    public async Task ResetUserOrganisationPreferenceAsync(string key, CancellationToken ct = default)
    {
        var resp = await http.DeleteAsync($"api/settings/user/organisation/{Uri.EscapeDataString(key)}", ct);
        resp.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<ThemePresetDto>> GetThemePresetsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<ThemePresetDto>>("api/settings/themes/presets", ct) ?? [];

    public Task<ThemeVersionDto?> GetActiveThemeAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<ThemeVersionDto>("api/settings/themes/active", ct);

    public async Task<IReadOnlyList<ThemeVersionDto>> ListThemeVersionsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<ThemeVersionDto>>("api/settings/themes/versions", ct) ?? [];

    public async Task<ThemeVersionDto?> SaveThemeDraftAsync(ThemeVersionDto draft, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/settings/themes/drafts", draft, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ThemeVersionDto>(cancellationToken: ct);
    }

    public async Task<ThemeVersionDto?> PublishThemeDraftAsync(long themeVersionId, CancellationToken ct = default)
    {
        var resp = await http.PostAsync($"api/settings/themes/drafts/{themeVersionId}/publish", null, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ThemeVersionDto>(cancellationToken: ct);
    }

    public async Task<ThemeVersionDto?> RollbackThemeAsync(int versionNumber, CancellationToken ct = default)
    {
        var resp = await http.PostAsync($"api/settings/themes/rollback/{versionNumber}", null, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ThemeVersionDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<DashboardWidgetDefinitionDto>> GetWidgetsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<DashboardWidgetDefinitionDto>>("api/settings/widgets", ct) ?? [];

    public Task<UserDashboardLayoutDto?> GetDashboardLayoutAsync(string workspaceKey, CancellationToken ct = default)
        => http.GetFromJsonAsync<UserDashboardLayoutDto>($"api/settings/dashboards/{Uri.EscapeDataString(workspaceKey)}", ct);

    public async Task<UserDashboardLayoutDto?> SaveDashboardLayoutAsync(UserDashboardLayoutDto layout, CancellationToken ct = default)
    {
        var resp = await http.PutAsJsonAsync("api/settings/dashboards", layout, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<UserDashboardLayoutDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<CommandPaletteItemDto>> SearchCommandPaletteAsync(string query, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<CommandPaletteItemDto>>($"api/settings/command-palette?q={Uri.EscapeDataString(query ?? "")}", ct) ?? [];

    public async Task<IReadOnlyList<SettingsChangeHistoryDto>> GetChangeHistoryAsync(int take = 100, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<SettingsChangeHistoryDto>>($"api/settings/history?take={take}", ct) ?? [];
}
