using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRM.TalentManagement.Infrastructure.Persistence;

/// <summary>EF mapping for all TL_ tables. Applied by HrmTeContext; keeps the module self-contained for future extraction.</summary>
public static class TalentModelConfiguration
{
    private const string Valid = "[IsValid] = 1";

    private static void Audit<T>(EntityTypeBuilder<T> b) where T : TalentAuditableEntity
    {
        b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
    }

    public static void Apply(ModelBuilder m)
    {
        m.Entity<TalentAssessmentFramework>(b =>
        {
            b.ToTable("TL_AssessmentFrameworks"); b.HasKey(x => x.AssessmentFrameworkId); Audit(b);
            b.Property(x => x.Code).HasMaxLength(60).IsRequired();
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000);
            b.Property(x => x.PresetKey).HasMaxLength(60);
            b.Property(x => x.ApplicableJobFamilyName).HasMaxLength(200);
            b.Property(x => x.ApplicableGradeCode).HasMaxLength(40);
            b.Property(x => x.ApplicableEmployeeCategory).HasMaxLength(100);
            b.HasIndex(x => new { x.OrganisationId, x.Code }).IsUnique().HasFilter(Valid);
            b.HasIndex(x => new { x.OrganisationId, x.IsActive });
            b.HasMany(x => x.Versions).WithOne(x => x.Framework).HasForeignKey(x => x.AssessmentFrameworkId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentAssessmentFrameworkVersion>(b =>
        {
            b.ToTable("TL_AssessmentFrameworkVersions"); b.HasKey(x => x.AssessmentFrameworkVersionId); Audit(b);
            b.Property(x => x.Status).HasMaxLength(20).IsRequired();
            b.Property(x => x.LowUpperThreshold).HasPrecision(5, 2);
            b.Property(x => x.HighLowerThreshold).HasPrecision(5, 2);
            b.Property(x => x.ExtremeLowRatingThreshold).HasPrecision(4, 2);
            b.Property(x => x.ExtremeHighRatingThreshold).HasPrecision(4, 2);
            b.Property(x => x.VersionNotes).HasMaxLength(1000);
            b.HasIndex(x => new { x.AssessmentFrameworkId, x.VersionNumber }).IsUnique();
            b.HasIndex(x => x.OrganisationId);
            b.HasMany(x => x.Criteria).WithOne(x => x.FrameworkVersion).HasForeignKey(x => x.AssessmentFrameworkVersionId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.CriterionWeights).WithOne(x => x.FrameworkVersion).HasForeignKey(x => x.AssessmentFrameworkVersionId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.RatingScales).WithOne(x => x.FrameworkVersion).HasForeignKey(x => x.AssessmentFrameworkVersionId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.SourceWeights).WithOne(x => x.FrameworkVersion).HasForeignKey(x => x.AssessmentFrameworkVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentAssessmentCriterion>(b =>
        {
            b.ToTable("TL_AssessmentCriteria"); b.HasKey(x => x.AssessmentCriterionId); Audit(b);
            b.Property(x => x.Code).HasMaxLength(60).IsRequired();
            b.Property(x => x.Dimension).HasMaxLength(20).IsRequired();
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            b.HasIndex(x => new { x.AssessmentFrameworkVersionId, x.Code }).IsUnique();
            b.HasMany(x => x.RatingDescriptions).WithOne(x => x.Criterion).HasForeignKey(x => x.AssessmentCriterionId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentAssessmentCriterionWeight>(b =>
        {
            b.ToTable("TL_AssessmentCriterionWeights"); b.HasKey(x => x.AssessmentCriterionWeightId); Audit(b);
            b.Property(x => x.Dimension).HasMaxLength(20).IsRequired();
            b.Property(x => x.WeightPercent).HasPrecision(5, 2);
            b.HasIndex(x => new { x.AssessmentFrameworkVersionId, x.AssessmentCriterionId }).IsUnique();
            b.HasOne(x => x.Criterion).WithMany().HasForeignKey(x => x.AssessmentCriterionId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentAssessmentRatingScale>(b =>
        {
            b.ToTable("TL_AssessmentRatingScales"); b.HasKey(x => x.AssessmentRatingScaleId); Audit(b);
            b.Property(x => x.Label).HasMaxLength(120).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            b.HasIndex(x => new { x.AssessmentFrameworkVersionId, x.RatingValue }).IsUnique();
        });
        m.Entity<TalentAssessmentRatingDescription>(b =>
        {
            b.ToTable("TL_AssessmentRatingDescriptions"); b.HasKey(x => x.AssessmentRatingDescriptionId); Audit(b);
            b.Property(x => x.BehavioralAnchor).HasMaxLength(1000).IsRequired();
            b.HasIndex(x => new { x.AssessmentCriterionId, x.RatingValue }).IsUnique();
        });
        m.Entity<TalentAssessmentSourceWeight>(b =>
        {
            b.ToTable("TL_AssessmentSourceWeights"); b.HasKey(x => x.AssessmentSourceWeightId); Audit(b);
            b.Property(x => x.SourceType).HasMaxLength(40).IsRequired();
            b.Property(x => x.PerformanceWeightPercent).HasPrecision(5, 2);
            b.Property(x => x.PotentialWeightPercent).HasPrecision(5, 2);
            b.HasIndex(x => new { x.AssessmentFrameworkVersionId, x.SourceType }).IsUnique();
        });
        m.Entity<TalentMatrixConfiguration>(b =>
        {
            b.ToTable("TL_MatrixConfigurations"); b.HasKey(x => x.MatrixConfigurationId); Audit(b);
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.PerformanceLowUpperThreshold).HasPrecision(5, 2);
            b.Property(x => x.PerformanceHighLowerThreshold).HasPrecision(5, 2);
            b.Property(x => x.PotentialLowUpperThreshold).HasPrecision(5, 2);
            b.Property(x => x.PotentialHighLowerThreshold).HasPrecision(5, 2);
            b.HasIndex(x => new { x.OrganisationId, x.VersionNumber }).IsUnique();
            b.HasMany(x => x.Categories).WithOne(x => x.MatrixConfiguration).HasForeignKey(x => x.MatrixConfigurationId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentMatrixCategory>(b =>
        {
            b.ToTable("TL_MatrixCategories"); b.HasKey(x => x.MatrixCategoryId); Audit(b);
            b.Property(x => x.Code).HasMaxLength(20).IsRequired();
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.PerformanceBand).HasMaxLength(20).IsRequired();
            b.Property(x => x.PotentialBand).HasMaxLength(20).IsRequired();
            b.Property(x => x.ColorHex).HasMaxLength(9).IsRequired();
            b.Property(x => x.BadgeClass).HasMaxLength(200);
            b.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            b.HasIndex(x => new { x.MatrixConfigurationId, x.BoxNumber }).IsUnique();
        });
        m.Entity<TalentAssessmentCycle>(b =>
        {
            b.ToTable("TL_AssessmentCycles"); b.HasKey(x => x.AssessmentCycleId); Audit(b);
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.AssessmentType).HasMaxLength(40).IsRequired();
            b.Property(x => x.Status).HasMaxLength(30).IsRequired();
            b.Property(x => x.CancellationReason).HasMaxLength(500);
            b.HasIndex(x => new { x.OrganisationId, x.Status });
            b.HasIndex(x => new { x.OrganisationId, x.Name }).IsUnique().HasFilter(Valid);
            b.HasMany(x => x.Employees).WithOne(x => x.Cycle).HasForeignKey(x => x.AssessmentCycleId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentAssessmentCycleEmployee>(b =>
        {
            b.ToTable("TL_AssessmentCycleEmployees"); b.HasKey(x => x.CycleEmployeeId); Audit(b);
            b.Property(x => x.IneligibleReason).HasMaxLength(500);
            b.HasIndex(x => new { x.AssessmentCycleId, x.IndividualId, x.JobId }).IsUnique().HasFilter(Valid);
            b.HasIndex(x => new { x.OrganisationId, x.IndividualId });
        });
        m.Entity<TalentAssessment>(b =>
        {
            b.ToTable("TL_Assessments"); b.HasKey(x => x.AssessmentId); Audit(b);
            b.Property(x => x.Status).HasMaxLength(30).IsRequired();
            b.Property(x => x.PerformanceScorePercent).HasPrecision(9, 6);
            b.Property(x => x.PotentialScorePercent).HasPrecision(9, 6);
            b.Property(x => x.PerformanceBand).HasMaxLength(20);
            b.Property(x => x.PotentialBand).HasMaxLength(20);
            b.Property(x => x.CompletenessPercent).HasPrecision(6, 3);
            b.Property(x => x.EvidenceCoveragePercent).HasPrecision(6, 3);
            b.Property(x => x.CareerAspiration).HasMaxLength(2000);
            b.Property(x => x.CareerPathway).HasMaxLength(40);
            b.Property(x => x.EmployeeAcknowledgementComment).HasMaxLength(1000);
            b.HasIndex(x => new { x.AssessmentCycleId, x.IndividualId, x.JobId }).IsUnique().HasFilter(Valid);
            b.HasIndex(x => new { x.OrganisationId, x.Status });
            b.HasIndex(x => new { x.OrganisationId, x.OrganisationStructureId });
            b.HasIndex(x => new { x.OrganisationId, x.PerformanceScorePercent, x.PotentialScorePercent });
            b.HasIndex(x => new { x.OrganisationId, x.IndividualId });
            b.HasIndex(x => new { x.OrganisationId, x.RecommendedBoxNumber });
            b.HasMany(x => x.Evaluators).WithOne(x => x.Assessment).HasForeignKey(x => x.AssessmentId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Ratings).WithOne(x => x.Assessment).HasForeignKey(x => x.AssessmentId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Evidence).WithOne(x => x.Assessment).HasForeignKey(x => x.AssessmentId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentAssessmentEvaluator>(b =>
        {
            b.ToTable("TL_AssessmentEvaluators"); b.HasKey(x => x.AssessmentEvaluatorId); Audit(b);
            b.Property(x => x.SourceType).HasMaxLength(40).IsRequired();
            b.Property(x => x.Status).HasMaxLength(20).IsRequired();
            b.Property(x => x.OverallComment).HasMaxLength(4000);
            b.HasIndex(x => new { x.AssessmentId, x.EvaluatorIndividualId, x.SourceType }).IsUnique().HasFilter(Valid);
            b.HasIndex(x => new { x.OrganisationId, x.EvaluatorIndividualId, x.Status });
        });
        m.Entity<TalentAssessmentRating>(b =>
        {
            b.ToTable("TL_AssessmentRatings"); b.HasKey(x => x.AssessmentRatingId); Audit(b);
            b.Property(x => x.SourceType).HasMaxLength(40).IsRequired();
            b.Property(x => x.RatingState).HasMaxLength(30).IsRequired();
            b.Property(x => x.RatingValue).HasPrecision(6, 3);
            b.Property(x => x.Comment).HasMaxLength(2000);
            b.Property(x => x.EvidenceReference).HasMaxLength(500);
            b.HasIndex(x => new { x.AssessmentEvaluatorId, x.AssessmentCriterionId }).IsUnique().HasFilter(Valid);
            b.HasIndex(x => x.AssessmentId);
        });
        m.Entity<TalentAssessmentEvidence>(b =>
        {
            b.ToTable("TL_AssessmentEvidence"); b.HasKey(x => x.AssessmentEvidenceId); Audit(b);
            b.Property(x => x.SourceModule).HasMaxLength(40).IsRequired();
            b.Property(x => x.SourceReference).HasMaxLength(200).IsRequired();
            b.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
            b.Property(x => x.SuggestedRatingValue).HasPrecision(6, 3);
            b.Property(x => x.ContextNote).HasMaxLength(500);
            b.HasIndex(x => new { x.AssessmentId, x.SourceModule, x.SourceReference }).IsUnique().HasFilter(Valid);
        });
        m.Entity<TalentAssessmentScoreSnapshot>(b =>
        {
            b.ToTable("TL_AssessmentScoreSnapshots"); b.HasKey(x => x.ScoreSnapshotId);
            b.Property(x => x.PerformanceScorePercent).HasPrecision(9, 6);
            b.Property(x => x.PotentialScorePercent).HasPrecision(9, 6);
            b.Property(x => x.PerformanceBand).HasMaxLength(20).IsRequired();
            b.Property(x => x.PotentialBand).HasMaxLength(20).IsRequired();
            b.Property(x => x.CompletenessPercent).HasPrecision(6, 3);
            b.Property(x => x.EvidenceCoveragePercent).HasPrecision(6, 3);
            b.HasIndex(x => new { x.AssessmentId, x.CalculatedAtUtc });
            b.HasIndex(x => x.OrganisationId);
        });
        m.Entity<TalentMatrixPlacement>(b =>
        {
            b.ToTable("TL_MatrixPlacements"); b.HasKey(x => x.MatrixPlacementId); Audit(b);
            b.Property(x => x.PerformanceBand).HasMaxLength(20).IsRequired();
            b.Property(x => x.PotentialBand).HasMaxLength(20).IsRequired();
            b.Property(x => x.PerformanceScorePercent).HasPrecision(9, 6);
            b.Property(x => x.PotentialScorePercent).HasPrecision(9, 6);
            b.HasIndex(x => new { x.AssessmentCycleId, x.IndividualId, x.JobId }).IsUnique().HasFilter("[IsValid] = 1 AND [IsActive] = 1");
            b.HasIndex(x => new { x.OrganisationId, x.AssessmentCycleId, x.BoxNumber });
            b.HasIndex(x => new { x.OrganisationId, x.OrganisationStructureId });
            b.HasIndex(x => new { x.OrganisationId, x.IndividualId });
        });
        m.Entity<TalentCalibrationSession>(b =>
        {
            b.ToTable("TL_CalibrationSessions"); b.HasKey(x => x.CalibrationSessionId); Audit(b);
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Status).HasMaxLength(20).IsRequired();
            b.HasIndex(x => new { x.OrganisationId, x.AssessmentCycleId });
            b.HasMany(x => x.Participants).WithOne(x => x.Session).HasForeignKey(x => x.CalibrationSessionId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Adjustments).WithOne(x => x.Session).HasForeignKey(x => x.CalibrationSessionId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentCalibrationParticipant>(b =>
        {
            b.ToTable("TL_CalibrationParticipants"); b.HasKey(x => x.CalibrationParticipantId); Audit(b);
            b.Property(x => x.Role).HasMaxLength(20).IsRequired();
            b.HasIndex(x => new { x.CalibrationSessionId, x.ParticipantIndividualId }).IsUnique().HasFilter(Valid);
        });
        m.Entity<TalentCalibrationAdjustment>(b =>
        {
            b.ToTable("TL_CalibrationAdjustments"); b.HasKey(x => x.CalibrationAdjustmentId); Audit(b);
            b.Property(x => x.Dimension).HasMaxLength(20).IsRequired();
            b.Property(x => x.SourceType).HasMaxLength(40);
            b.Property(x => x.OriginalValue).HasPrecision(9, 6);
            b.Property(x => x.ProposedValue).HasPrecision(9, 6);
            b.Property(x => x.Reason).HasMaxLength(2000).IsRequired();
            b.Property(x => x.EvidenceReference).HasMaxLength(1000).IsRequired(false);
            b.Property(x => x.ApprovalStatus).HasMaxLength(20).IsRequired();
            b.HasIndex(x => new { x.AssessmentId, x.ApprovalStatus });
        });
        m.Entity<TalentCalibrationApproval>(b =>
        {
            b.ToTable("TL_CalibrationApprovals"); b.HasKey(x => x.CalibrationApprovalId);
            b.Property(x => x.Decision).HasMaxLength(20).IsRequired();
            b.Property(x => x.Comment).HasMaxLength(1000);
            b.HasIndex(x => x.CalibrationAdjustmentId);
        });
        m.Entity<TalentDevelopmentPlan>(b =>
        {
            b.ToTable("TL_DevelopmentPlans"); b.HasKey(x => x.DevelopmentPlanId); Audit(b);
            b.Property(x => x.Status).HasMaxLength(20).IsRequired();
            b.Property(x => x.CareerPathway).HasMaxLength(40);
            b.Property(x => x.ProgressPercent).HasPrecision(5, 2);
            b.HasIndex(x => new { x.OrganisationId, x.IndividualId, x.Status });
            b.HasIndex(x => x.AssessmentId);
            b.HasMany(x => x.Objectives).WithOne(x => x.Plan).HasForeignKey(x => x.DevelopmentPlanId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Reviews).WithOne(x => x.Plan).HasForeignKey(x => x.DevelopmentPlanId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentDevelopmentObjective>(b =>
        {
            b.ToTable("TL_DevelopmentObjectives"); b.HasKey(x => x.DevelopmentObjectiveId); Audit(b);
            b.Property(x => x.Objective).HasMaxLength(1000).IsRequired();
            b.Property(x => x.RequiredCompetency).HasMaxLength(300);
            b.Property(x => x.SuccessCriteria).HasMaxLength(1000);
            b.Property(x => x.ProgressPercent).HasPrecision(5, 2);
            b.Property(x => x.Status).HasMaxLength(20).IsRequired();
            b.HasMany(x => x.Actions).WithOne(x => x.Objective).HasForeignKey(x => x.DevelopmentObjectiveId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentDevelopmentAction>(b =>
        {
            b.ToTable("TL_DevelopmentActions"); b.HasKey(x => x.DevelopmentActionId); Audit(b);
            b.Property(x => x.Action).HasMaxLength(1000).IsRequired();
            b.Property(x => x.ActionType).HasMaxLength(30).IsRequired();
            b.Property(x => x.ProgressPercent).HasPrecision(5, 2);
            b.Property(x => x.CompletionEvidence).HasMaxLength(1000);
            b.Property(x => x.Status).HasMaxLength(20).IsRequired();
        });
        m.Entity<TalentDevelopmentReview>(b =>
        {
            b.ToTable("TL_DevelopmentReviews"); b.HasKey(x => x.DevelopmentReviewId); Audit(b);
            b.Property(x => x.ProgressPercent).HasPrecision(5, 2);
            b.Property(x => x.Comments).HasMaxLength(2000);
        });
        m.Entity<TalentCriticalPosition>(b =>
        {
            b.ToTable("TL_CriticalPositions"); b.HasKey(x => x.CriticalPositionId); Audit(b);
            b.Property(x => x.RiskLevel).HasMaxLength(20).IsRequired();
            b.Property(x => x.Rationale).HasMaxLength(1000);
            b.HasIndex(x => new { x.OrganisationId, x.PositionId }).IsUnique().HasFilter(Valid);
            b.HasMany(x => x.Plans).WithOne(x => x.CriticalPosition).HasForeignKey(x => x.CriticalPositionId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentSuccessionPlan>(b =>
        {
            b.ToTable("TL_SuccessionPlans"); b.HasKey(x => x.SuccessionPlanId); Audit(b);
            b.Property(x => x.Status).HasMaxLength(20).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(2000);
            b.HasIndex(x => new { x.OrganisationId, x.CriticalPositionId });
            b.HasMany(x => x.Candidates).WithOne(x => x.Plan).HasForeignKey(x => x.SuccessionPlanId).OnDelete(DeleteBehavior.Restrict);
        });
        m.Entity<TalentSuccessionCandidate>(b =>
        {
            b.ToTable("TL_SuccessionCandidates"); b.HasKey(x => x.SuccessionCandidateId); Audit(b);
            b.Property(x => x.ReadinessStatus).HasMaxLength(30).IsRequired();
            b.Property(x => x.CompetencyMatchPercent).HasPrecision(5, 2);
            b.Property(x => x.QualificationMatchPercent).HasPrecision(5, 2);
            b.Property(x => x.DevelopmentRequirements).HasMaxLength(2000);
            b.HasIndex(x => new { x.SuccessionPlanId, x.IndividualId }).IsUnique().HasFilter(Valid);
        });
        m.Entity<TalentSuccessionReadinessAssessment>(b =>
        {
            b.ToTable("TL_SuccessionReadinessAssessments"); b.HasKey(x => x.ReadinessAssessmentId);
            b.Property(x => x.ReadinessStatus).HasMaxLength(30).IsRequired();
            b.Property(x => x.Rationale).HasMaxLength(2000);
            b.HasIndex(x => x.SuccessionCandidateId);
        });
    }
}
