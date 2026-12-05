using System.Net.Http.Json;
using HRM.WorkManagement.Contracts;

namespace HRM.UI.Services;

public sealed class WorkManagementApiClient(HttpClient http)
{
    public Task<WorkOrganisationSettingsDto?> GetSettingsAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<WorkOrganisationSettingsDto>("api/work-management/settings", ct);

    public async Task<WorkOrganisationSettingsDto?> SaveSettingsAsync(WorkOrganisationSettingsDto dto, CancellationToken ct = default)
    {
        var resp = await http.PutAsJsonAsync("api/work-management/settings", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<WorkOrganisationSettingsDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<WorkPlanTemplateDto>> ListTemplatesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<WorkPlanTemplateDto>>("api/work-management/templates", ct) ?? [];

    public async Task<IReadOnlyList<EvaluationFrameworkDto>> ListFrameworksAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<EvaluationFrameworkDto>>("api/work-management/frameworks", ct) ?? [];

    public async Task<IReadOnlyList<ExternalWorkAdapterDescriptor>> ListExternalAdaptersAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<ExternalWorkAdapterDescriptor>>("api/work-management/external-adapters", ct) ?? [];

    public async Task<IReadOnlyList<WorkPlanDto>> ListWorkPlansAsync(bool ownOnly = false, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<WorkPlanDto>>($"api/work-management/work-plans?ownOnly={ownOnly.ToString().ToLowerInvariant()}", ct) ?? [];

    public async Task<WorkPlanDto?> GenerateWorkPlanAsync(string templateCode, string period = "2026-Annual", CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/work-management/work-plans/generate", new { TemplateCode = templateCode, EvaluationPeriod = period }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<WorkPlanDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<WorkItemDto>> ListWorkItemsAsync(bool ownOnly = false, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<WorkItemDto>>($"api/work-management/work-items?ownOnly={ownOnly.ToString().ToLowerInvariant()}", ct) ?? [];

    public async Task<WorkItemDto?> CreatePlannedWorkAsync(WorkItemDto dto, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/work-management/work-items/planned", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<WorkItemDto>(cancellationToken: ct);
    }

    public async Task<WorkItemDto?> RecordUnplannedWorkAsync(WorkItemDto dto, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/work-management/work-items/unplanned", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<WorkItemDto>(cancellationToken: ct);
    }

    public async Task<WorkItemDto?> DisputeWorkItemAsync(long workItemId, string reason, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync($"api/work-management/work-items/{workItemId}/dispute", new { Reason = reason }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<WorkItemDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<WorkItemDto>> BatchApproveAsync(List<long> ids, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/work-management/approval-batches", ids, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<List<WorkItemDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<IReadOnlyList<WorkCaptureRuleDto>> ListCaptureRulesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<WorkCaptureRuleDto>>("api/work-management/capture-rules", ct) ?? [];

    public async Task<CaptureRuleSimulationResultDto?> SimulateCaptureRuleAsync(WorkCaptureEventDto evt, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/work-management/capture-rules/simulate", evt, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<CaptureRuleSimulationResultDto>(cancellationToken: ct);
    }

    public Task<EmployeeWorkDashboardDto?> GetEmployeeDashboardAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<EmployeeWorkDashboardDto>("api/work-management/employee-dashboard", ct);

    public Task<TeamWorkDashboardDto?> GetTeamDashboardAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<TeamWorkDashboardDto>("api/work-management/team-dashboard", ct);
}
