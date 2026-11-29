namespace HRM.TalentManagement.Application.Contracts;

public sealed record TalentCriterionDto(int CriterionId, string Code, string Dimension, string Name, string Description, decimal WeightPercent, bool IsMandatory, bool MandatoryEvidence, int SortOrder, IReadOnlyList<TalentRatingAnchorDto> Anchors);
public sealed record TalentRatingAnchorDto(int RatingValue, string Description);
public sealed record TalentSourceWeightDto(string SourceType, decimal PerformanceWeightPercent, decimal PotentialWeightPercent, bool IncludeInNumericalScore, int MinimumRespondentCount);
public sealed record TalentRatingScaleDto(int RatingValue, string Label, string Description);

public sealed record TalentFrameworkSummaryDto(int FrameworkId, string Code, string Name, string? Description, int ActiveVersionNumber, int ActiveVersionId, bool IsDefault, bool IsActive,
    string? JobFamily, string? GradeCode, int? JobTypeId, int? OrganisationStructureId, string? EmployeeCategory, DateTime EffectiveFrom, DateTime? EffectiveTo);

public sealed record TalentFrameworkVersionDto(int FrameworkId, int VersionId, int VersionNumber, string Name, decimal LowUpperThreshold, decimal HighLowerThreshold, int MaxRating,
    int MinimumEvaluatorSources, int MinimumPeerRespondents, bool RequireEvidenceForExtremeRatings, bool AllowNotApplicableReweighting, bool AllowMissingSourceReweighting,
    IReadOnlyList<TalentCriterionDto> Criteria, IReadOnlyList<TalentSourceWeightDto> SourceWeights, IReadOnlyList<TalentRatingScaleDto> RatingScale);

public sealed class SaveTalentFrameworkRequest
{
    public int? FrameworkId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsDefault { get; set; }
    public string? JobFamily { get; set; }
    public string? GradeCode { get; set; }
    public int? JobTypeId { get; set; }
    public int? OrganisationStructureId { get; set; }
    public string? EmployeeCategory { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public decimal LowUpperThreshold { get; set; } = 60m;
    public decimal HighLowerThreshold { get; set; } = 80m;
    public int MinimumEvaluatorSources { get; set; } = 1;
    public int MinimumPeerRespondents { get; set; } = 3;
    public string? VersionNotes { get; set; }
    public List<SaveTalentCriterion> Criteria { get; set; } = [];
    public List<TalentSourceWeightDto> SourceWeights { get; set; } = [];
}
public sealed class SaveTalentCriterion
{
    public string Code { get; set; } = string.Empty;
    public string Dimension { get; set; } = "Performance";
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal WeightPercent { get; set; }
    public bool IsMandatory { get; set; } = true;
    public bool MandatoryEvidence { get; set; }
    public List<TalentRatingAnchorDto> Anchors { get; set; } = [];
}

public sealed record TalentCycleDto(int CycleId, string Name, string AssessmentType, DateTime PeriodStart, DateTime PeriodEnd, DateTime SubmissionDeadline, DateTime? CalibrationDeadline,
    DateTime? ApprovalDeadline, string Status, int EmployeeCount, int SubmittedCount, int FinalisedCount, int? DefaultFrameworkId, DateTime? PublishedAtUtc);

public sealed class SaveTalentCycleRequest
{
    public int? CycleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AssessmentType { get; set; } = "Annual";
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public DateTime SubmissionDeadline { get; set; }
    public DateTime? CalibrationDeadline { get; set; }
    public DateTime? ApprovalDeadline { get; set; }
    public int? DefaultFrameworkId { get; set; }
    public int? OrganisationStructureId { get; set; }
    public int? JobTypeId { get; set; }
    public int ConcurrencyVersion { get; set; }
}

public sealed record TalentAssessmentListItemDto(int AssessmentId, int CycleId, string CycleName, int IndividualId, string EmployeeName, string? EmployeeNumber, string? JobTitle, string? Department,
    int JobId, int? OrganisationStructureId, string Status, decimal? PerformanceScore, decimal? PotentialScore, string? PerformanceBand, string? PotentialBand, int? BoxNumber, string? BoxName,
    decimal CompletenessPercent, decimal EvidenceCoveragePercent, bool HasDevelopmentPlan, bool IsFinal);

public sealed record TalentEvaluatorDto(int AssessmentEvaluatorId, int EvaluatorIndividualId, string? Name, string SourceType, bool CompletesPerformance, bool CompletesPotential, string Status, bool IsMine);
public sealed record TalentRatingDto(int CriterionId, string SourceType, string RatingState, decimal? Value, string? Comment, string? EvidenceReference);
public sealed record TalentEvidenceDto(long EvidenceId, int? CriterionId, string SourceModule, string SourceReference, string Summary, decimal? SuggestedRating, bool IsSystemGenerated, string? ContextNote);

public sealed record TalentDimensionSummaryDto(string Dimension, decimal? ScorePercent, string Band, decimal CompletenessPercent, decimal EvidenceCoveragePercent, IReadOnlyList<string> MissingMandatoryCriteria, bool IsComplete);

public sealed record TalentAssessmentDetailDto(TalentAssessmentListItemDto Header, string FrameworkName, int FrameworkVersionNumber, IReadOnlyList<TalentCriterionDto> Criteria,
    IReadOnlyList<TalentRatingScaleDto> RatingScale, IReadOnlyList<TalentEvaluatorDto> Evaluators, IReadOnlyList<TalentRatingDto> MyRatings, IReadOnlyList<TalentRatingDto> AggregatedRatings,
    IReadOnlyList<TalentEvidenceDto> Evidence, TalentDimensionSummaryDto Performance, TalentDimensionSummaryDto Potential, bool CanFinalise, string? CareerAspiration, string? CareerPathway,
    bool CanSubmit, bool CanCalibrate, bool CanApprove, bool CanFinalise2, bool CanReopen, bool IsSelf, int ConcurrencyVersion, string? MyEvaluatorSource, string MyEvaluatorStatus);

public sealed class SaveTalentRatingsRequest
{
    public int AssessmentId { get; set; }
    public string SourceType { get; set; } = "DirectSupervisor";
    public int ConcurrencyVersion { get; set; }
    public string? OverallComment { get; set; }
    public string? CareerAspiration { get; set; }
    public string? CareerPathway { get; set; }
    public bool Submit { get; set; }
    public List<TalentRatingDto> Ratings { get; set; } = [];
}

public sealed class TalentAssessmentFilter
{
    public int? CycleId { get; set; }
    public string? Status { get; set; }
    public int? OrganisationStructureId { get; set; }
    public int? JobTypeId { get; set; }
    public string? Search { get; set; }
    public int? BoxNumber { get; set; }
    public bool PendingOnly { get; set; }
    public bool MineAsEvaluator { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public string? SortBy { get; set; }
    public bool Descending { get; set; }
}
public sealed record TalentPagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

public sealed record TalentMatrixCellDto(int BoxNumber, string Code, string Name, string Description, string ColorHex, string PerformanceBand, string PotentialBand, int Count, decimal PercentOfAssessed);
public sealed record TalentMatrixDto(int? CycleId, string? CycleName, int TotalEligible, int Assessed, int PendingOrInsufficient, IReadOnlyList<TalentMatrixCellDto> Cells, decimal LowThreshold, decimal HighThreshold);

public sealed record TalentCalibrationAdjustmentDto(int AdjustmentId, int AssessmentId, string EmployeeName, string Dimension, int? CriterionId, string? SourceType, decimal OriginalValue,
    decimal ProposedValue, string Reason, string? EvidenceReference, string ApprovalStatus, int ProposedByIndividualId, DateTime ProposedAtUtc);
public sealed class ProposeCalibrationAdjustmentRequest
{
    public int AssessmentId { get; set; }
    public int? SessionId { get; set; }
    public string Dimension { get; set; } = "Performance";
    public int? CriterionId { get; set; }
    public string? SourceType { get; set; }
    public decimal ProposedValue { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? EvidenceReference { get; set; }
}
public sealed class DecideCalibrationAdjustmentRequest { public int AdjustmentId { get; set; } public bool Approve { get; set; } public string? Comment { get; set; } }

public sealed record TalentDevelopmentPlanDto(int PlanId, int IndividualId, string EmployeeName, int? AssessmentId, int? BoxNumber, string Status, DateTime StartDate, DateTime? TargetCompletionDate,
    DateTime? NextReviewDate, decimal ProgressPercent, string? CareerPathway, int? MentorIndividualId, int? SupervisorIndividualId, bool IsAiAssisted, IReadOnlyList<TalentDevelopmentObjectiveDto> Objectives);
public sealed record TalentDevelopmentObjectiveDto(int ObjectiveId, string Objective, string? RequiredCompetency, string? SuccessCriteria, decimal ProgressPercent, string Status, IReadOnlyList<TalentDevelopmentActionDto> Actions);
public sealed record TalentDevelopmentActionDto(int ActionId, string Action, string ActionType, DateTime? TargetDate, decimal ProgressPercent, string Status, string? CompletionEvidence);
public sealed class SaveDevelopmentPlanRequest
{
    public int? PlanId { get; set; }
    public int IndividualId { get; set; }
    public int? AssessmentId { get; set; }
    public int? MentorIndividualId { get; set; }
    public string? CareerPathway { get; set; }
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? TargetCompletionDate { get; set; }
    public DateTime? NextReviewDate { get; set; }
    public int ConcurrencyVersion { get; set; }
    public List<SaveDevelopmentObjective> Objectives { get; set; } = [];
}
public sealed class SaveDevelopmentObjective
{
    public string Objective { get; set; } = string.Empty;
    public string? RequiredCompetency { get; set; }
    public string? SuccessCriteria { get; set; }
    public List<SaveDevelopmentAction> Actions { get; set; } = [];
}
public sealed class SaveDevelopmentAction { public string Action { get; set; } = string.Empty; public string ActionType { get; set; } = "Training"; public DateTime? TargetDate { get; set; } }
public sealed class UpdateDevelopmentProgressRequest { public int PlanId { get; set; } public int? ActionId { get; set; } public decimal ProgressPercent { get; set; } public string? CompletionEvidence { get; set; } public string? Comments { get; set; } }

public sealed record TalentCriticalPositionDto(int CriticalPositionId, int PositionId, string PositionName, int? OrganisationStructureId, string RiskLevel, string? Rationale, int? CurrentHolderIndividualId, string? CurrentHolderName, IReadOnlyList<TalentSuccessionCandidateDto> Candidates);
public sealed record TalentSuccessionCandidateDto(int CandidateId, int IndividualId, string EmployeeName, string ReadinessStatus, decimal? PerformanceScore, decimal? PotentialScore, int? BoxNumber, decimal? CompetencyMatchPercent, decimal? QualificationMatchPercent, string? DevelopmentRequirements);
public sealed class SaveCriticalPositionRequest { public int PositionId { get; set; } public int? OrganisationStructureId { get; set; } public string RiskLevel { get; set; } = "Medium"; public string? Rationale { get; set; } public int? CurrentHolderIndividualId { get; set; } }
public sealed class SaveSuccessionCandidateRequest { public int CriticalPositionId { get; set; } public int IndividualId { get; set; } public string ReadinessStatus { get; set; } = "InsufficientEvidence"; public decimal? CompetencyMatchPercent { get; set; } public decimal? QualificationMatchPercent { get; set; } public string? DevelopmentRequirements { get; set; } public string? Rationale { get; set; } }

public sealed record TalentDashboardDto(int? CycleId, string? CycleName, int TotalEligible, int Evaluated, int Pending, decimal CompletionRatePercent, int TopTalent, int HighPerformers, int EmergingTalent, int SupportRequired,
    int ActiveDevelopmentPlans, decimal SuccessionCoveragePercent, IReadOnlyList<TalentDistributionPointDto> PerformanceDistribution, IReadOnlyList<TalentDistributionPointDto> PotentialDistribution,
    IReadOnlyList<TalentGroupComparisonDto> DepartmentComparison, IReadOnlyList<TalentTrendPointDto> Trend);
public sealed record TalentDistributionPointDto(string Label, int Count);
public sealed record TalentGroupComparisonDto(string Group, int Count, decimal AveragePerformance, decimal AveragePotential);
public sealed record TalentTrendPointDto(string CycleName, DateTime PeriodEnd, decimal AveragePerformance, decimal AveragePotential, int Assessed);

public sealed record TalentEmployeeProfileDto(int IndividualId, string EmployeeName, int? CurrentBoxNumber, string? CurrentBoxName, decimal? PerformanceScore, decimal? PotentialScore, int? PreviousBoxNumber,
    IReadOnlyList<TalentAssessmentListItemDto> History, IReadOnlyList<TalentTrendPointDto> PerformanceTrend, IReadOnlyList<TalentDevelopmentPlanDto> Plans, string? CareerAspiration, bool CanViewSuccession, string? SuccessionReadiness);

public sealed record TalentInsightDto(int AssessmentId, string Method, bool IsAiGenerated, string Disclaimer, IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Risks, IReadOnlyList<string> EvidenceGaps, IReadOnlyList<string> DevelopmentRecommendations, IReadOnlyList<string> SourceReferences, DateTime GeneratedAtUtc);

public sealed class TalentActionResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? Id { get; set; }
    public static TalentActionResult Ok(string message = "Saved.", int? id = null) => new() { Success = true, Message = message, Id = id };
    public static TalentActionResult Fail(string message) => new() { Success = false, Message = message };
}
