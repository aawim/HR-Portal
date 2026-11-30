using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using HRM.TalentManagement.Application.Abstractions;
using HRM.TalentManagement.Application.Contracts;

namespace HRM.UI.Services;

public sealed class TalentApiClient(HttpClient http) : ITalentFrameworkService, ITalentCycleService, ITalentAssessmentService, ITalentMatrixService, ITalentCalibrationService, ITalentDevelopmentService, ITalentSuccessionService, ITalentAnalyticsService, ITalentInsightService
{
    private static async Task<T> Read<T>(HttpResponseMessage response, CancellationToken ct)
    {
        using (response)
        {
            if (response.StatusCode == HttpStatusCode.Forbidden)
                throw new InvalidOperationException("You do not have permission to perform this Talent Management action. Contact your administrator to request access.");
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                throw new InvalidOperationException("Your session has expired. Sign in again to continue.");
            if (!response.IsSuccessStatusCode)
            {
                var message = $"Talent Management could not complete the request (HTTP {(int)response.StatusCode}). Please try again.";
                try
                {
                    var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(cancellationToken: ct);
                    if (!string.IsNullOrWhiteSpace(problem?.Title)) message = problem.Title;
                }
                catch (JsonException) { }
                throw new InvalidOperationException(message);
            }
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct) ?? throw new InvalidOperationException("Talent Management returned an empty response.");
        }
    }
    public async Task<IReadOnlyList<TalentFrameworkSummaryDto>> ListAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<TalentFrameworkSummaryDto>>("api/v1/talent/frameworks", ct) ?? [];
    public Task<TalentFrameworkVersionDto?> GetActiveVersionAsync(int frameworkId, CancellationToken ct = default)
        => http.GetFromJsonAsync<TalentFrameworkVersionDto>($"api/v1/talent/frameworks/{frameworkId}", ct);
    public async Task<TalentActionResult> SaveAsync(SaveTalentFrameworkRequest request, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync("api/v1/talent/frameworks", request, ct), ct);
    public async Task EnsureDefaultFrameworkAsync(CancellationToken ct = default)
    {
        using var response = await http.PostAsync("api/v1/talent/frameworks/default", null, ct);
        response.EnsureSuccessStatusCode();
    }

    async Task<IReadOnlyList<TalentCycleDto>> ITalentCycleService.ListAsync(CancellationToken ct)
        => await http.GetFromJsonAsync<List<TalentCycleDto>>("api/v1/talent/cycles", ct) ?? [];
    public async Task<TalentActionResult> SaveAsync(SaveTalentCycleRequest request, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync("api/v1/talent/cycles", request, ct), ct);
    public async Task<TalentActionResult> PublishAsync(int cycleId, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsync($"api/v1/talent/cycles/{cycleId}/publish", null, ct), ct);
    public async Task<TalentActionResult> AdvanceAsync(int cycleId, string targetStatus, string? reason, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync($"api/v1/talent/cycles/{cycleId}/advance", new { status = targetStatus, reason }, ct), ct);
    public async Task<TalentActionResult> CancelAsync(int cycleId, string reason, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync($"api/v1/talent/cycles/{cycleId}/cancel", new { reason }, ct), ct);

    public async Task<TalentMatrixDto> GetMatrixAsync(TalentAssessmentFilter filter, CancellationToken ct = default)
    {
        var parts = new List<string>();
        if (filter.CycleId.HasValue) parts.Add("cycleId=" + filter.CycleId.Value);
        if (filter.OrganisationStructureId.HasValue) parts.Add("organisationStructureId=" + filter.OrganisationStructureId.Value);
        if (filter.JobTypeId.HasValue) parts.Add("jobTypeId=" + filter.JobTypeId.Value);
        return await http.GetFromJsonAsync<TalentMatrixDto>("api/v1/talent/matrix" + (parts.Count == 0 ? "" : "?" + string.Join("&", parts)), ct)
            ?? throw new InvalidOperationException("Talent matrix was not returned.");
    }
    public async Task<TalentDashboardDto> GetDashboardAsync(int? cycleId, CancellationToken ct = default)
        => await http.GetFromJsonAsync<TalentDashboardDto>("api/v1/talent/dashboard" + (cycleId.HasValue ? $"?cycleId={cycleId}" : ""), ct)
            ?? throw new InvalidOperationException("Talent dashboard was not returned.");

    public async Task<TalentPagedResult<TalentAssessmentListItemDto>> ListAsync(TalentAssessmentFilter filter, CancellationToken ct = default)
    {
        var parts = new List<string> { $"page={filter.Page}", $"pageSize={filter.PageSize}" };
        if (filter.CycleId.HasValue) parts.Add($"cycleId={filter.CycleId}");
        if (!string.IsNullOrWhiteSpace(filter.Status)) parts.Add("status=" + Uri.EscapeDataString(filter.Status));
        if (!string.IsNullOrWhiteSpace(filter.Search)) parts.Add("search=" + Uri.EscapeDataString(filter.Search));
        if (filter.PendingOnly) parts.Add("pendingOnly=true");
        if (filter.MineAsEvaluator) parts.Add("mineAsEvaluator=true");
        return await http.GetFromJsonAsync<TalentPagedResult<TalentAssessmentListItemDto>>("api/v1/talent/assessments?" + string.Join("&", parts), ct)
            ?? new([], 0, filter.Page, filter.PageSize);
    }
    public Task<TalentAssessmentDetailDto?> GetAsync(int assessmentId, CancellationToken ct = default)
        => http.GetFromJsonAsync<TalentAssessmentDetailDto>($"api/v1/talent/assessments/{assessmentId}", ct);
    public async Task<TalentActionResult> SaveRatingsAsync(SaveTalentRatingsRequest request, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync("api/v1/talent/assessments/ratings", request, ct), ct);
    public async Task<TalentActionResult> CollectEvidenceAsync(int assessmentId, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsync($"api/v1/talent/assessments/{assessmentId}/evidence", null, ct), ct);
    public async Task<TalentActionResult> RecalculateAsync(int assessmentId, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsync($"api/v1/talent/assessments/{assessmentId}/recalculate", null, ct), ct);
    public async Task<TalentActionResult> ApproveAsync(int assessmentId, string? comment, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync($"api/v1/talent/assessments/{assessmentId}/approve", new { comment }, ct), ct);
    public async Task<TalentActionResult> FinaliseAsync(int assessmentId, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsync($"api/v1/talent/assessments/{assessmentId}/finalise", null, ct), ct);
    public async Task<TalentActionResult> ReopenAsync(int assessmentId, string reason, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync($"api/v1/talent/assessments/{assessmentId}/reopen", new { reason }, ct), ct);
    public async Task<TalentActionResult> AcknowledgeAsync(int assessmentId, string? comment, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync($"api/v1/talent/assessments/{assessmentId}/acknowledge", new { comment }, ct), ct);
    public Task<TalentEmployeeProfileDto?> GetEmployeeProfileAsync(int individualId, CancellationToken ct = default)
        => http.GetFromJsonAsync<TalentEmployeeProfileDto>($"api/v1/talent/employees/{individualId}/profile", ct);

    public async Task<IReadOnlyList<TalentCalibrationAdjustmentDto>> ListAdjustmentsAsync(int cycleId, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<TalentCalibrationAdjustmentDto>>($"api/v1/talent/calibration/{cycleId}", ct) ?? [];
    public async Task<TalentActionResult> ProposeAsync(ProposeCalibrationAdjustmentRequest request, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync("api/v1/talent/calibration/proposals", request, ct), ct);
    public async Task<TalentActionResult> DecideAsync(DecideCalibrationAdjustmentRequest request, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync("api/v1/talent/calibration/decisions", request, ct), ct);

    public async Task<IReadOnlyList<TalentDevelopmentPlanDto>> ListAsync(int? individualId, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<TalentDevelopmentPlanDto>>("api/v1/talent/development-plans" + (individualId.HasValue ? $"?individualId={individualId}" : ""), ct) ?? [];
    public async Task<IReadOnlyList<TalentDevelopmentObjectiveDto>> SuggestAsync(int assessmentId, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<TalentDevelopmentObjectiveDto>>($"api/v1/talent/development-plans/suggestions/{assessmentId}", ct) ?? [];
    public async Task<TalentActionResult> SaveAsync(SaveDevelopmentPlanRequest request, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync("api/v1/talent/development-plans", request, ct), ct);
    public async Task<TalentActionResult> ApproveAsync(int planId, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsync($"api/v1/talent/development-plans/{planId}/approve", null, ct), ct);
    public async Task<TalentActionResult> UpdateProgressAsync(UpdateDevelopmentProgressRequest request, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync("api/v1/talent/development-plans/progress", request, ct), ct);

    async Task<IReadOnlyList<TalentCriticalPositionDto>> ITalentSuccessionService.ListAsync(CancellationToken ct)
        => await http.GetFromJsonAsync<List<TalentCriticalPositionDto>>("api/v1/talent/succession", ct) ?? [];
    public async Task<TalentActionResult> SaveCriticalPositionAsync(SaveCriticalPositionRequest request, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync("api/v1/talent/succession/positions", request, ct), ct);
    public async Task<TalentActionResult> SaveCandidateAsync(SaveSuccessionCandidateRequest request, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.PostAsJsonAsync("api/v1/talent/succession/candidates", request, ct), ct);
    public async Task<TalentActionResult> RemoveCandidateAsync(int candidateId, CancellationToken ct = default)
        => await Read<TalentActionResult>(await http.DeleteAsync($"api/v1/talent/succession/candidates/{candidateId}", ct), ct);

    public async Task<(byte[] Content, string FileName)> ExportCycleCsvAsync(int cycleId, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/v1/talent/reports/cycles/{cycleId}.csv", ct); response.EnsureSuccessStatusCode();
        var name = response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName ?? $"Talent_Cycle_{cycleId}.csv";
        return (await response.Content.ReadAsByteArrayAsync(ct), name.Trim('"'));
    }
    Task<TalentInsightDto?> ITalentInsightService.GetAsync(int assessmentId, CancellationToken ct)
        => http.GetFromJsonAsync<TalentInsightDto>($"api/v1/talent/assessments/{assessmentId}/insight", ct);
}
