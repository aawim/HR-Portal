using HRM.TalentManagement.Application.Contracts;

namespace HRM.TalentManagement.Application.Abstractions;

public interface ITalentFrameworkService
{
    Task<IReadOnlyList<TalentFrameworkSummaryDto>> ListAsync(CancellationToken ct = default);
    Task<TalentFrameworkVersionDto?> GetActiveVersionAsync(int frameworkId, CancellationToken ct = default);
    Task<TalentActionResult> SaveAsync(SaveTalentFrameworkRequest request, CancellationToken ct = default);
    Task EnsureDefaultFrameworkAsync(CancellationToken ct = default);
}

public interface ITalentCycleService
{
    Task<IReadOnlyList<TalentCycleDto>> ListAsync(CancellationToken ct = default);
    Task<TalentActionResult> SaveAsync(SaveTalentCycleRequest request, CancellationToken ct = default);
    Task<TalentActionResult> PublishAsync(int cycleId, CancellationToken ct = default);
    Task<TalentActionResult> AdvanceAsync(int cycleId, string targetStatus, string? reason, CancellationToken ct = default);
    Task<TalentActionResult> CancelAsync(int cycleId, string reason, CancellationToken ct = default);
}

public interface ITalentAssessmentService
{
    Task<TalentPagedResult<TalentAssessmentListItemDto>> ListAsync(TalentAssessmentFilter filter, CancellationToken ct = default);
    Task<TalentAssessmentDetailDto?> GetAsync(int assessmentId, CancellationToken ct = default);
    Task<TalentActionResult> SaveRatingsAsync(SaveTalentRatingsRequest request, CancellationToken ct = default);
    Task<TalentActionResult> CollectEvidenceAsync(int assessmentId, CancellationToken ct = default);
    Task<TalentActionResult> RecalculateAsync(int assessmentId, CancellationToken ct = default);
    Task<TalentActionResult> ApproveAsync(int assessmentId, string? comment, CancellationToken ct = default);
    Task<TalentActionResult> FinaliseAsync(int assessmentId, CancellationToken ct = default);
    Task<TalentActionResult> ReopenAsync(int assessmentId, string reason, CancellationToken ct = default);
    Task<TalentActionResult> AcknowledgeAsync(int assessmentId, string? comment, CancellationToken ct = default);
    Task<TalentEmployeeProfileDto?> GetEmployeeProfileAsync(int individualId, CancellationToken ct = default);
}

public interface ITalentMatrixService
{
    Task<TalentMatrixDto> GetMatrixAsync(TalentAssessmentFilter filter, CancellationToken ct = default);
}

public interface ITalentCalibrationService
{
    Task<IReadOnlyList<TalentCalibrationAdjustmentDto>> ListAdjustmentsAsync(int cycleId, CancellationToken ct = default);
    Task<TalentActionResult> ProposeAsync(ProposeCalibrationAdjustmentRequest request, CancellationToken ct = default);
    Task<TalentActionResult> DecideAsync(DecideCalibrationAdjustmentRequest request, CancellationToken ct = default);
}

public interface ITalentDevelopmentService
{
    Task<IReadOnlyList<TalentDevelopmentPlanDto>> ListAsync(int? individualId, CancellationToken ct = default);
    Task<IReadOnlyList<TalentDevelopmentObjectiveDto>> SuggestAsync(int assessmentId, CancellationToken ct = default);
    Task<TalentActionResult> SaveAsync(SaveDevelopmentPlanRequest request, CancellationToken ct = default);
    Task<TalentActionResult> ApproveAsync(int planId, CancellationToken ct = default);
    Task<TalentActionResult> UpdateProgressAsync(UpdateDevelopmentProgressRequest request, CancellationToken ct = default);
}

public interface ITalentSuccessionService
{
    Task<IReadOnlyList<TalentCriticalPositionDto>> ListAsync(CancellationToken ct = default);
    Task<TalentActionResult> SaveCriticalPositionAsync(SaveCriticalPositionRequest request, CancellationToken ct = default);
    Task<TalentActionResult> SaveCandidateAsync(SaveSuccessionCandidateRequest request, CancellationToken ct = default);
    Task<TalentActionResult> RemoveCandidateAsync(int candidateId, CancellationToken ct = default);
}

public interface ITalentAnalyticsService
{
    Task<TalentDashboardDto> GetDashboardAsync(int? cycleId, CancellationToken ct = default);
}

public interface ITalentInsightService
{
    Task<TalentInsightDto?> GetAsync(int assessmentId, CancellationToken ct = default);
}

/// <summary>Typed HTTP client abstraction consumed by HRM.UI. Implemented over /api/talent/*.</summary>
public interface ITalentApiClient :
    ITalentFrameworkService, ITalentCycleService, ITalentAssessmentService, ITalentMatrixService,
    ITalentCalibrationService, ITalentDevelopmentService, ITalentSuccessionService, ITalentAnalyticsService
{
}
