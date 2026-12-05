using HRM.Models;
using HRM.Services;
using HRM.TalentManagement.Application.Abstractions;
using HRM.TalentManagement.Application.Contracts;
using HRM.TalentManagement.Application.Scoring;
using HRM.TalentManagement.Domain.Constants;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HRM.Api.UnitTests;

public sealed class TalentPlanningServiceTests
{
    private static (TalentPlanningService Service, QueryFactory Factory, FakeAccess Access) Create()
    {
        var factory = new QueryFactory(ignoreTransactions: true); var access = new FakeAccess(); access.Actor!.IsHRManager = true;
        return (new TalentPlanningService(factory, access, new TalentScoringService()), factory, access);
    }

    [Fact]
    public async Task Development_plan_tracks_action_and_aggregate_progress()
    {
        var (service, factory, _) = Create();
        var saved = await service.SaveAsync(new SaveDevelopmentPlanRequest { IndividualId = 100, CareerPathway = TalentCareerPathways.Leadership,
            Objectives = [new() { Objective = "Lead a cross-functional improvement initiative", SuccessCriteria = "Approved outcome delivered",
                Actions = [new() { Action = "Lead the quarterly improvement project", ActionType = "StretchAssignment" }] }] });
        Assert.True(saved.Success);
        int actionId;
        await using (var db = factory.CreateDbContext()) actionId = await db.TalentDevelopmentActions.Select(x => x.DevelopmentActionId).SingleAsync();
        Assert.True((await service.UpdateProgressAsync(new() { PlanId = saved.Id!.Value, ActionId = actionId, ProgressPercent = 60, Comments = "On track" })).Success);
        await using var verify = factory.CreateDbContext(); var plan = await verify.TalentDevelopmentPlans.Include(x => x.Reviews).SingleAsync();
        Assert.Equal(60, plan.ProgressPercent); Assert.Equal("Active", plan.Status); Assert.Single(plan.Reviews);
    }

    [Fact]
    public async Task Approved_calibration_preserves_original_and_creates_calibrated_snapshot()
    {
        var (service, factory, _) = Create();
        await using (var db = factory.CreateDbContext())
        {
            db.TalentFrameworks.Add(new() { AssessmentFrameworkId = 1, OrganisationId = 10, Code = "T", Name = "Test", CreatedByUserId = 1,
                Versions = [new() { AssessmentFrameworkVersionId = 1, OrganisationId = 10, VersionNumber = 1, CreatedByUserId = 1 }] });
            db.TalentAssessments.Add(new() { AssessmentId = 1, AssessmentCycleId = 1, OrganisationId = 10, IndividualId = 200, JobId = 300,
                AssessmentFrameworkVersionId = 1, PerformanceScorePercent = 70, PotentialScorePercent = 70, PerformanceBand = TalentBands.Medium, PotentialBand = TalentBands.Medium, RecommendedBoxNumber = 5 });
            await db.SaveChangesAsync();
        }
        var proposed = await service.ProposeAsync(new() { AssessmentId = 1, Dimension = TalentDimensions.Potential, ProposedValue = 82, Reason = "Validated stretch-assignment evidence" });
        Assert.True(proposed.Success); Assert.True((await service.DecideAsync(new() { AdjustmentId = proposed.Id!.Value, Approve = true, Comment = "Evidence confirmed" })).Success);
        await using var verify = factory.CreateDbContext(); var assessment = await verify.TalentAssessments.SingleAsync(); var adjustment = await verify.TalentCalibrationAdjustments.SingleAsync();
        Assert.Equal(70, adjustment.OriginalValue); Assert.Equal(82, assessment.PotentialScorePercent); Assert.Equal(TalentBands.High, assessment.PotentialBand);
        Assert.True((await verify.TalentScoreSnapshots.SingleAsync()).IsCalibrated);
    }

    [Fact]
    public async Task Succession_plan_retains_candidate_readiness_history()
    {
        var (service, factory, _) = Create();
        await using (var db = factory.CreateDbContext()) { db.Positions.Add(new Position { PositionId = 50, OrganisationId = 10, Name = "Chief Operations Officer", IsActive = true }); db.Individuals.Add(new Individual { BusinessEntityId = 400, FirstNameEnglish = "Amina", LastNameEnglish = "Ali" }); await db.SaveChangesAsync(); }
        var critical = await service.SaveCriticalPositionAsync(new() { PositionId = 50, RiskLevel = "Critical", Rationale = "Single incumbent dependency" });
        Assert.True(critical.Success); Assert.True((await service.SaveCandidateAsync(new() { CriticalPositionId = critical.Id!.Value, IndividualId = 400,
            ReadinessStatus = TalentReadinessStatuses.ReadyWithinOneYear, CompetencyMatchPercent = 85, QualificationMatchPercent = 90, Rationale = "Strong assessed readiness" })).Success);
        var rows = await ((ITalentSuccessionService)service).ListAsync(); Assert.Single(rows); Assert.Single(rows[0].Candidates);
        await using var verify = factory.CreateDbContext(); Assert.Single(await verify.TalentReadinessAssessments.ToListAsync());
    }
}
