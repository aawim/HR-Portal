using HRM.ActivityLogs.Abstractions;
using HRM.AuditLogs.Abstractions;
using HRM.AuditLogs.Models;
using HRM.Models;
using HRM.TalentManagement.Application.Scoring;
using HRM.TalentManagement.Domain.Constants;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;
using RuntimeAssessment = HRM.Services.Talent.TalentAssessmentService;
using RuntimeInsight = HRM.Services.Talent.TalentInsightService;
using RuntimeSuccession = HRM.Services.Talent.TalentSuccessionService;

namespace HRM.Api.UnitTests;

public sealed class TalentAdvancedServiceTests
{
    private static IAuditLogService Audit(Action? recorded = null) => StubProxy.For<IAuditLogService>((method, _) => method switch
    {
        nameof(IAuditLogService.RecordAsync) => Record(),
        _ => throw new NotSupportedException(method)
    });
    private static Task<AuditLogResult> Record(Action? callback = null) { callback?.Invoke(); return Task.FromResult(AuditLogResult.Success(1, Guid.NewGuid())); }
    private static IActivityLogService Activity(Action? recorded = null) => StubProxy.For<IActivityLogService>((method, _) => method switch
    {
        nameof(IActivityLogService.EnqueueAsync) or nameof(IActivityLogService.RecordAsync) => Complete(),
        _ => throw new NotSupportedException(method)
    });
    private static Task Complete(Action? callback = null) { callback?.Invoke(); return Task.CompletedTask; }

    [Fact]
    public async Task Evidence_collection_creates_source_references_and_system_ratings_only_when_data_is_sufficient()
    {
        var factory = new QueryFactory(); var access = new FakeAccess(); access.Permissions.Add(TalentPermissions.SubmitAssessment);
        await using (var db = factory.CreateDbContext())
        {
            db.TalentCycles.Add(new() { AssessmentCycleId = 1, OrganisationId = 10, Name = "2026 Review", PeriodStart = new(2026, 1, 1), PeriodEnd = new(2026, 12, 31), SubmissionDeadline = new(2027, 1, 31), Status = TalentCycleStatuses.InProgress });
            db.TalentFrameworks.Add(new() { AssessmentFrameworkId = 1, OrganisationId = 10, Code = "TEST", Name = "Test", Versions = [new() { AssessmentFrameworkVersionId = 1, OrganisationId = 10,
                Criteria = [new() { AssessmentCriterionId = 1, OrganisationId = 10, Code = "PERF_DELIVERY", Dimension = TalentDimensions.Performance, Name = "Delivery", Description = "Delivery", SortOrder = 1 },
                    new() { AssessmentCriterionId = 2, OrganisationId = 10, Code = "PERF_KPI", Dimension = TalentDimensions.Performance, Name = "KPI", Description = "KPI", SortOrder = 2 }] }] });
            db.TalentAssessments.Add(new() { AssessmentId = 1, AssessmentCycleId = 1, OrganisationId = 10, IndividualId = 100, JobId = 200, AssessmentFrameworkVersionId = 1, Status = TalentAssessmentStatuses.InProgress,
                Evaluators = [new() { OrganisationId = 10, EvaluatorIndividualId = 100, SourceType = TalentEvaluatorSources.SelfAssessment }] });
            db.Evaluations.Add(new Evaluation { EvaluationId = 10, OrganisationId = 10, StaffId = 100, StaffName = "Alice", EvaluatorStaffId = 200, EvaluatorName = "Supervisor", EvaluationDate = new(2026, 10, 1), Period = "2026", OverallRating = 4.2m, Status = "Finalised" });
            for (var i = 1; i <= 3; i++) db.ProjectTasks.Add(new ProjectTask { TaskId = i, ProjectId = 1, TaskReference = $"T{i}", Title = $"Task {i}", AssignedStaffId = 100,
                Priority = "High", Status = "Completed", ExpectedEndDate = new DateTime(2026, 9, i + 5), ActualCompletionDate = new DateTime(2026, 9, i + 4) });
            await db.SaveChangesAsync();
        }
        var service = new RuntimeAssessment(factory, access, Audit(), Activity(), new TalentScoringService());
        var result = await service.CollectEvidenceAsync(1);
        Assert.True(result.Success);
        await using var verify = factory.CreateDbContext();
        Assert.Contains(await verify.TalentEvidence.ToListAsync(), x => x.SourceModule == "Task" && x.SourceReference.StartsWith("tasks:"));
        Assert.Contains(await verify.TalentEvidence.ToListAsync(), x => x.SourceModule == "Evaluation" && x.SourceReference == "EV_Evaluations:10");
        Assert.Contains(await verify.TalentRatings.ToListAsync(), x => x.SourceType == TalentEvaluatorSources.SystemEvidence && x.RatingValue.HasValue);
    }

    [Fact]
    public async Task Succession_mutation_emits_audit_and_activity_records()
    {
        var factory = new QueryFactory(); var access = new FakeAccess(); access.Permissions.Add(TalentPermissions.ManageSuccession);
        await using (var db = factory.CreateDbContext()) { db.Positions.Add(new Position { PositionId = 50, OrganisationId = 10, Name = "Director", IsActive = true }); await db.SaveChangesAsync(); }
        var auditCount = 0; var activityCount = 0;
        var audit = StubProxy.For<IAuditLogService>((method, _) => method == nameof(IAuditLogService.RecordAsync) ? Record(() => auditCount++) : throw new NotSupportedException(method));
        var activity = StubProxy.For<IActivityLogService>((method, _) => method == nameof(IActivityLogService.EnqueueAsync) ? Complete(() => activityCount++) : throw new NotSupportedException(method));
        var result = await new RuntimeSuccession(factory, access, audit, activity).SaveCriticalPositionAsync(new() { PositionId = 50, RiskLevel = "Critical", Rationale = "Continuity risk" });
        Assert.True(result.Success); Assert.Equal(1, auditCount); Assert.Equal(1, activityCount);
    }

    [Fact]
    public async Task Advisory_insight_is_rules_based_and_grounded_in_assessment_evidence()
    {
        var factory = new QueryFactory(); var access = new FakeAccess();
        await using (var db = factory.CreateDbContext())
        {
            db.TalentFrameworks.Add(new() { AssessmentFrameworkId = 1, OrganisationId = 10, Code = "INSIGHT", Name = "Insight", Versions = [new()
            {
                AssessmentFrameworkVersionId = 1, OrganisationId = 10,
                Criteria =
                [
                    new() { AssessmentCriterionId = 1, OrganisationId = 10, Code = "DELIVERY", Dimension = TalentDimensions.Performance, Name = "Delivery", Description = "Delivery", MandatoryEvidence = true, SortOrder = 1 },
                    new() { AssessmentCriterionId = 2, OrganisationId = 10, Code = "LEADERSHIP", Dimension = TalentDimensions.Potential, Name = "Leadership", Description = "Leadership", MandatoryEvidence = true, SortOrder = 2 }
                ]
            }] });
            db.TalentAssessments.Add(new()
            {
                AssessmentId = 1, AssessmentCycleId = 1, OrganisationId = 10, IndividualId = 100, JobId = 200,
                AssessmentFrameworkVersionId = 1, PerformanceScorePercent = 85, PotentialScorePercent = 55,
                EvidenceCoveragePercent = 40, RecommendedBoxNumber = 6,
                Evidence =
                [
                    new() { OrganisationId = 10, AssessmentCriterionId = 1, SourceModule = "Task", SourceReference = "tasks:42", Summary = "Delivered the programme ahead of schedule.", SuggestedRatingValue = 5 },
                    new() { OrganisationId = 10, SourceModule = "Attendance", SourceReference = "attendance:2026", Summary = "Attendance reliability requires attention.", SuggestedRatingValue = 2 }
                ]
            });
            db.TalentMatrixCategories.Add(new() { MatrixCategoryId = 1, MatrixConfigurationId = 1, OrganisationId = 10, BoxNumber = 6, Code = "BOX6", Name = "Strong Performer", RecommendedActionsJson = "[\"Create a focused leadership development plan.\"]" });
            await db.SaveChangesAsync();
        }

        var result = await new RuntimeInsight(factory, access).GetAsync(1);

        Assert.NotNull(result);
        Assert.False(result.IsAiGenerated);
        Assert.Contains("decision support only", result.Disclaimer, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(result.Strengths, x => x.Contains("High band", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Risks, x => x.Contains("Attendance reliability", StringComparison.Ordinal));
        Assert.Contains(result.EvidenceGaps, x => x.Contains("Leadership", StringComparison.Ordinal));
        Assert.Contains("Create a focused leadership development plan.", result.DevelopmentRecommendations);
        Assert.Contains("Task: tasks:42", result.SourceReferences);
    }
}
