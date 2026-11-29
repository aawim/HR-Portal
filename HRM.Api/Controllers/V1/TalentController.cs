using HRM.Api.Infrastructure;
using HRM.TalentManagement.Application.Abstractions;
using HRM.TalentManagement.Application.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers.V1;

[Route("api/v1/talent")]
public sealed class TalentController(
    ITalentFrameworkService frameworks,
    ITalentCycleService cycles,
    ITalentAssessmentService assessments,
    ITalentCalibrationService calibration,
    ITalentDevelopmentService development,
    ITalentSuccessionService succession,
    ITalentInsightService insights,
    HRM.Services.TalentOperationsService operations,
    ITalentMatrixService matrix,
    ITalentAnalyticsService analytics) : HrmApiController
{
    [HttpGet("frameworks")]
    public async Task<ActionResult<IReadOnlyList<TalentFrameworkSummaryDto>>> Frameworks(CancellationToken ct) => Ok(await frameworks.ListAsync(ct));

    [HttpGet("frameworks/{id:int}")]
    public async Task<ActionResult<TalentFrameworkVersionDto>> Framework(int id, CancellationToken ct)
        => await frameworks.GetActiveVersionAsync(id, ct) is { } row ? Ok(row) : NotFound();

    [HttpPost("frameworks/default")]
    public async Task<IActionResult> EnsureDefault(CancellationToken ct) { await frameworks.EnsureDefaultFrameworkAsync(ct); return NoContent(); }

    [HttpPost("frameworks")]
    public async Task<ActionResult<TalentActionResult>> SaveFramework([FromBody] SaveTalentFrameworkRequest request, CancellationToken ct)
        => Ok(await frameworks.SaveAsync(request, ct));

    [HttpGet("cycles")]
    public async Task<ActionResult<IReadOnlyList<TalentCycleDto>>> Cycles(CancellationToken ct) => Ok(await cycles.ListAsync(ct));

    [HttpPost("cycles")]
    public async Task<ActionResult<TalentActionResult>> SaveCycle([FromBody] SaveTalentCycleRequest request, CancellationToken ct)
        => Ok(await cycles.SaveAsync(request, ct));

    [HttpPost("cycles/{id:int}/publish")]
    public async Task<ActionResult<TalentActionResult>> Publish(int id, CancellationToken ct) => Ok(await cycles.PublishAsync(id, ct));

    [HttpPost("cycles/{id:int}/advance")]
    public async Task<ActionResult<TalentActionResult>> Advance(int id, [FromBody] CycleActionRequest request, CancellationToken ct)
        => Ok(await cycles.AdvanceAsync(id, request.Status ?? string.Empty, request.Reason, ct));

    [HttpPost("cycles/{id:int}/cancel")]
    public async Task<ActionResult<TalentActionResult>> Cancel(int id, [FromBody] CycleActionRequest request, CancellationToken ct)
        => Ok(await cycles.CancelAsync(id, request.Reason ?? string.Empty, ct));

    [HttpGet("matrix")]
    public async Task<ActionResult<TalentMatrixDto>> Matrix([FromQuery] int? cycleId, [FromQuery] int? organisationStructureId,
        [FromQuery] int? jobTypeId, CancellationToken ct) => Ok(await matrix.GetMatrixAsync(new()
        { CycleId = cycleId, OrganisationStructureId = organisationStructureId, JobTypeId = jobTypeId }, ct));

    [HttpGet("dashboard")]
    public async Task<ActionResult<TalentDashboardDto>> Dashboard([FromQuery] int? cycleId, CancellationToken ct)
        => Ok(await analytics.GetDashboardAsync(cycleId, ct));

    [HttpGet("assessments")]
    public async Task<ActionResult<TalentPagedResult<TalentAssessmentListItemDto>>> Assessments([FromQuery] TalentAssessmentFilter filter, CancellationToken ct)
        => Ok(await assessments.ListAsync(filter, ct));

    [HttpGet("assessments/{id:int}")]
    public async Task<ActionResult<TalentAssessmentDetailDto>> Assessment(int id, CancellationToken ct)
        => await assessments.GetAsync(id, ct) is { } row ? Ok(row) : NotFound();

    [HttpPost("assessments/ratings")]
    public async Task<ActionResult<TalentActionResult>> SaveRatings([FromBody] SaveTalentRatingsRequest request, CancellationToken ct)
        => Ok(await assessments.SaveRatingsAsync(request, ct));

    [HttpPost("assessments/{id:int}/evidence")]
    public async Task<ActionResult<TalentActionResult>> CollectEvidence(int id, CancellationToken ct) => Ok(await assessments.CollectEvidenceAsync(id, ct));

    [HttpPost("assessments/{id:int}/recalculate")]
    public async Task<ActionResult<TalentActionResult>> Recalculate(int id, CancellationToken ct) => Ok(await assessments.RecalculateAsync(id, ct));

    [HttpPost("assessments/{id:int}/approve")]
    public async Task<ActionResult<TalentActionResult>> Approve(int id, [FromBody] AssessmentActionRequest request, CancellationToken ct)
        => Ok(await assessments.ApproveAsync(id, request.Comment, ct));

    [HttpPost("assessments/{id:int}/finalise")]
    public async Task<ActionResult<TalentActionResult>> Finalise(int id, CancellationToken ct) => Ok(await assessments.FinaliseAsync(id, ct));

    [HttpPost("assessments/{id:int}/reopen")]
    public async Task<ActionResult<TalentActionResult>> Reopen(int id, [FromBody] AssessmentActionRequest request, CancellationToken ct)
        => Ok(await assessments.ReopenAsync(id, request.Reason ?? string.Empty, ct));

    [HttpPost("assessments/{id:int}/acknowledge")]
    public async Task<ActionResult<TalentActionResult>> Acknowledge(int id, [FromBody] AssessmentActionRequest request, CancellationToken ct)
        => Ok(await assessments.AcknowledgeAsync(id, request.Comment, ct));

    [HttpGet("employees/{individualId:int}/profile")]
    public async Task<ActionResult<TalentEmployeeProfileDto>> Profile(int individualId, CancellationToken ct)
        => await assessments.GetEmployeeProfileAsync(individualId, ct) is { } row ? Ok(row) : NotFound();

    [HttpGet("calibration/{cycleId:int}")]
    public async Task<ActionResult<IReadOnlyList<TalentCalibrationAdjustmentDto>>> Calibration(int cycleId, CancellationToken ct) => Ok(await calibration.ListAdjustmentsAsync(cycleId, ct));
    [HttpPost("calibration/proposals")]
    public async Task<ActionResult<TalentActionResult>> ProposeCalibration([FromBody] ProposeCalibrationAdjustmentRequest request, CancellationToken ct) => Ok(await calibration.ProposeAsync(request, ct));
    [HttpPost("calibration/decisions")]
    public async Task<ActionResult<TalentActionResult>> DecideCalibration([FromBody] DecideCalibrationAdjustmentRequest request, CancellationToken ct) => Ok(await calibration.DecideAsync(request, ct));

    [HttpGet("development-plans")]
    public async Task<ActionResult<IReadOnlyList<TalentDevelopmentPlanDto>>> DevelopmentPlans([FromQuery] int? individualId, CancellationToken ct) => Ok(await development.ListAsync(individualId, ct));
    [HttpGet("development-plans/suggestions/{assessmentId:int}")]
    public async Task<ActionResult<IReadOnlyList<TalentDevelopmentObjectiveDto>>> DevelopmentSuggestions(int assessmentId, CancellationToken ct) => Ok(await development.SuggestAsync(assessmentId, ct));
    [HttpPost("development-plans")]
    public async Task<ActionResult<TalentActionResult>> SaveDevelopmentPlan([FromBody] SaveDevelopmentPlanRequest request, CancellationToken ct) => Ok(await development.SaveAsync(request, ct));
    [HttpPost("development-plans/{id:int}/approve")]
    public async Task<ActionResult<TalentActionResult>> ApproveDevelopmentPlan(int id, CancellationToken ct) => Ok(await development.ApproveAsync(id, ct));
    [HttpPost("development-plans/progress")]
    public async Task<ActionResult<TalentActionResult>> DevelopmentProgress([FromBody] UpdateDevelopmentProgressRequest request, CancellationToken ct) => Ok(await development.UpdateProgressAsync(request, ct));

    [HttpGet("succession")]
    public async Task<ActionResult<IReadOnlyList<TalentCriticalPositionDto>>> Succession(CancellationToken ct) => Ok(await succession.ListAsync(ct));
    [HttpPost("succession/positions")]
    public async Task<ActionResult<TalentActionResult>> SaveCriticalPosition([FromBody] SaveCriticalPositionRequest request, CancellationToken ct) => Ok(await succession.SaveCriticalPositionAsync(request, ct));
    [HttpPost("succession/candidates")]
    public async Task<ActionResult<TalentActionResult>> SaveSuccessionCandidate([FromBody] SaveSuccessionCandidateRequest request, CancellationToken ct) => Ok(await succession.SaveCandidateAsync(request, ct));
    [HttpDelete("succession/candidates/{id:int}")]
    public async Task<ActionResult<TalentActionResult>> RemoveSuccessionCandidate(int id, CancellationToken ct) => Ok(await succession.RemoveCandidateAsync(id, ct));

    [HttpGet("reports/cycles/{cycleId:int}.csv")]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(HrmRateLimitPolicies.Export)]
    public async Task<IActionResult> ExportCycle(int cycleId, CancellationToken ct)
    {
        var export = await operations.ExportCycleCsvAsync(cycleId, ct);
        return File(export.Content, export.ContentType, export.FileName);
    }

    [HttpGet("assessments/{id:int}/insight")]
    public async Task<ActionResult<TalentInsightDto>> Insight(int id, CancellationToken ct)
        => await insights.GetAsync(id, ct) is { } row ? Ok(row) : NotFound();

    public sealed class CycleActionRequest { public string? Status { get; set; } public string? Reason { get; set; } }
    public sealed class AssessmentActionRequest { public string? Comment { get; set; } public string? Reason { get; set; } }
}
