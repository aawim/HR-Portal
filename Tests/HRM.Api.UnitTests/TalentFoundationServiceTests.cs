using HRM.Models;
using HRM.Services;
using HRM.TalentManagement.Application.Contracts;
using HRM.TalentManagement.Application.Scoring;
using HRM.TalentManagement.Domain.Constants;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HRM.Api.UnitTests;

public sealed class TalentFoundationServiceTests
{
    private static (TalentFoundationService Service, QueryFactory Factory) CreateService()
    {
        var factory = new QueryFactory(ignoreTransactions: true);
        var access = new FakeAccess();
        access.Actor!.IsHRManager = true;
        return (new TalentFoundationService(factory, access), factory);
    }

    [Fact]
    public async Task Default_setup_creates_versioned_framework_criteria_sources_and_nine_box_matrix()
    {
        var (service, factory) = CreateService();

        await service.EnsureDefaultFrameworkAsync();

        await using var db = factory.CreateDbContext();
        Assert.Single(await db.TalentFrameworks.ToListAsync());
        Assert.Single(await db.TalentFrameworkVersions.ToListAsync());
        Assert.Equal(TalentDefaults.DefaultPerformanceCriteria.Count + TalentDefaults.DefaultPotentialCriteria.Count,
            await db.TalentCriteria.CountAsync());
        Assert.Equal(TalentDefaults.DefaultSourceWeights.Count, await db.TalentSourceWeights.CountAsync());
        Assert.Equal(9, await db.TalentMatrixCategories.CountAsync());
    }

    [Fact]
    public async Task Publishing_cycle_snapshots_framework_and_enrols_period_active_jobs()
    {
        var (service, factory) = CreateService();
        await using (var db = factory.CreateDbContext())
        {
            db.Jobs.Add(new Job
            {
                JobId = 200,
                IndividualID = 300,
                OrganisationID = 10,
                OrganisationStructureId = 20,
                JobTypeId = 30,
                JoinedDate = new DateTime(2026, 1, 1)
            });
            await db.SaveChangesAsync();
        }

        var saved = await service.SaveAsync(new SaveTalentCycleRequest
        {
            Name = "2026 Annual Talent Review",
            AssessmentType = "Annual",
            PeriodStart = new DateTime(2026, 1, 1),
            PeriodEnd = new DateTime(2026, 12, 31),
            SubmissionDeadline = new DateTime(2027, 1, 31)
        });

        Assert.True(saved.Success);
        var published = await service.PublishAsync(saved.Id!.Value);

        Assert.True(published.Success);
        await using var verify = factory.CreateDbContext();
        var cycle = await verify.TalentCycles.SingleAsync();
        Assert.Equal(TalentCycleStatuses.Published, cycle.Status);
        Assert.NotNull(cycle.SnapshotJson);
        Assert.Single(await verify.TalentCycleEmployees.ToListAsync());
        Assert.Single(await verify.TalentAssessments.ToListAsync());
        var evaluator = Assert.Single(await verify.TalentEvaluators.ToListAsync());
        Assert.Equal(TalentEvaluatorSources.SelfAssessment, evaluator.SourceType);
        Assert.Equal(300, evaluator.EvaluatorIndividualId);
    }

    [Fact]
    public async Task Assigned_supervisor_can_submit_complete_ratings_and_generate_score_snapshot()
    {
        var factory = new QueryFactory(ignoreTransactions: true);
        var access = new FakeAccess();
        access.Actor!.IsHRManager = true;
        var foundation = new TalentFoundationService(factory, access);
        await using (var db = factory.CreateDbContext())
        {
            db.Jobs.Add(new Job { JobId = 210, IndividualID = 310, OrganisationID = 10, OrganisationStructureId = 20,
                JobTypeId = 30, JoinedDate = new DateTime(2026, 1, 1) });
            db.OrganisationStructureSupervisors.Add(new OrganisationStructureSupervisor
            {
                OrganisationStructureSupervisorId = 1, OrganisationStructureId = 20, SupervisorStaffId = 100,
                IsActive = true, IsValid = true
            });
            await db.SaveChangesAsync();
        }
        var saved = await foundation.SaveAsync(new SaveTalentCycleRequest { Name = "Supervisor Rating Test", AssessmentType = "Annual",
            PeriodStart = new DateTime(2026, 1, 1), PeriodEnd = new DateTime(2026, 12, 31), SubmissionDeadline = new DateTime(2027, 1, 31) });
        Assert.True((await foundation.PublishAsync(saved.Id!.Value)).Success);

        int assessmentId, concurrency;
        List<int> criteria;
        await using (var db = factory.CreateDbContext())
        {
            var assessment = await db.TalentAssessments.SingleAsync();
            assessmentId = assessment.AssessmentId; concurrency = assessment.ConcurrencyVersion;
            criteria = await db.TalentCriteria.Select(x => x.AssessmentCriterionId).ToListAsync();
        }
        var service = new TalentAssessmentService(factory, access, new TalentScoringService());
        var result = await service.SaveRatingsAsync(new SaveTalentRatingsRequest
        {
            AssessmentId = assessmentId,
            SourceType = TalentEvaluatorSources.DirectSupervisor,
            ConcurrencyVersion = concurrency,
            Submit = true,
            Ratings = criteria.Select(x => new TalentRatingDto(x, TalentEvaluatorSources.DirectSupervisor, TalentRatingStates.Rated, 4m, "Observed consistently.", "test-evidence")).ToList()
        });

        Assert.True(result.Success);
        await using var verify = factory.CreateDbContext();
        var scored = await verify.TalentAssessments.SingleAsync();
        Assert.Equal(80m, scored.PerformanceScorePercent);
        Assert.Equal(80m, scored.PotentialScorePercent);
        Assert.Equal(9, scored.RecommendedBoxNumber);
        Assert.Equal(TalentAssessmentStatuses.Submitted, scored.Status);
        Assert.Single(await verify.TalentScoreSnapshots.ToListAsync());

        access.Actor.IsHRManager = false;
        access.Permissions.Add(TalentPermissions.View);
        access.Actor.IndividualId = 999;
        Assert.Empty((await service.ListAsync(new TalentAssessmentFilter())).Items);
        access.Actor.IndividualId = 100;
        Assert.Single((await service.ListAsync(new TalentAssessmentFilter { MineAsEvaluator = true })).Items);
    }
}
