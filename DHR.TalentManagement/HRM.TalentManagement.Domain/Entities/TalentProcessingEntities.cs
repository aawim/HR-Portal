using HRM.TalentManagement.Domain.Constants;

namespace HRM.TalentManagement.Domain.Entities;

/// <summary>Physical table: TL_AssessmentCycles. Config is snapshotted (SnapshotJson) at publication.</summary>
public class TalentAssessmentCycle : TalentAuditableEntity
{
    public int AssessmentCycleId { get; set; }
    public int OrganisationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AssessmentType { get; set; } = TalentCycleTypes.Annual;
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public DateTime SubmissionDeadline { get; set; }
    public DateTime? CalibrationDeadline { get; set; }
    public DateTime? ApprovalDeadline { get; set; }
    public int? DefaultAssessmentFrameworkId { get; set; }
    public int? DefaultAssessmentFrameworkVersionId { get; set; }
    public int? MatrixConfigurationId { get; set; }
    public int? ApprovalWorkflowRequestId { get; set; }
    public string Status { get; set; } = TalentCycleStatuses.Draft;
    public string? EligibilityFilterJson { get; set; }
    public string? SnapshotJson { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime? FinalisedAtUtc { get; set; }
    public string? CancellationReason { get; set; }

    public ICollection<TalentAssessmentCycleEmployee> Employees { get; set; } = new List<TalentAssessmentCycleEmployee>();
}

/// <summary>Physical table: TL_AssessmentCycleEmployees</summary>
public class TalentAssessmentCycleEmployee : TalentAuditableEntity
{
    public int CycleEmployeeId { get; set; }
    public int AssessmentCycleId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public int? OrganisationStructureId { get; set; }
    public int AssessmentFrameworkVersionId { get; set; }
    public bool IsEligible { get; set; } = true;
    public string? IneligibleReason { get; set; }

    public TalentAssessmentCycle? Cycle { get; set; }
}

/// <summary>Physical table: TL_Assessments. Unique (AssessmentCycleId, IndividualId, JobId) where IsValid.</summary>
public class TalentAssessment : TalentAuditableEntity
{
    public int AssessmentId { get; set; }
    public int AssessmentCycleId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public int? OrganisationStructureId { get; set; }
    public int AssessmentFrameworkVersionId { get; set; }
    public string Status { get; set; } = TalentAssessmentStatuses.PendingAssessment;
    public decimal? PerformanceScorePercent { get; set; }
    public decimal? PotentialScorePercent { get; set; }
    public string? PerformanceBand { get; set; }
    public string? PotentialBand { get; set; }
    public decimal CompletenessPercent { get; set; }
    public decimal EvidenceCoveragePercent { get; set; }
    public int? RecommendedBoxNumber { get; set; }
    public string? CareerAspiration { get; set; }
    public string? CareerPathway { get; set; }
    public string? EmployeeAcknowledgementComment { get; set; }
    public DateTime? AcknowledgedAtUtc { get; set; }
    public DateTime? FinalisedAtUtc { get; set; }
    public int? FinalisedByUserId { get; set; }
    public int? WorkflowRequestId { get; set; }

    public ICollection<TalentAssessmentEvaluator> Evaluators { get; set; } = new List<TalentAssessmentEvaluator>();
    public ICollection<TalentAssessmentRating> Ratings { get; set; } = new List<TalentAssessmentRating>();
    public ICollection<TalentAssessmentEvidence> Evidence { get; set; } = new List<TalentAssessmentEvidence>();
}

/// <summary>Physical table: TL_AssessmentEvaluators</summary>
public class TalentAssessmentEvaluator : TalentAuditableEntity
{
    public int AssessmentEvaluatorId { get; set; }
    public int AssessmentId { get; set; }
    public int OrganisationId { get; set; }
    public int EvaluatorIndividualId { get; set; }
    public string SourceType { get; set; } = TalentEvaluatorSources.DirectSupervisor;
    public bool CompletesPerformance { get; set; } = true;
    public bool CompletesPotential { get; set; } = true;
    public string Status { get; set; } = "Assigned"; // Assigned, Draft, Submitted, Declined
    public bool IsAnonymous { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public string? OverallComment { get; set; }

    public TalentAssessment? Assessment { get; set; }
}

/// <summary>Physical table: TL_AssessmentRatings. One row per evaluator, criterion. Never overwritten by calibration.</summary>
public class TalentAssessmentRating : TalentAuditableEntity
{
    public long AssessmentRatingId { get; set; }
    public int AssessmentId { get; set; }
    public int AssessmentEvaluatorId { get; set; }
    public int AssessmentCriterionId { get; set; }
    public string SourceType { get; set; } = TalentEvaluatorSources.DirectSupervisor;
    public string RatingState { get; set; } = TalentRatingStates.Rated;
    public decimal? RatingValue { get; set; }
    public string? Comment { get; set; }
    public string? EvidenceReference { get; set; }

    public TalentAssessment? Assessment { get; set; }
}

/// <summary>Physical table: TL_AssessmentEvidence. Retains original source reference; de-duplicated by (SourceModule, SourceReference).</summary>
public class TalentAssessmentEvidence : TalentAuditableEntity
{
    public long AssessmentEvidenceId { get; set; }
    public int AssessmentId { get; set; }
    public int OrganisationId { get; set; }
    public int? AssessmentCriterionId { get; set; }
    public string SourceModule { get; set; } = string.Empty; // Evaluation, Project, Task, Competency, Training, Attendance, JobHistory, Manual
    public string SourceReference { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public decimal? SuggestedRatingValue { get; set; }
    public bool IsSystemGenerated { get; set; }
    public bool IsContextAdjusted { get; set; }
    public string? ContextNote { get; set; }
    public DateTime CollectedAtUtc { get; set; } = DateTime.UtcNow;

    public TalentAssessment? Assessment { get; set; }
}

/// <summary>Physical table: TL_AssessmentScoreSnapshots. Immutable calculation record.</summary>
public class TalentAssessmentScoreSnapshot
{
    public long ScoreSnapshotId { get; set; }
    public int AssessmentId { get; set; }
    public int OrganisationId { get; set; }
    public int AssessmentFrameworkVersionId { get; set; }
    public bool IsCalibrated { get; set; }
    public decimal PerformanceScorePercent { get; set; }
    public decimal PotentialScorePercent { get; set; }
    public string PerformanceBand { get; set; } = string.Empty;
    public string PotentialBand { get; set; } = string.Empty;
    public int? BoxNumber { get; set; }
    public decimal CompletenessPercent { get; set; }
    public decimal EvidenceCoveragePercent { get; set; }
    public string ConfigurationJson { get; set; } = "{}";
    public string CriterionBreakdownJson { get; set; } = "[]";
    public string? MissingItemsJson { get; set; }
    public DateTime CalculatedAtUtc { get; set; } = DateTime.UtcNow;
    public int? CalculatedByUserId { get; set; }
}

/// <summary>Physical table: TL_MatrixPlacements. Unique active placement per (cycle, individual, job).</summary>
public class TalentMatrixPlacement : TalentAuditableEntity
{
    public int MatrixPlacementId { get; set; }
    public int AssessmentCycleId { get; set; }
    public int AssessmentId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public int? OrganisationStructureId { get; set; }
    public int BoxNumber { get; set; }
    public string PerformanceBand { get; set; } = string.Empty;
    public string PotentialBand { get; set; } = string.Empty;
    public decimal PerformanceScorePercent { get; set; }
    public decimal PotentialScorePercent { get; set; }
    public bool IsCalibrated { get; set; }
    public bool IsApproved { get; set; }
    public bool IsFinal { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime PlacedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Physical table: TL_CalibrationSessions</summary>
public class TalentCalibrationSession : TalentAuditableEntity
{
    public int CalibrationSessionId { get; set; }
    public int AssessmentCycleId { get; set; }
    public int OrganisationId { get; set; }
    public int? OrganisationStructureId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Open"; // Open, PendingApproval, Closed
    public DateTime? ScheduledAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public ICollection<TalentCalibrationParticipant> Participants { get; set; } = new List<TalentCalibrationParticipant>();
    public ICollection<TalentCalibrationAdjustment> Adjustments { get; set; } = new List<TalentCalibrationAdjustment>();
}

/// <summary>Physical table: TL_CalibrationParticipants</summary>
public class TalentCalibrationParticipant : TalentAuditableEntity
{
    public int CalibrationParticipantId { get; set; }
    public int CalibrationSessionId { get; set; }
    public int ParticipantIndividualId { get; set; }
    public string Role { get; set; } = "Reviewer"; // Facilitator, Reviewer, Observer
    public TalentCalibrationSession? Session { get; set; }
}

/// <summary>Physical table: TL_CalibrationAdjustments. Original and proposed values are stored separately.</summary>
public class TalentCalibrationAdjustment : TalentAuditableEntity
{
    public int CalibrationAdjustmentId { get; set; }
    public int CalibrationSessionId { get; set; }
    public int AssessmentId { get; set; }
    public int OrganisationId { get; set; }
    public int? AssessmentCriterionId { get; set; }
    public string? SourceType { get; set; }
    public string Dimension { get; set; } = TalentDimensions.Performance;
    public decimal OriginalValue { get; set; }
    public decimal ProposedValue { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? EvidenceReference { get; set; }
    public int ProposedByIndividualId { get; set; }
    public DateTime ProposedAtUtc { get; set; } = DateTime.UtcNow;
    public string ApprovalStatus { get; set; } = "Pending"; // Pending, Approved, Rejected
    public TalentCalibrationSession? Session { get; set; }
}

/// <summary>Physical table: TL_CalibrationApprovals</summary>
public class TalentCalibrationApproval
{
    public int CalibrationApprovalId { get; set; }
    public int CalibrationAdjustmentId { get; set; }
    public int ApproverIndividualId { get; set; }
    public string Decision { get; set; } = "Approved";
    public string? Comment { get; set; }
    public DateTime DecidedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Physical table: TL_DevelopmentPlans (header). Objectives/actions/reviews in child tables.</summary>
public class TalentDevelopmentPlan : TalentAuditableEntity
{
    public int DevelopmentPlanId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int? JobId { get; set; }
    public int? AssessmentId { get; set; }
    public int? BoxNumber { get; set; }
    public int? ResponsibleSupervisorIndividualId { get; set; }
    public int? MentorIndividualId { get; set; }
    public string? CareerPathway { get; set; }
    public string Status { get; set; } = "Suggested"; // Suggested, Approved, Active, Completed, Cancelled
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? TargetCompletionDate { get; set; }
    public DateTime? NextReviewDate { get; set; }
    public decimal ProgressPercent { get; set; }
    public bool IsAiAssisted { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public ICollection<TalentDevelopmentObjective> Objectives { get; set; } = new List<TalentDevelopmentObjective>();
    public ICollection<TalentDevelopmentReview> Reviews { get; set; } = new List<TalentDevelopmentReview>();
}

/// <summary>Physical table: TL_DevelopmentObjectives</summary>
public class TalentDevelopmentObjective : TalentAuditableEntity
{
    public int DevelopmentObjectiveId { get; set; }
    public int DevelopmentPlanId { get; set; }
    public string Objective { get; set; } = string.Empty;
    public string? RequiredCompetency { get; set; }
    public string? SuccessCriteria { get; set; }
    public decimal ProgressPercent { get; set; }
    public string Status { get; set; } = "NotStarted";
    public TalentDevelopmentPlan? Plan { get; set; }
    public ICollection<TalentDevelopmentAction> Actions { get; set; } = new List<TalentDevelopmentAction>();
}

/// <summary>Physical table: TL_DevelopmentActions</summary>
public class TalentDevelopmentAction : TalentAuditableEntity
{
    public int DevelopmentActionId { get; set; }
    public int DevelopmentObjectiveId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string ActionType { get; set; } = "Training"; // Training, Mentoring, StretchAssignment, Project, Coaching, SelfStudy
    public int? LinkedProjectId { get; set; }
    public int? LinkedTaskId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? TargetDate { get; set; }
    public decimal ProgressPercent { get; set; }
    public string? CompletionEvidence { get; set; }
    public string Status { get; set; } = "NotStarted";
    public TalentDevelopmentObjective? Objective { get; set; }
}

/// <summary>Physical table: TL_DevelopmentReviews</summary>
public class TalentDevelopmentReview : TalentAuditableEntity
{
    public int DevelopmentReviewId { get; set; }
    public int DevelopmentPlanId { get; set; }
    public int ReviewerIndividualId { get; set; }
    public DateTime ReviewDate { get; set; } = DateTime.UtcNow.Date;
    public decimal ProgressPercent { get; set; }
    public string? Comments { get; set; }
    public TalentDevelopmentPlan? Plan { get; set; }
}

/// <summary>Physical table: TL_CriticalPositions</summary>
public class TalentCriticalPosition : TalentAuditableEntity
{
    public int CriticalPositionId { get; set; }
    public int OrganisationId { get; set; }
    public int PositionId { get; set; }
    public int? OrganisationStructureId { get; set; }
    public string RiskLevel { get; set; } = "Medium";
    public string? Rationale { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<TalentSuccessionPlan> Plans { get; set; } = new List<TalentSuccessionPlan>();
}

/// <summary>Physical table: TL_SuccessionPlans</summary>
public class TalentSuccessionPlan : TalentAuditableEntity
{
    public int SuccessionPlanId { get; set; }
    public int CriticalPositionId { get; set; }
    public int OrganisationId { get; set; }
    public int? CurrentHolderIndividualId { get; set; }
    public string Status { get; set; } = "Active";
    public string? Notes { get; set; }
    public TalentCriticalPosition? CriticalPosition { get; set; }
    public ICollection<TalentSuccessionCandidate> Candidates { get; set; } = new List<TalentSuccessionCandidate>();
}

/// <summary>Physical table: TL_SuccessionCandidates. A matrix placement never automatically qualifies a candidate for appointment.</summary>
public class TalentSuccessionCandidate : TalentAuditableEntity
{
    public int SuccessionCandidateId { get; set; }
    public int SuccessionPlanId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public string ReadinessStatus { get; set; } = TalentReadinessStatuses.InsufficientEvidence;
    public decimal? CompetencyMatchPercent { get; set; }
    public decimal? QualificationMatchPercent { get; set; }
    public string? DevelopmentRequirements { get; set; }
    public TalentSuccessionPlan? Plan { get; set; }
}

/// <summary>Physical table: TL_SuccessionReadinessAssessments</summary>
public class TalentSuccessionReadinessAssessment
{
    public int ReadinessAssessmentId { get; set; }
    public int SuccessionCandidateId { get; set; }
    public int OrganisationId { get; set; }
    public string ReadinessStatus { get; set; } = TalentReadinessStatuses.InsufficientEvidence;
    public int? AssessmentId { get; set; }
    public string? Rationale { get; set; }
    public int AssessedByIndividualId { get; set; }
    public DateTime AssessedAtUtc { get; set; } = DateTime.UtcNow;
}
