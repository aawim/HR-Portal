namespace HRM.WorkManagement.Contracts.Interfaces;

public interface IWorkManagementService
{
    // Organisation Settings, Operating Modes, Templates & Frameworks
    WorkOrganisationSettingsDto GetOrganisationSettings(long organisationId);
    WorkOrganisationSettingsDto SaveOrganisationSettings(long organisationId, WorkOrganisationSettingsDto settings);
    IReadOnlyList<WorkPlanTemplateDto> ListWorkPlanTemplates(long organisationId, string? industryCode = null);
    IReadOnlyList<EvaluationFrameworkDto> ListEvaluationFrameworks(long organisationId);
    EvaluationFrameworkDto UpdateFrameworkWeights(long organisationId, string frameworkCode, Dictionary<string, decimal> newWeights);
    IReadOnlyList<ExternalWorkAdapterDescriptor> ListExternalAdapters();

    // Individual Performance Work Plans
    IReadOnlyList<WorkPlanDto> ListWorkPlans(long organisationId, long? employeeId = null);
    WorkPlanDto CreateOrUpdateWorkPlan(long organisationId, WorkPlanDto plan);
    WorkPlanDto GenerateDraftWorkPlanFromTemplate(long organisationId, long employeeId, string employeeName, long departmentId, string departmentName, string templateCode, string evaluationPeriod);
    WorkPlanDto ApproveWorkPlan(long organisationId, long workPlanId, long approverUserId);

    // Unified Work Register (Planned, Unplanned, Shared, Evidence, Disputes, Reversals)
    IReadOnlyList<WorkItemDto> ListWorkItems(long organisationId, long? employeeId = null, long? callerDepartmentId = null, bool isOrgWide = true, PlanningClassification? planning = null, WorkItemStatus? status = null);
    WorkItemDto CreateWorkItem(long organisationId, WorkItemDto item);
    WorkItemDto RecordUnplannedWork(long organisationId, WorkItemDto item);
    WorkItemDto AddSharedContributors(long organisationId, long workItemId, IEnumerable<WorkContributorDto> contributors);
    WorkEvidenceDto AttachEvidence(long organisationId, long workItemId, WorkEvidenceDto evidence);
    WorkEvidenceDto GetEvidenceAuthorized(long organisationId, long workItemId, long evidenceId, long callerDepartmentId, bool isOrgWide);
    WorkItemDto DisputeWorkAttribution(long organisationId, long workItemId, long employeeId, string reason);
    WorkItemDto HandleSourceTransactionReversal(long organisationId, string sourceRecordId, string reversalReason);

    // Verification & Batch Approval (Anti-Self-Approval)
    WorkItemDto VerifyWorkItem(long organisationId, long workItemId, long approverUserId, bool approve, string? comment = null);
    IReadOnlyList<WorkItemDto> BatchApproveWorkItems(long organisationId, IEnumerable<long> workItemIds, long approverUserId);

    // Automatic Work Capture Engine (Self-Service Exclusion, Deduplication, Aggregation, Rule Simulator)
    IReadOnlyList<WorkCaptureRuleDto> ListCaptureRules(long organisationId);
    WorkCaptureRuleDto SaveCaptureRule(long organisationId, WorkCaptureRuleDto rule);
    WorkCaptureResultDto ProcessCaptureEvent(WorkCaptureEventDto captureEvent);
    CaptureRuleSimulationResultDto SimulateCaptureRule(long organisationId, WorkCaptureEventDto syntheticEvent);

    // Recurring Work
    RecurringWorkRuleDto SaveRecurringRule(long organisationId, RecurringWorkRuleDto rule);
    RecurringGenerationResultDto GenerateRecurringWorkOccurrence(long organisationId, long recurringRuleId, bool employeeOnApprovedLeave);

    // Immutable Evaluation Snapshots
    EvaluationSnapshotDto CloseEvaluationPeriod(long organisationId, long employeeId, string employeeName, string evaluationPeriod, string frameworkCode, long evaluatorUserId, decimal? finalScore = null);
    IReadOnlyList<EvaluationSnapshotDto> ListEvaluationSnapshots(long organisationId, long? employeeId = null);

    // Dashboards
    EmployeeWorkDashboardDto GetEmployeeDashboard(long organisationId, long employeeId);
    TeamWorkDashboardDto GetTeamDashboard(long organisationId);
}
