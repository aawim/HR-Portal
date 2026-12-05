namespace HRM.WorkManagement.Contracts;

public sealed class WorkOrganisationSettingsDto
{
    public long OrganisationId { get; set; }
    public WorkOperatingMode OperatingMode { get; set; } = WorkOperatingMode.Professional;
    public bool EnableStrategicCascading { get; set; } = true;
    public bool EnableAutomaticCapture { get; set; } = true;
    public bool AllowEssentialWithoutWorkPlan { get; set; } = true;
    public bool ReverseSourceInvalidatesCredit { get; set; } = false;
    public string DefaultFrameworkCode { get; set; } = "GENERAL_COMMERCIAL";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WorkObjectiveDto
{
    public long ObjectiveId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string MeasurementMethod { get; set; } = "Percentage";
    public decimal TargetValue { get; set; } = 100m;
    public decimal AchievedValue { get; set; }
    public string Unit { get; set; } = "%";
    public decimal WeightPercent { get; set; } = 25m;
    public bool LowerIsBetter { get; set; }
}

public sealed class WorkPlanDto
{
    public long WorkPlanId { get; set; }
    public long OrganisationId { get; set; }
    public long EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public long DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public long? SupervisorUserId { get; set; }
    public string EvaluationPeriod { get; set; } = "2026-Annual";
    public string PlanningApproach { get; set; } = "Mixed";
    public int VersionNumber { get; set; } = 1;
    public WorkPlanStatus Status { get; set; } = WorkPlanStatus.Draft;
    public List<WorkObjectiveDto> Objectives { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WorkPlanTemplateDto
{
    public long TemplateId { get; set; }
    public long? OrganisationId { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string IndustryCode { get; set; } = "GENERAL";
    public string RoleFamily { get; set; } = string.Empty;
    public int VersionNumber { get; set; } = 1;
    public List<string> StarterObjectives { get; set; } = [];
    public bool IsActive { get; set; } = true;
}

public sealed class WorkContributorDto
{
    public long EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string Role { get; set; } = "Contributor"; // Primary | Contributor | Reviewer | Coordinator | Specialist
    public string ContributionDescription { get; set; } = string.Empty;
    public decimal? ContributionWeightPercent { get; set; }
    public bool IsApproved { get; set; }
}

public sealed class WorkEvidenceDto
{
    public long EvidenceId { get; set; }
    public long WorkItemId { get; set; }
    public string EvidenceType { get; set; } = "Reference"; // Reference | Document | Observation | CustomerFeedback | KpiMeasurement
    public string Summary { get; set; } = string.Empty;
    public string? SourceReferenceId { get; set; }
    public ConfidentialityLevel Confidentiality { get; set; } = ConfidentialityLevel.Standard;
    public DateTime AttachedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WorkItemDto
{
    public long WorkItemId { get; set; }
    public long OrganisationId { get; set; }
    public long EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public long HistoricalDepartmentId { get; set; }
    public string HistoricalDepartmentName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public PlanningClassification PlanningClassification { get; set; } = PlanningClassification.Planned;
    public WorkNature WorkNature { get; set; } = WorkNature.Operational;
    public WorkSourceType SourceType { get; set; } = WorkSourceType.EmployeeCreated;
    public ExecutionPattern ExecutionPattern { get; set; } = ExecutionPattern.OneTime;
    public long? WorkPlanId { get; set; }
    public long? ObjectiveId { get; set; }
    public long? ProjectId { get; set; }
    public long? ProjectTaskId { get; set; }
    public string Priority { get; set; } = "Medium";
    public string Complexity { get; set; } = "Standard";
    public decimal Quantity { get; set; } = 1m;
    public string Unit { get; set; } = "Deliverable";
    public WorkItemStatus Status { get; set; } = WorkItemStatus.InProgress;
    public bool IsEvaluationEligible { get; set; }
    public bool FlaggedForObjectiveMapping { get; set; }
    public bool SourceFactsReadOnly { get; set; }
    public ConfidentialityLevel Confidentiality { get; set; } = ConfidentialityLevel.Standard;
    public List<string> SourceEventKeys { get; set; } = [];
    public List<WorkContributorDto> Contributors { get; set; } = [];
    public List<WorkEvidenceDto> Evidence { get; set; } = [];
    public string? DisputeReason { get; set; }
    public string? ReversalNote { get; set; }
    public long? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime WorkDateUtc { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WorkCaptureRuleDto
{
    public long RuleId { get; set; }
    public long OrganisationId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public string SourceModule { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public WorkNature WorkNature { get; set; } = WorkNature.Operational;
    public CaptureGranularity Granularity { get; set; } = CaptureGranularity.IndividualTransaction;
    public WorkApprovalMethod ApprovalMethod { get; set; } = WorkApprovalMethod.BatchApproval;
    public ConfidentialityLevel Confidentiality { get; set; } = ConfidentialityLevel.Standard;
    public string TitleTemplate { get; set; } = "{EventType}: {Summary}";
    public bool ExcludeSelfService { get; set; } = true;
    public bool IsEnabled { get; set; } = true;
}

public sealed class WorkCaptureEventDto
{
    public string EventId { get; set; } = Guid.NewGuid().ToString("N");
    public long OrganisationId { get; set; }
    public string SourceModule { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string SourceRecordId { get; set; } = string.Empty;
    public long ActorEmployeeId { get; set; }
    public string ActorEmployeeName { get; set; } = string.Empty;
    public long ActorDepartmentId { get; set; }
    public string ActorDepartmentName { get; set; } = string.Empty;
    public long? SubjectEmployeeId { get; set; }
    public bool IsSystemAutomated { get; set; }
    public bool IsSelfServiceAction { get; set; }
    public bool ContainsClinicalOrPatientData { get; set; }
    public bool IsConfidentialSource { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? RawSensitivePayload { get; set; }
    public long? ProjectId { get; set; }
    public long? ProjectTaskId { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed record WorkCaptureResultDto(
    bool Captured,
    bool WasDeduplicated,
    bool WasAggregated,
    long? WorkItemId,
    string Reason);

public sealed record CaptureRuleSimulationResultDto(
    bool Matched,
    string? MatchedRuleName,
    string Explanation,
    string? ProposedTitle,
    CaptureGranularity? Granularity,
    WorkApprovalMethod? ApprovalMethod);

public sealed class RecurringWorkRuleDto
{
    public long RecurringRuleId { get; set; }
    public long OrganisationId { get; set; }
    public long EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public long DepartmentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public WorkNature WorkNature { get; set; } = WorkNature.Operational;
    public RecurrenceFrequency Frequency { get; set; } = RecurrenceFrequency.Weekly;
    public bool SkipOrReassignOnApprovedLeave { get; set; } = true;
    public long? CoverageEmployeeId { get; set; }
    public string? CoverageEmployeeName { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record RecurringGenerationResultDto(
    bool Generated,
    long? WorkItemId,
    long? AssignedEmployeeId,
    string StatusNote);

public sealed class EvaluationCriterionDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal WeightPercent { get; set; }
}

public sealed class EvaluationFrameworkDto
{
    public long FrameworkId { get; set; }
    public long? OrganisationId { get; set; }
    public string FrameworkCode { get; set; } = string.Empty;
    public string FrameworkName { get; set; } = string.Empty;
    public string IndustryCode { get; set; } = "GENERAL";
    public int VersionNumber { get; set; } = 1;
    public bool RequiresRegulatoryValidation { get; set; }
    public List<EvaluationCriterionDto> Criteria { get; set; } = [];
}

public sealed class EvaluationSnapshotItemDto
{
    public long WorkItemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public WorkNature WorkNature { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public long HistoricalDepartmentId { get; set; }
}

public sealed class EvaluationSnapshotDto
{
    public long SnapshotId { get; set; }
    public long OrganisationId { get; set; }
    public long EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EvaluationPeriod { get; set; } = string.Empty;
    public string FrameworkCode { get; set; } = string.Empty;
    public int FrameworkVersion { get; set; }
    public Dictionary<string, decimal> FrozenCriteriaWeights { get; set; } = new();
    public List<EvaluationSnapshotItemDto> FrozenContributions { get; set; } = [];
    public decimal? FinalScore { get; set; }
    public long EvaluatedByUserId { get; set; }
    public bool IsClosedImmutable { get; set; } = true;
    public DateTime ClosedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed record EmployeeWorkDashboardDto(
    long EmployeeId,
    int ActiveObjectives,
    int PlannedCount,
    int UnplannedCount,
    int AutoCapturedCount,
    int PendingVerificationCount,
    int ApprovedEligibleCount,
    int DisputedCount);

public sealed record TeamWorkDashboardDto(
    long OrganisationId,
    int TotalWorkItems,
    int PendingApprovalCount,
    int PlannedCount,
    int UnplannedCount,
    int AutoCapturedCount,
    int DisputedCount);

public sealed record ExternalWorkAdapterDescriptor(
    string AdapterCode,
    string DisplayName,
    string Category,
    string Status,
    string Description);
