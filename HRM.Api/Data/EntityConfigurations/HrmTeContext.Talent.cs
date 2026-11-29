using HRM.TalentManagement.Domain.Entities;
using HRM.TalentManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HRM.Models;

public partial class HrmTeContext
{
    public DbSet<TalentAssessmentFramework> TalentFrameworks => Set<TalentAssessmentFramework>();
    public DbSet<TalentAssessmentFrameworkVersion> TalentFrameworkVersions => Set<TalentAssessmentFrameworkVersion>();
    public DbSet<TalentAssessmentCriterion> TalentCriteria => Set<TalentAssessmentCriterion>();
    public DbSet<TalentAssessmentCriterionWeight> TalentCriterionWeights => Set<TalentAssessmentCriterionWeight>();
    public DbSet<TalentAssessmentRatingScale> TalentRatingScales => Set<TalentAssessmentRatingScale>();
    public DbSet<TalentAssessmentRatingDescription> TalentRatingDescriptions => Set<TalentAssessmentRatingDescription>();
    public DbSet<TalentAssessmentSourceWeight> TalentSourceWeights => Set<TalentAssessmentSourceWeight>();
    public DbSet<TalentMatrixConfiguration> TalentMatrixConfigurations => Set<TalentMatrixConfiguration>();
    public DbSet<TalentMatrixCategory> TalentMatrixCategories => Set<TalentMatrixCategory>();
    public DbSet<TalentAssessmentCycle> TalentCycles => Set<TalentAssessmentCycle>();
    public DbSet<TalentAssessmentCycleEmployee> TalentCycleEmployees => Set<TalentAssessmentCycleEmployee>();
    public DbSet<TalentAssessment> TalentAssessments => Set<TalentAssessment>();
    public DbSet<TalentAssessmentEvaluator> TalentEvaluators => Set<TalentAssessmentEvaluator>();
    public DbSet<TalentAssessmentRating> TalentRatings => Set<TalentAssessmentRating>();
    public DbSet<TalentAssessmentEvidence> TalentEvidence => Set<TalentAssessmentEvidence>();
    public DbSet<TalentAssessmentScoreSnapshot> TalentScoreSnapshots => Set<TalentAssessmentScoreSnapshot>();
    public DbSet<TalentMatrixPlacement> TalentPlacements => Set<TalentMatrixPlacement>();
    public DbSet<TalentCalibrationSession> TalentCalibrationSessions => Set<TalentCalibrationSession>();
    public DbSet<TalentCalibrationParticipant> TalentCalibrationParticipants => Set<TalentCalibrationParticipant>();
    public DbSet<TalentCalibrationAdjustment> TalentCalibrationAdjustments => Set<TalentCalibrationAdjustment>();
    public DbSet<TalentCalibrationApproval> TalentCalibrationApprovals => Set<TalentCalibrationApproval>();
    public DbSet<TalentDevelopmentPlan> TalentDevelopmentPlans => Set<TalentDevelopmentPlan>();
    public DbSet<TalentDevelopmentObjective> TalentDevelopmentObjectives => Set<TalentDevelopmentObjective>();
    public DbSet<TalentDevelopmentAction> TalentDevelopmentActions => Set<TalentDevelopmentAction>();
    public DbSet<TalentDevelopmentReview> TalentDevelopmentReviews => Set<TalentDevelopmentReview>();
    public DbSet<TalentCriticalPosition> TalentCriticalPositions => Set<TalentCriticalPosition>();
    public DbSet<TalentSuccessionPlan> TalentSuccessionPlans => Set<TalentSuccessionPlan>();
    public DbSet<TalentSuccessionCandidate> TalentSuccessionCandidates => Set<TalentSuccessionCandidate>();
    public DbSet<TalentSuccessionReadinessAssessment> TalentReadinessAssessments => Set<TalentSuccessionReadinessAssessment>();
}

public static class HrmTeContextTalentExtensions
{
    public static void ApplyTalentModel(this ModelBuilder modelBuilder) => TalentModelConfiguration.Apply(modelBuilder);
}
