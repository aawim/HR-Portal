using System.Collections.Concurrent;
using HRM.WorkManagement.Contracts;
using HRM.WorkManagement.Contracts.Interfaces;
using HRM.WorkManagement.Domain;

namespace HRM.WorkManagement.Application;

public sealed class WorkManagementService : IWorkManagementService
{
    private readonly ConcurrentDictionary<long, WorkOrganisationSettingsDto> _orgSettings = new();
    private readonly ConcurrentDictionary<long, WorkPlanDto> _workPlans = new();
    private readonly ConcurrentDictionary<long, WorkItemDto> _workItems = new();
    private readonly ConcurrentDictionary<long, WorkCaptureRuleDto> _captureRules = new();
    private readonly ConcurrentDictionary<long, RecurringWorkRuleDto> _recurringRules = new();
    private readonly ConcurrentDictionary<string, EvaluationFrameworkDto> _frameworks = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<long, EvaluationSnapshotDto> _snapshots = new();
    private readonly ConcurrentDictionary<string, long> _processedEventKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _captureLock = new();

    private long _nextPlanId = 1000;
    private long _nextObjectiveId = 10000;
    private long _nextItemId = 5000;
    private long _nextEvidenceId = 20000;
    private long _nextRuleId = 100;
    private long _nextRecurringId = 100;
    private long _nextSnapshotId = 1000;

    private static readonly IReadOnlyList<WorkPlanTemplateDto> StarterTemplates = BuildStarterTemplates();
    private static readonly IReadOnlyList<ExternalWorkAdapterDescriptor> ExternalAdapters =
    [
        new("SAP_ERP", "SAP S/4HANA & ECC", "ERP", "Supported via Integration Hub", "Links SAP work orders, payroll runs, and cost-centre deliverables."),
        new("JIRA", "Atlassian Jira", "Engineering", "Adapter Contract Ready", "Ingests verified issue resolutions via webhook/API with verified identity mapping."),
        new("GITHUB", "GitHub / GitLab", "Engineering", "Adapter Contract Ready", "Ingests merged PRs and milestone deliveries (requires org credentials)."),
        new("AZURE_DEVOPS", "Azure DevOps", "Engineering", "Adapter Contract Ready", "Ingests completed work items and sprint deliverables."),
        new("HELPDESK_EXT", "External Service Desk / PMS / HIS", "Operations", "Adapter Contract Ready", "Supports redacted, data-minimised ticket/service completion webhooks.")
    ];

    public WorkManagementService()
    {
        foreach (var fw in BuildStarterFrameworks())
            _frameworks[$"GLOBAL:{fw.FrameworkCode}"] = fw;

        SeedDefaultCaptureRules(1);
    }

    // -------------------------------------------------------------------------
    // Settings, Templates & Evaluation Frameworks
    // -------------------------------------------------------------------------
    public WorkOrganisationSettingsDto GetOrganisationSettings(long organisationId) =>
        _orgSettings.GetOrAdd(organisationId, id => new WorkOrganisationSettingsDto { OrganisationId = id });

    public WorkOrganisationSettingsDto SaveOrganisationSettings(long organisationId, WorkOrganisationSettingsDto settings)
    {
        settings.OrganisationId = organisationId;
        settings.UpdatedAtUtc = DateTime.UtcNow;
        _orgSettings[organisationId] = settings;
        return settings;
    }

    public IReadOnlyList<WorkPlanTemplateDto> ListWorkPlanTemplates(long organisationId, string? industryCode = null)
    {
        var query = StarterTemplates.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(industryCode))
            query = query.Where(t => t.IndustryCode.Equals(industryCode, StringComparison.OrdinalIgnoreCase) || t.IndustryCode == "GENERAL");
        return query.OrderBy(t => t.IndustryCode).ThenBy(t => t.TemplateName).ToList();
    }

    public IReadOnlyList<EvaluationFrameworkDto> ListEvaluationFrameworks(long organisationId)
    {
        var list = new List<EvaluationFrameworkDto>();
        foreach (var kv in _frameworks)
        {
            if (kv.Key.StartsWith("GLOBAL:", StringComparison.Ordinal) || kv.Key.StartsWith($"ORG:{organisationId}:", StringComparison.Ordinal))
                list.Add(kv.Value);
        }
        return list.GroupBy(f => f.FrameworkCode, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(x => x.OrganisationId.HasValue).ThenByDescending(x => x.VersionNumber).First())
            .OrderBy(f => f.FrameworkName)
            .ToList();
    }

    public EvaluationFrameworkDto UpdateFrameworkWeights(long organisationId, string frameworkCode, Dictionary<string, decimal> newWeights)
    {
        var current = ListEvaluationFrameworks(organisationId)
            .FirstOrDefault(f => f.FrameworkCode.Equals(frameworkCode, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"Evaluation framework '{frameworkCode}' not found.");

        var updated = new EvaluationFrameworkDto
        {
            FrameworkId = current.FrameworkId,
            OrganisationId = organisationId,
            FrameworkCode = current.FrameworkCode,
            FrameworkName = current.FrameworkName,
            IndustryCode = current.IndustryCode,
            VersionNumber = current.VersionNumber + 1,
            RequiresRegulatoryValidation = current.RequiresRegulatoryValidation,
            Criteria = current.Criteria.Select(c => new EvaluationCriterionDto
            {
                Code = c.Code,
                Name = c.Name,
                WeightPercent = newWeights.TryGetValue(c.Code, out var w) ? w : c.WeightPercent
            }).ToList()
        };

        _frameworks[$"ORG:{organisationId}:{frameworkCode}"] = updated;
        return updated;
    }

    public IReadOnlyList<ExternalWorkAdapterDescriptor> ListExternalAdapters() => ExternalAdapters;

    // -------------------------------------------------------------------------
    // Individual Performance Work Plans
    // -------------------------------------------------------------------------
    public IReadOnlyList<WorkPlanDto> ListWorkPlans(long organisationId, long? employeeId = null) =>
        _workPlans.Values
            .Where(p => p.OrganisationId == organisationId && (!employeeId.HasValue || p.EmployeeId == employeeId.Value))
            .OrderByDescending(p => p.UpdatedAtUtc)
            .ToList();

    public WorkPlanDto CreateOrUpdateWorkPlan(long organisationId, WorkPlanDto plan)
    {
        plan.OrganisationId = organisationId;
        if (plan.WorkPlanId <= 0)
        {
            plan.WorkPlanId = Interlocked.Increment(ref _nextPlanId);
            plan.CreatedAtUtc = DateTime.UtcNow;
        }
        foreach (var obj in plan.Objectives.Where(o => o.ObjectiveId <= 0))
            obj.ObjectiveId = Interlocked.Increment(ref _nextObjectiveId);

        plan.UpdatedAtUtc = DateTime.UtcNow;
        _workPlans[plan.WorkPlanId] = plan;
        return plan;
    }

    public WorkPlanDto GenerateDraftWorkPlanFromTemplate(
        long organisationId,
        long employeeId,
        string employeeName,
        long departmentId,
        string departmentName,
        string templateCode,
        string evaluationPeriod)
    {
        var tpl = StarterTemplates.FirstOrDefault(t => t.TemplateCode.Equals(templateCode, StringComparison.OrdinalIgnoreCase))
                  ?? StarterTemplates[0];

        var weight = tpl.StarterObjectives.Count > 0 ? Math.Round(100m / tpl.StarterObjectives.Count, 2) : 100m;
        return CreateOrUpdateWorkPlan(organisationId, new WorkPlanDto
        {
            OrganisationId = organisationId,
            EmployeeId = employeeId,
            EmployeeName = employeeName,
            DepartmentId = departmentId,
            DepartmentName = departmentName,
            EvaluationPeriod = evaluationPeriod,
            PlanningApproach = "ResponsibilityAndKPI",
            Status = WorkPlanStatus.Draft,
            Objectives = tpl.StarterObjectives.Select(title => new WorkObjectiveDto
            {
                ObjectiveId = Interlocked.Increment(ref _nextObjectiveId),
                Title = title,
                WeightPercent = weight,
                TargetValue = 100m,
                Unit = "%"
            }).ToList()
        });
    }

    public WorkPlanDto ApproveWorkPlan(long organisationId, long workPlanId, long approverUserId)
    {
        if (!_workPlans.TryGetValue(workPlanId, out var plan) || plan.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Work plan does not belong to this organisation.");

        WorkCaptureEligibilityDomain.EnsureNotSelfApproval(plan.EmployeeId, approverUserId, "work plan approval");
        plan.Status = WorkPlanStatus.Active;
        plan.UpdatedAtUtc = DateTime.UtcNow;
        return plan;
    }

    // -------------------------------------------------------------------------
    // Unified Work Register (Planned, Unplanned, Shared, Evidence, Disputes)
    // -------------------------------------------------------------------------
    public IReadOnlyList<WorkItemDto> ListWorkItems(
        long organisationId,
        long? employeeId = null,
        long? callerDepartmentId = null,
        bool isOrgWide = true,
        PlanningClassification? planning = null,
        WorkItemStatus? status = null)
    {
        var query = _workItems.Values.Where(i => i.OrganisationId == organisationId);
        if (employeeId.HasValue)
            query = query.Where(i => i.EmployeeId == employeeId.Value || i.Contributors.Any(c => c.EmployeeId == employeeId.Value));
        if (!isOrgWide && callerDepartmentId.HasValue)
            query = query.Where(i => i.HistoricalDepartmentId == callerDepartmentId.Value);
        if (planning.HasValue)
            query = query.Where(i => i.PlanningClassification == planning.Value);
        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        return query.OrderByDescending(i => i.WorkDateUtc).ThenByDescending(i => i.WorkItemId).ToList();
    }

    public WorkItemDto CreateWorkItem(long organisationId, WorkItemDto item)
    {
        item.OrganisationId = organisationId;
        item.WorkItemId = Interlocked.Increment(ref _nextItemId);
        item.CreatedAtUtc = DateTime.UtcNow;

        // Auto-link active work plan if available; otherwise flag for mapping without blocking work capture
        if (!item.WorkPlanId.HasValue)
        {
            var activePlan = _workPlans.Values.FirstOrDefault(p => p.OrganisationId == organisationId && p.EmployeeId == item.EmployeeId && p.Status == WorkPlanStatus.Active);
            if (activePlan is not null)
                item.WorkPlanId = activePlan.WorkPlanId;
            else
                item.FlaggedForObjectiveMapping = true;
        }

        _workItems[item.WorkItemId] = item;
        return item;
    }

    public WorkItemDto RecordUnplannedWork(long organisationId, WorkItemDto item)
    {
        item.PlanningClassification = PlanningClassification.Unplanned;
        item.SourceType = WorkSourceType.EmployeeCreated;
        item.Status = WorkItemStatus.SubmittedForVerification;
        return CreateWorkItem(organisationId, item);
    }

    public WorkItemDto AddSharedContributors(long organisationId, long workItemId, IEnumerable<WorkContributorDto> contributors)
    {
        if (!_workItems.TryGetValue(workItemId, out var item) || item.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Work item does not belong to this organisation.");

        foreach (var c in contributors)
        {
            item.Contributors.RemoveAll(x => x.EmployeeId == c.EmployeeId);
            item.Contributors.Add(c);
        }
        return item;
    }

    public WorkEvidenceDto AttachEvidence(long organisationId, long workItemId, WorkEvidenceDto evidence)
    {
        if (!_workItems.TryGetValue(workItemId, out var item) || item.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Work item does not belong to this organisation.");

        evidence.EvidenceId = Interlocked.Increment(ref _nextEvidenceId);
        evidence.WorkItemId = workItemId;
        evidence.AttachedAtUtc = DateTime.UtcNow;
        item.Evidence.Add(evidence);
        return evidence;
    }

    public WorkEvidenceDto GetEvidenceAuthorized(long organisationId, long workItemId, long evidenceId, long callerDepartmentId, bool isOrgWide)
    {
        if (!_workItems.TryGetValue(workItemId, out var item) || item.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Work item not found in organisation.");

        if (!isOrgWide && item.HistoricalDepartmentId != callerDepartmentId)
            throw new UnauthorizedAccessException("Access denied: caller's department is not authorised to view evidence belonging to another department.");

        return item.Evidence.FirstOrDefault(e => e.EvidenceId == evidenceId)
               ?? throw new KeyNotFoundException("Evidence record not found.");
    }

    public WorkItemDto DisputeWorkAttribution(long organisationId, long workItemId, long employeeId, string reason)
    {
        if (!_workItems.TryGetValue(workItemId, out var item) || item.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Work item does not belong to this organisation.");
        if (item.EmployeeId != employeeId)
            throw new UnauthorizedAccessException("Only the attributed employee may dispute this work item.");

        item.Status = WorkItemStatus.Disputed;
        item.DisputeReason = reason;
        return item;
    }

    public WorkItemDto HandleSourceTransactionReversal(long organisationId, string sourceRecordId, string reversalReason)
    {
        var item = _workItems.Values.FirstOrDefault(i =>
            i.OrganisationId == organisationId &&
            i.SourceEventKeys.Any(k => k.EndsWith($":{sourceRecordId}", StringComparison.OrdinalIgnoreCase)))
            ?? throw new KeyNotFoundException($"No work item found for source reference '{sourceRecordId}'.");

        var settings = GetOrganisationSettings(organisationId);
        item.ReversalNote = reversalReason;
        if (settings.ReverseSourceInvalidatesCredit)
        {
            item.Status = WorkItemStatus.ReturnedForCorrection;
            item.IsEvaluationEligible = false;
        }
        else
        {
            // Never silently delete legitimate supervisory work; flag for policy review
            item.ReversalNote = $"Source reversed ({reversalReason}); supervisory contribution retained pending review.";
        }
        return item;
    }

    // -------------------------------------------------------------------------
    // Verification & Batch Approval
    // -------------------------------------------------------------------------
    public WorkItemDto VerifyWorkItem(long organisationId, long workItemId, long approverUserId, bool approve, string? comment = null)
    {
        if (!_workItems.TryGetValue(workItemId, out var item) || item.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Work item does not belong to this organisation.");

        WorkCaptureEligibilityDomain.EnsureNotSelfApproval(item.EmployeeId, approverUserId, "work verification");

        item.ApprovedByUserId = approverUserId;
        item.ApprovedAtUtc = DateTime.UtcNow;
        if (approve)
        {
            item.Status = WorkItemStatus.EvaluationEligible;
            item.IsEvaluationEligible = true;
        }
        else
        {
            item.Status = WorkItemStatus.ReturnedForCorrection;
            item.IsEvaluationEligible = false;
        }
        if (!string.IsNullOrWhiteSpace(comment))
            item.Description = string.IsNullOrWhiteSpace(item.Description) ? comment : $"{item.Description} | Review: {comment}";
        return item;
    }

    public IReadOnlyList<WorkItemDto> BatchApproveWorkItems(long organisationId, IEnumerable<long> workItemIds, long approverUserId)
    {
        var approved = new List<WorkItemDto>();
        foreach (var id in workItemIds.Distinct())
        {
            approved.Add(VerifyWorkItem(organisationId, id, approverUserId, approve: true, "Batch approved"));
        }
        return approved;
    }

    // -------------------------------------------------------------------------
    // Automatic Work Capture Engine (Deduplication, Aggregation, Simulator)
    // -------------------------------------------------------------------------
    public IReadOnlyList<WorkCaptureRuleDto> ListCaptureRules(long organisationId)
    {
        if (!_captureRules.Values.Any(r => r.OrganisationId == organisationId))
            SeedDefaultCaptureRules(organisationId);

        return _captureRules.Values.Where(r => r.OrganisationId == organisationId).OrderBy(r => r.RuleId).ToList();
    }

    public WorkCaptureRuleDto SaveCaptureRule(long organisationId, WorkCaptureRuleDto rule)
    {
        if (rule.RuleId <= 0)
            rule.RuleId = Interlocked.Increment(ref _nextRuleId);
        rule.OrganisationId = organisationId;
        _captureRules[rule.RuleId] = rule;
        return rule;
    }

    public CaptureRuleSimulationResultDto SimulateCaptureRule(long organisationId, WorkCaptureEventDto syntheticEvent)
    {
        syntheticEvent.OrganisationId = organisationId;
        var rule = ListCaptureRules(organisationId).FirstOrDefault(r =>
            r.IsEnabled &&
            r.EventType.Equals(syntheticEvent.EventType, StringComparison.OrdinalIgnoreCase));

        var (eligible, reason) = WorkCaptureEligibilityDomain.EvaluateEligibility(syntheticEvent, rule?.ExcludeSelfService ?? true);
        if (!eligible)
            return new CaptureRuleSimulationResultDto(false, rule?.RuleName, reason, null, null, null);

        if (rule is null)
            return new CaptureRuleSimulationResultDto(false, null, $"No enabled capture rule configured for '{syntheticEvent.EventType}'.", null, null, null);

        var (safeSummary, _) = WorkCaptureEligibilityDomain.BuildSafeSummary(syntheticEvent, rule.Confidentiality);
        var title = rule.TitleTemplate.Replace("{EventType}", syntheticEvent.EventType).Replace("{Summary}", safeSummary);
        return new CaptureRuleSimulationResultDto(true, rule.RuleName, "Event matches capture rule and eligibility criteria.", title, rule.Granularity, rule.ApprovalMethod);
    }

    public WorkCaptureResultDto ProcessCaptureEvent(WorkCaptureEventDto captureEvent)
    {
        var settings = GetOrganisationSettings(captureEvent.OrganisationId);
        if (!settings.EnableAutomaticCapture)
            return new WorkCaptureResultDto(false, false, false, null, "Automatic capture is disabled for this organisation.");

        var rule = ListCaptureRules(captureEvent.OrganisationId).FirstOrDefault(r =>
            r.IsEnabled &&
            r.EventType.Equals(captureEvent.EventType, StringComparison.OrdinalIgnoreCase));

        var (eligible, reason) = WorkCaptureEligibilityDomain.EvaluateEligibility(captureEvent, rule?.ExcludeSelfService ?? true);
        if (!eligible)
            return new WorkCaptureResultDto(false, false, false, null, reason);

        if (rule is null)
            return new WorkCaptureResultDto(false, false, false, null, $"No active capture rule for '{captureEvent.EventType}'.");

        // Tenant-scoped idempotency key ensures two orgs with identical SourceRecordId stay isolated
        // AND two concurrent workers processing the same event produce exactly ONE contribution!
        var dedupKey = $"{captureEvent.OrganisationId}:{captureEvent.SourceModule}:{captureEvent.EventType}:{captureEvent.SourceRecordId}";

        lock (_captureLock)
        {
            if (_processedEventKeys.TryGetValue(dedupKey, out var existingItemId))
                return new WorkCaptureResultDto(false, true, false, existingItemId, "Duplicate or replayed event ignored idempotently.");

            // Prevent double-counting project tasks already linked in Work Register
            if (captureEvent.ProjectTaskId.HasValue)
            {
                var existingProjectItem = _workItems.Values.FirstOrDefault(i =>
                    i.OrganisationId == captureEvent.OrganisationId &&
                    i.ProjectTaskId == captureEvent.ProjectTaskId.Value);
                if (existingProjectItem is not null)
                {
                    _processedEventKeys[dedupKey] = existingProjectItem.WorkItemId;
                    return new WorkCaptureResultDto(false, true, false, existingProjectItem.WorkItemId, "Project task already linked in Work Register.");
                }
            }

            var (safeSummary, confLevel) = WorkCaptureEligibilityDomain.BuildSafeSummary(captureEvent, rule.Confidentiality);

            // Daily Aggregation: combine routine transactions into one daily record with traceable SourceEventKeys
            if (rule.Granularity == CaptureGranularity.DailyAggregation)
            {
                var day = captureEvent.OccurredAtUtc.Date;
                var agg = _workItems.Values.FirstOrDefault(i =>
                    i.OrganisationId == captureEvent.OrganisationId &&
                    i.EmployeeId == captureEvent.ActorEmployeeId &&
                    i.SourceType == WorkSourceType.AutomaticallyCaptured &&
                    i.ExecutionPattern == ExecutionPattern.TransactionBased &&
                    i.WorkDateUtc.Date == day &&
                    i.Title.StartsWith($"Daily {rule.RuleName}", StringComparison.OrdinalIgnoreCase));

                if (agg is not null)
                {
                    agg.Quantity += 1;
                    agg.SourceEventKeys.Add(dedupKey);
                    _processedEventKeys[dedupKey] = agg.WorkItemId;
                    return new WorkCaptureResultDto(true, false, true, agg.WorkItemId, $"Aggregated into daily work item #{agg.WorkItemId} (total: {agg.Quantity}).");
                }
            }

            var isProject = captureEvent.ProjectId.HasValue || captureEvent.SourceModule.Equals("Projects", StringComparison.OrdinalIgnoreCase);
            var title = rule.Granularity == CaptureGranularity.DailyAggregation
                ? $"Daily {rule.RuleName} ({captureEvent.OccurredAtUtc:yyyy-MM-dd})"
                : rule.TitleTemplate.Replace("{EventType}", captureEvent.EventType).Replace("{Summary}", safeSummary);

            var item = CreateWorkItem(captureEvent.OrganisationId, new WorkItemDto
            {
                OrganisationId = captureEvent.OrganisationId,
                EmployeeId = captureEvent.ActorEmployeeId,
                EmployeeName = captureEvent.ActorEmployeeName,
                HistoricalDepartmentId = captureEvent.ActorDepartmentId,
                HistoricalDepartmentName = captureEvent.ActorDepartmentName,
                Title = title,
                Description = safeSummary,
                PlanningClassification = isProject ? PlanningClassification.Planned : PlanningClassification.Unplanned,
                WorkNature = rule.WorkNature,
                SourceType = isProject ? WorkSourceType.ProjectManagement : WorkSourceType.AutomaticallyCaptured,
                ExecutionPattern = rule.Granularity == CaptureGranularity.DailyAggregation ? ExecutionPattern.TransactionBased : ExecutionPattern.OneTime,
                ProjectId = captureEvent.ProjectId,
                ProjectTaskId = captureEvent.ProjectTaskId,
                Quantity = 1m,
                Unit = rule.Granularity == CaptureGranularity.DailyAggregation ? "Transactions" : "Deliverable",
                Status = rule.ApprovalMethod == WorkApprovalMethod.SourceBasedVerification ? WorkItemStatus.EvaluationEligible : WorkItemStatus.PendingApproval,
                IsEvaluationEligible = rule.ApprovalMethod == WorkApprovalMethod.SourceBasedVerification,
                SourceFactsReadOnly = true,
                Confidentiality = confLevel,
                SourceEventKeys = [dedupKey],
                WorkDateUtc = captureEvent.OccurredAtUtc
            });

            AttachEvidence(captureEvent.OrganisationId, item.WorkItemId, new WorkEvidenceDto
            {
                EvidenceType = "SourceReference",
                Summary = safeSummary,
                SourceReferenceId = captureEvent.SourceRecordId,
                Confidentiality = confLevel
            });

            _processedEventKeys[dedupKey] = item.WorkItemId;
            return new WorkCaptureResultDto(true, false, false, item.WorkItemId, "Captured eligible work contribution.");
        }
    }

    // -------------------------------------------------------------------------
    // Recurring Work
    // -------------------------------------------------------------------------
    public RecurringWorkRuleDto SaveRecurringRule(long organisationId, RecurringWorkRuleDto rule)
    {
        if (rule.RecurringRuleId <= 0)
            rule.RecurringRuleId = Interlocked.Increment(ref _nextRecurringId);
        rule.OrganisationId = organisationId;
        _recurringRules[rule.RecurringRuleId] = rule;
        return rule;
    }

    public RecurringGenerationResultDto GenerateRecurringWorkOccurrence(long organisationId, long recurringRuleId, bool employeeOnApprovedLeave)
    {
        if (!_recurringRules.TryGetValue(recurringRuleId, out var rule) || rule.OrganisationId != organisationId || !rule.IsActive)
            throw new KeyNotFoundException("Recurring work rule not found.");

        if (employeeOnApprovedLeave && rule.SkipOrReassignOnApprovedLeave)
        {
            if (rule.CoverageEmployeeId.HasValue)
            {
                var reassigned = CreateWorkItem(organisationId, new WorkItemDto
                {
                    EmployeeId = rule.CoverageEmployeeId.Value,
                    EmployeeName = rule.CoverageEmployeeName ?? $"Employee #{rule.CoverageEmployeeId.Value}",
                    HistoricalDepartmentId = rule.DepartmentId,
                    Title = $"{rule.Title} (Leave Coverage)",
                    PlanningClassification = PlanningClassification.Planned,
                    WorkNature = rule.WorkNature,
                    SourceType = WorkSourceType.RecurringGenerator,
                    ExecutionPattern = ExecutionPattern.Recurring,
                    Status = WorkItemStatus.Assigned
                });
                return new RecurringGenerationResultDto(true, reassigned.WorkItemId, rule.CoverageEmployeeId.Value, "Employee on approved leave; reassigned to coverage employee.");
            }
            return new RecurringGenerationResultDto(false, null, null, "Skipped occurrence because employee is on approved leave.");
        }

        var created = CreateWorkItem(organisationId, new WorkItemDto
        {
            EmployeeId = rule.EmployeeId,
            EmployeeName = rule.EmployeeName,
            HistoricalDepartmentId = rule.DepartmentId,
            Title = rule.Title,
            PlanningClassification = PlanningClassification.Planned,
            WorkNature = rule.WorkNature,
            SourceType = WorkSourceType.RecurringGenerator,
            ExecutionPattern = ExecutionPattern.Recurring,
            Status = WorkItemStatus.Assigned
        });
        return new RecurringGenerationResultDto(true, created.WorkItemId, rule.EmployeeId, "Generated scheduled recurring work item.");
    }

    // -------------------------------------------------------------------------
    // Immutable Evaluation Snapshots
    // -------------------------------------------------------------------------
    public EvaluationSnapshotDto CloseEvaluationPeriod(
        long organisationId,
        long employeeId,
        string employeeName,
        string evaluationPeriod,
        string frameworkCode,
        long evaluatorUserId,
        decimal? finalScore = null)
    {
        WorkCaptureEligibilityDomain.EnsureNotSelfApproval(employeeId, evaluatorUserId, "formal performance evaluation");

        var framework = ListEvaluationFrameworks(organisationId)
            .FirstOrDefault(f => f.FrameworkCode.Equals(frameworkCode, StringComparison.OrdinalIgnoreCase))
            ?? ListEvaluationFrameworks(organisationId)[0];

        var eligibleItems = _workItems.Values
            .Where(i => i.OrganisationId == organisationId && i.EmployeeId == employeeId && i.IsEvaluationEligible)
            .Select(i => new EvaluationSnapshotItemDto
            {
                WorkItemId = i.WorkItemId,
                Title = i.Title,
                WorkNature = i.WorkNature,
                Quantity = i.Quantity,
                Unit = i.Unit,
                HistoricalDepartmentId = i.HistoricalDepartmentId
            })
            .ToList();

        var snapshot = new EvaluationSnapshotDto
        {
            SnapshotId = Interlocked.Increment(ref _nextSnapshotId),
            OrganisationId = organisationId,
            EmployeeId = employeeId,
            EmployeeName = employeeName,
            EvaluationPeriod = evaluationPeriod,
            FrameworkCode = framework.FrameworkCode,
            FrameworkVersion = framework.VersionNumber,
            FrozenCriteriaWeights = framework.Criteria.ToDictionary(c => c.Code, c => c.WeightPercent),
            FrozenContributions = eligibleItems,
            FinalScore = finalScore,
            EvaluatedByUserId = evaluatorUserId,
            IsClosedImmutable = true,
            ClosedAtUtc = DateTime.UtcNow
        };

        _snapshots[snapshot.SnapshotId] = snapshot;
        return snapshot;
    }

    public IReadOnlyList<EvaluationSnapshotDto> ListEvaluationSnapshots(long organisationId, long? employeeId = null) =>
        _snapshots.Values
            .Where(s => s.OrganisationId == organisationId && (!employeeId.HasValue || s.EmployeeId == employeeId.Value))
            .OrderByDescending(s => s.ClosedAtUtc)
            .ToList();

    // -------------------------------------------------------------------------
    // Dashboards
    // -------------------------------------------------------------------------
    public EmployeeWorkDashboardDto GetEmployeeDashboard(long organisationId, long employeeId)
    {
        var items = ListWorkItems(organisationId, employeeId);
        var activeObjectives = ListWorkPlans(organisationId, employeeId)
            .Where(p => p.Status == WorkPlanStatus.Active)
            .Sum(p => p.Objectives.Count);

        return new EmployeeWorkDashboardDto(
            employeeId,
            activeObjectives,
            items.Count(i => i.PlanningClassification == PlanningClassification.Planned),
            items.Count(i => i.PlanningClassification == PlanningClassification.Unplanned),
            items.Count(i => i.SourceType == WorkSourceType.AutomaticallyCaptured),
            items.Count(i => i.Status is WorkItemStatus.PendingApproval or WorkItemStatus.SubmittedForVerification),
            items.Count(i => i.IsEvaluationEligible),
            items.Count(i => i.Status == WorkItemStatus.Disputed));
    }

    public TeamWorkDashboardDto GetTeamDashboard(long organisationId)
    {
        var items = ListWorkItems(organisationId);
        return new TeamWorkDashboardDto(
            organisationId,
            items.Count,
            items.Count(i => i.Status is WorkItemStatus.PendingApproval or WorkItemStatus.SubmittedForVerification),
            items.Count(i => i.PlanningClassification == PlanningClassification.Planned),
            items.Count(i => i.PlanningClassification == PlanningClassification.Unplanned),
            items.Count(i => i.SourceType == WorkSourceType.AutomaticallyCaptured),
            items.Count(i => i.Status == WorkItemStatus.Disputed));
    }

    // -------------------------------------------------------------------------
    // Seed Data
    // -------------------------------------------------------------------------
    private void SeedDefaultCaptureRules(long organisationId)
    {
        SaveCaptureRule(organisationId, new WorkCaptureRuleDto { RuleName = "Leave Approvals", SourceModule = "Leave", EventType = "LeaveRequest.Approved", WorkNature = WorkNature.Supervisory, Granularity = CaptureGranularity.DailyAggregation, ApprovalMethod = WorkApprovalMethod.BatchApproval, ExcludeSelfService = true });
        SaveCaptureRule(organisationId, new WorkCaptureRuleDto { RuleName = "Overtime Approvals", SourceModule = "Overtime", EventType = "OvertimeRequest.Approved", WorkNature = WorkNature.Supervisory, Granularity = CaptureGranularity.DailyAggregation, ApprovalMethod = WorkApprovalMethod.BatchApproval, ExcludeSelfService = true });
        SaveCaptureRule(organisationId, new WorkCaptureRuleDto { RuleName = "Help Desk Resolutions", SourceModule = "HelpDesk", EventType = "HelpDeskTicket.Resolved", WorkNature = WorkNature.ServiceDelivery, Granularity = CaptureGranularity.IndividualTransaction, ApprovalMethod = WorkApprovalMethod.BatchApproval, ExcludeSelfService = true });
        SaveCaptureRule(organisationId, new WorkCaptureRuleDto { RuleName = "Project Task Completions", SourceModule = "Projects", EventType = "ProjectTask.Completed", WorkNature = WorkNature.ProjectRelated, Granularity = CaptureGranularity.IndividualTransaction, ApprovalMethod = WorkApprovalMethod.SourceBasedVerification, ExcludeSelfService = false });
        SaveCaptureRule(organisationId, new WorkCaptureRuleDto { RuleName = "Clinical Duty Services", SourceModule = "Healthcare", EventType = "ClinicalDuty.Completed", WorkNature = WorkNature.ServiceDelivery, Granularity = CaptureGranularity.IndividualTransaction, ApprovalMethod = WorkApprovalMethod.BatchApproval, Confidentiality = ConfidentialityLevel.ClinicalProtected, ExcludeSelfService = false });
        SaveCaptureRule(organisationId, new WorkCaptureRuleDto { RuleName = "Confidential Finance Reconciliation", SourceModule = "Finance", EventType = "Finance.ReconciliationCompleted", WorkNature = WorkNature.Compliance, Granularity = CaptureGranularity.IndividualTransaction, ApprovalMethod = WorkApprovalMethod.IndividualApproval, Confidentiality = ConfidentialityLevel.ConfidentialRedacted, ExcludeSelfService = false });
    }

    private static List<WorkPlanTemplateDto> BuildStarterTemplates() =>
    [
        new() { TemplateId = 1, TemplateCode = "TPL_HR", TemplateName = "Human Resources Operations", IndustryCode = "CORPORATE", RoleFamily = "Human Resources", StarterObjectives = ["Employee request processing SLA", "Recruitment & onboarding delivery", "Attendance & records accuracy"] },
        new() { TemplateId = 2, TemplateCode = "TPL_HELPDESK", TemplateName = "Help Desk & Service Desk", IndustryCode = "IT", RoleFamily = "Support", StarterObjectives = ["Incident resolution SLA compliance", "Service request fulfilment", "Customer satisfaction & escalation handling"] },
        new() { TemplateId = 3, TemplateCode = "TPL_DEV", TemplateName = "Software Development & Engineering", IndustryCode = "IT", RoleFamily = "Engineering", StarterObjectives = ["Feature implementation & quality", "Defect resolution & code reviews", "Technical documentation & reliability"] },
        new() { TemplateId = 4, TemplateCode = "TPL_HEALTHCARE", TemplateName = "Clinical & Healthcare Delivery", IndustryCode = "HEALTHCARE", RoleFamily = "Clinical", StarterObjectives = ["Assigned clinical duties & patient service", "Quality & safety compliance", "Continuing professional development"] },
        new() { TemplateId = 5, TemplateCode = "TPL_EDUCATION", TemplateName = "Academic & Teaching Responsibilities", IndustryCode = "EDUCATION", RoleFamily = "Faculty", StarterObjectives = ["Curriculum delivery & lesson preparation", "Student assessments & feedback", "Academic & institutional contributions"] },
        new() { TemplateId = 6, TemplateCode = "TPL_HOSPITALITY", TemplateName = "Hospitality & Resort Operations", IndustryCode = "HOSPITALITY", RoleFamily = "Guest Services", StarterObjectives = ["Guest service quality & satisfaction", "Operational readiness & housekeeping", "Prompt guest issue resolution"] },
        new() { TemplateId = 7, TemplateCode = "TPL_FINANCE", TemplateName = "Finance & Payroll Administration", IndustryCode = "CORPORATE", RoleFamily = "Finance", StarterObjectives = ["Timely payroll & transaction processing", "Reconciliation & budget monitoring", "Regulatory & audit compliance"] },
        new() { TemplateId = 8, TemplateCode = "TPL_MANAGEMENT", TemplateName = "Management & Supervision", IndustryCode = "GENERAL", RoleFamily = "Leadership", StarterObjectives = ["Team work planning & workload balance", "Timely staff request & performance reviews", "Strategic departmental deliverables"] },
        new() { TemplateId = 9, TemplateCode = "TPL_RETAIL", TemplateName = "Retail & Store Operations", IndustryCode = "RETAIL", RoleFamily = "Sales", StarterObjectives = ["Customer service & sales targets", "Stock & inventory accuracy", "Store operational standards"] },
        new() { TemplateId = 10, TemplateCode = "TPL_ENGINEERING", TemplateName = "Construction & Site Engineering", IndustryCode = "MANUFACTURING", RoleFamily = "Engineering", StarterObjectives = ["Site inspections & safety compliance", "Milestone & engineering deliverables", "Preventive maintenance quality"] }
    ];

    private static List<EvaluationFrameworkDto> BuildStarterFrameworks() =>
    [
        new() { FrameworkId = 1, FrameworkCode = "GENERAL_COMMERCIAL", FrameworkName = "General Commercial Performance", IndustryCode = "CORPORATE", Criteria = [new() { Code = "OBJECTIVES", Name = "Objective Achievement", WeightPercent = 40 }, new() { Code = "QUALITY", Name = "Work Quality & Accuracy", WeightPercent = 25 }, new() { Code = "TIMELINESS", Name = "Timeliness & Reliability", WeightPercent = 20 }, new() { Code = "COMPETENCIES", Name = "Professional Competencies", WeightPercent = 15 }] },
        new() { FrameworkId = 2, FrameworkCode = "MALDIVES_CSC", FrameworkName = "Maldives Civil Service (Requires Official CSC Weight Confirmation)", IndustryCode = "GOVERNMENT", RequiresRegulatoryValidation = true, Criteria = [new() { Code = "WORKPLAN", Name = "Approved Individual Work Plan Targets", WeightPercent = 60 }, new() { Code = "COMPETENCIES", Name = "Core Competencies & Conduct", WeightPercent = 40 }] },
        new() { FrameworkId = 3, FrameworkCode = "HEALTHCARE_QUALITY", FrameworkName = "Healthcare Quality & Safety", IndustryCode = "HEALTHCARE", Criteria = [new() { Code = "SAFETY", Name = "Quality & Safety Compliance", WeightPercent = 35 }, new() { Code = "DELIVERY", Name = "Clinical Service Delivery", WeightPercent = 35 }, new() { Code = "DOCS", Name = "Documentation & Development", WeightPercent = 30 }] },
        new() { FrameworkId = 4, FrameworkCode = "HOSPITALITY_SERVICE", FrameworkName = "Hospitality Service Excellence", IndustryCode = "HOSPITALITY", Criteria = [new() { Code = "GUEST_SAT", Name = "Guest Satisfaction & Service Quality", WeightPercent = 45 }, new() { Code = "OPS", Name = "Operational Readiness", WeightPercent = 35 }, new() { Code = "TEAMWORK", Name = "Teamwork & Timeliness", WeightPercent = 20 }] },
        new() { FrameworkId = 5, FrameworkCode = "IT_ENGINEERING", FrameworkName = "IT & Software Engineering", IndustryCode = "IT", Criteria = [new() { Code = "DELIVERABLES", Name = "Deliverable Achievement", WeightPercent = 40 }, new() { Code = "TECH_QUALITY", Name = "Technical Quality & Reliability", WeightPercent = 40 }, new() { Code = "INNOVATION", Name = "Documentation & Innovation", WeightPercent = 20 }] }
    ];
}
