using HRM.WorkManagement.Application;
using HRM.WorkManagement.Contracts;
using Xunit;

namespace HRM.WorkManagement.Tests;

public sealed class WorkManagementAcceptanceTests
{
    [Fact]
    public void SelfServiceExclusion_And_SupervisorCapture_And_HelpDeskResolution()
    {
        var svc = new WorkManagementService();

        // 1. Employee submits own leave request -> NO work contribution
        var ownLeave = svc.ProcessCaptureEvent(new WorkCaptureEventDto
        {
            OrganisationId = 10, SourceModule = "Leave", EventType = "LeaveRequest.Approved",
            SourceRecordId = "LR-1", ActorEmployeeId = 101, SubjectEmployeeId = 101, IsSelfServiceAction = true
        });
        Assert.False(ownLeave.Captured);

        // 2. HR officer submits own overtime request (Actor == Subject) -> NO work contribution
        var ownOt = svc.ProcessCaptureEvent(new WorkCaptureEventDto
        {
            OrganisationId = 10, SourceModule = "Overtime", EventType = "OvertimeRequest.Approved",
            SourceRecordId = "OT-1", ActorEmployeeId = 105, SubjectEmployeeId = 105
        });
        Assert.False(ownOt.Captured);

        // 3. Supervisor approves another employee's leave -> CAPTURED
        var supLeave = svc.ProcessCaptureEvent(new WorkCaptureEventDto
        {
            OrganisationId = 10, SourceModule = "Leave", EventType = "LeaveRequest.Approved",
            SourceRecordId = "LR-2", ActorEmployeeId = 200, ActorEmployeeName = "Supervisor", ActorDepartmentId = 5, SubjectEmployeeId = 101
        });
        Assert.True(supLeave.Captured);
        Assert.NotNull(supLeave.WorkItemId);

        // 4. Help desk officer resolves customer issue -> CAPTURED
        var ticket = svc.ProcessCaptureEvent(new WorkCaptureEventDto
        {
            OrganisationId = 10, SourceModule = "HelpDesk", EventType = "HelpDeskTicket.Resolved",
            SourceRecordId = "HD-99", ActorEmployeeId = 301, ActorEmployeeName = "Support Agent", ActorDepartmentId = 9, Summary = "Resolved VPN issue"
        });
        Assert.True(ticket.Captured);
    }

    [Fact]
    public void Deduplication_ConcurrentWorkers_And_50RoutineTransactions_Aggregation()
    {
        var svc = new WorkManagementService();
        var day = new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);

        // 50 routine leave approvals by HR officer -> aggregated into 1 daily work record with Quantity = 50
        for (var i = 1; i <= 50; i++)
        {
            var res = svc.ProcessCaptureEvent(new WorkCaptureEventDto
            {
                OrganisationId = 10, SourceModule = "Leave", EventType = "LeaveRequest.Approved",
                SourceRecordId = $"LR-BATCH-{i}", ActorEmployeeId = 500, ActorEmployeeName = "HR Officer", ActorDepartmentId = 2, SubjectEmployeeId = 1000 + i, OccurredAtUtc = day
            });
            Assert.True(res.Captured);
        }

        var hrItems = svc.ListWorkItems(10, employeeId: 500);
        Assert.Single(hrItems);
        Assert.Equal(50m, hrItems[0].Quantity);
        Assert.Equal(50, hrItems[0].SourceEventKeys.Count);

        // Replay same event & concurrent parallel workers processing same event -> exactly ONE contribution
        var concurrentResults = Enumerable.Range(0, 8).AsParallel().Select(_ =>
            svc.ProcessCaptureEvent(new WorkCaptureEventDto
            {
                OrganisationId = 10, SourceModule = "HelpDesk", EventType = "HelpDeskTicket.Resolved",
                SourceRecordId = "HD-CONCURRENT-1", ActorEmployeeId = 501, ActorDepartmentId = 2, Summary = "Fixed printer"
            })).ToList();

        Assert.Equal(1, concurrentResults.Count(r => r.Captured));
        Assert.Equal(7, concurrentResults.Count(r => r.WasDeduplicated));
    }

    [Fact]
    public void ProjectIntegration_UnplannedWork_BatchApproval_And_AntiSelfApproval()
    {
        var svc = new WorkManagementService();

        // Project task completed -> linked without duplication on replay
        var p1 = svc.ProcessCaptureEvent(new WorkCaptureEventDto
        {
            OrganisationId = 10, SourceModule = "Projects", EventType = "ProjectTask.Completed",
            SourceRecordId = "PT-77", ActorEmployeeId = 601, ActorDepartmentId = 3, ProjectId = 12, ProjectTaskId = 77, Summary = "Implemented API"
        });
        var p2 = svc.ProcessCaptureEvent(new WorkCaptureEventDto
        {
            OrganisationId = 10, SourceModule = "Projects", EventType = "ProjectTask.Completed",
            SourceRecordId = "PT-77-ALT", ActorEmployeeId = 601, ActorDepartmentId = 3, ProjectId = 12, ProjectTaskId = 77, Summary = "Duplicate task link"
        });
        Assert.True(p1.Captured);
        Assert.True(p2.WasDeduplicated);

        // Employee manually records unplanned work -> SubmittedForVerification + flagged when lacking work plan
        var unplanned = svc.RecordUnplannedWork(10, new WorkItemDto { EmployeeId = 601, HistoricalDepartmentId = 3, Title = "Emergency server recovery" });
        Assert.Equal(WorkItemStatus.SubmittedForVerification, unplanned.Status);
        Assert.True(unplanned.FlaggedForObjectiveMapping);

        // Employee attempts self-approval -> REJECTED
        Assert.Throws<UnauthorizedAccessException>(() => svc.VerifyWorkItem(10, unplanned.WorkItemId, approverUserId: 601, approve: true));

        // Supervisor batch-approves -> becomes EvaluationEligible
        var approved = svc.BatchApproveWorkItems(10, [unplanned.WorkItemId], approverUserId: 999);
        Assert.Single(approved);
        Assert.True(approved[0].IsEvaluationEligible);
    }

    [Fact]
    public void TenantIsolation_DepartmentEvidenceIsolation_HistoricalAttribution_And_Disputes()
    {
        var svc = new WorkManagementService();

        // Two organisations use identical SourceRecordId ("REQ-1001") -> strictly isolated
        var orgA = svc.ProcessCaptureEvent(new WorkCaptureEventDto { OrganisationId = 10, SourceModule = "HelpDesk", EventType = "HelpDeskTicket.Resolved", SourceRecordId = "REQ-1001", ActorEmployeeId = 1, ActorDepartmentId = 100 });
        var orgB = svc.ProcessCaptureEvent(new WorkCaptureEventDto { OrganisationId = 20, SourceModule = "HelpDesk", EventType = "HelpDeskTicket.Resolved", SourceRecordId = "REQ-1001", ActorEmployeeId = 2, ActorDepartmentId = 200 });
        Assert.True(orgA.Captured);
        Assert.True(orgB.Captured);
        Assert.NotEqual(orgA.WorkItemId, orgB.WorkItemId);

        // Unauthorised department cannot access evidence of Department 100
        var itemA = svc.ListWorkItems(10).First(i => i.WorkItemId == orgA.WorkItemId);
        Assert.Throws<UnauthorizedAccessException>(() => svc.GetEvidenceAuthorized(10, itemA.WorkItemId, itemA.Evidence[0].EvidenceId, callerDepartmentId: 999, isOrgWide: false));

        // Historical department preserved even when querying later; employee can dispute attribution
        var disputed = svc.DisputeWorkAttribution(10, itemA.WorkItemId, 1, "Attributed to wrong agent");
        Assert.Equal(WorkItemStatus.Disputed, disputed.Status);
        Assert.Equal(100, disputed.HistoricalDepartmentId);
    }

    [Fact]
    public void ImmutableEvaluationSnapshot_HealthcarePhiRedaction_SharedWork_Reversal_And_RecurringLeave()
    {
        var svc = new WorkManagementService();

        // Healthcare clinical duty -> patient data excluded
        var clinical = svc.ProcessCaptureEvent(new WorkCaptureEventDto
        {
            OrganisationId = 10, SourceModule = "Healthcare", EventType = "ClinicalDuty.Completed",
            SourceRecordId = "CLIN-42", ActorEmployeeId = 701, ActorDepartmentId = 8,
            ContainsClinicalOrPatientData = true, RawSensitivePayload = "Patient: Confidential Name / Diagnosis"
        });
        var clinicalItem = svc.ListWorkItems(10, 701).Single();
        Assert.Equal(ConfidentialityLevel.ClinicalProtected, clinicalItem.Confidentiality);
        Assert.DoesNotContain("Confidential Name", clinicalItem.Description);

        // Shared contributors preserve individual contributions
        svc.AddSharedContributors(10, clinicalItem.WorkItemId,
        [
            new() { EmployeeId = 701, Role = "Primary", ContributionDescription = "Lead clinical care" },
            new() { EmployeeId = 702, Role = "Supporting", ContributionDescription = "Triage coordination" }
        ]);
        Assert.Equal(2, clinicalItem.Contributors.Count);

        // Source reversal retains supervisory credit under default policy with review note
        var reversed = svc.HandleSourceTransactionReversal(10, "CLIN-42", "Schedule adjusted");
        Assert.NotNull(reversed.ReversalNote);

        // Recurring assignment falling on approved leave -> reassigned to coverage employee
        var recRule = svc.SaveRecurringRule(10, new RecurringWorkRuleDto { EmployeeId = 701, DepartmentId = 8, Title = "Weekly Equipment Inspection", SkipOrReassignOnApprovedLeave = true, CoverageEmployeeId = 702 });
        var recGen = svc.GenerateRecurringWorkOccurrence(10, recRule.RecurringRuleId, employeeOnApprovedLeave: true);
        Assert.True(recGen.Generated);
        Assert.Equal(702, recGen.AssignedEmployeeId);

        // Close evaluation period -> immutable snapshot unaffected when org later changes framework weights!
        svc.VerifyWorkItem(10, clinicalItem.WorkItemId, approverUserId: 900, approve: true);
        var snapshot = svc.CloseEvaluationPeriod(10, 701, "Dr. Amina", "2026-Annual", "HEALTHCARE_QUALITY", evaluatorUserId: 900, finalScore: 92.5m);
        var frozenSafetyWeight = snapshot.FrozenCriteriaWeights["SAFETY"];

        svc.UpdateFrameworkWeights(10, "HEALTHCARE_QUALITY", new Dictionary<string, decimal> { ["SAFETY"] = 50m });
        var reloadedSnapshot = svc.ListEvaluationSnapshots(10, 701).Single();
        Assert.Equal(frozenSafetyWeight, reloadedSnapshot.FrozenCriteriaWeights["SAFETY"]);
        Assert.True(reloadedSnapshot.IsClosedImmutable);
    }
}
