-- =============================================================================
-- Talent & Performance Management (TL_ prefix). Idempotent, non-destructive.
-- Generated from the EF model (HRM.TalentManagement.Infrastructure) + permission seed.
-- =============================================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF OBJECT_ID(N'dbo.TL_AssessmentCycles', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentCycles] (
    [AssessmentCycleId] int NOT NULL IDENTITY,
    [OrganisationId] int NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [AssessmentType] nvarchar(40) NOT NULL,
    [PeriodStart] datetime2 NOT NULL,
    [PeriodEnd] datetime2 NOT NULL,
    [SubmissionDeadline] datetime2 NOT NULL,
    [CalibrationDeadline] datetime2 NULL,
    [ApprovalDeadline] datetime2 NULL,
    [DefaultAssessmentFrameworkId] int NULL,
    [DefaultAssessmentFrameworkVersionId] int NULL,
    [MatrixConfigurationId] int NULL,
    [ApprovalWorkflowRequestId] int NULL,
    [Status] nvarchar(30) NOT NULL,
    [EligibilityFilterJson] nvarchar(max) NULL,
    [SnapshotJson] nvarchar(max) NULL,
    [PublishedAtUtc] datetime2 NULL,
    [FinalisedAtUtc] datetime2 NULL,
    [CancellationReason] nvarchar(500) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentCycles] PRIMARY KEY ([AssessmentCycleId])
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentFrameworks', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentFrameworks] (
    [AssessmentFrameworkId] int NOT NULL IDENTITY,
    [OrganisationId] int NOT NULL,
    [Code] nvarchar(60) NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [PresetKey] nvarchar(60) NULL,
    [IsDefaultForOrganisation] bit NOT NULL,
    [IsActive] bit NOT NULL,
    [ApplicableJobFamilyId] int NULL,
    [ApplicableJobFamilyName] nvarchar(200) NULL,
    [ApplicableGradeCode] nvarchar(40) NULL,
    [ApplicableSkillLevel] tinyint NULL,
    [ApplicableOrganisationStructureId] int NULL,
    [ApplicableEmployeeCategory] nvarchar(100) NULL,
    [ApplicableJobTypeId] int NULL,
    [ApplicablePositionClassificationId] int NULL,
    [EffectiveFrom] datetime2 NOT NULL,
    [EffectiveTo] datetime2 NULL,
    [ActiveVersionNumber] int NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentFrameworks] PRIMARY KEY ([AssessmentFrameworkId])
);
END;

IF OBJECT_ID(N'dbo.TL_Assessments', N'U') IS NULL
BEGIN
CREATE TABLE [TL_Assessments] (
    [AssessmentId] int NOT NULL IDENTITY,
    [AssessmentCycleId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [IndividualId] int NOT NULL,
    [JobId] int NOT NULL,
    [OrganisationStructureId] int NULL,
    [AssessmentFrameworkVersionId] int NOT NULL,
    [Status] nvarchar(30) NOT NULL,
    [PerformanceScorePercent] decimal(9,6) NULL,
    [PotentialScorePercent] decimal(9,6) NULL,
    [PerformanceBand] nvarchar(20) NULL,
    [PotentialBand] nvarchar(20) NULL,
    [CompletenessPercent] decimal(6,3) NOT NULL,
    [EvidenceCoveragePercent] decimal(6,3) NOT NULL,
    [RecommendedBoxNumber] int NULL,
    [CareerAspiration] nvarchar(2000) NULL,
    [CareerPathway] nvarchar(40) NULL,
    [EmployeeAcknowledgementComment] nvarchar(1000) NULL,
    [AcknowledgedAtUtc] datetime2 NULL,
    [FinalisedAtUtc] datetime2 NULL,
    [FinalisedByUserId] int NULL,
    [WorkflowRequestId] int NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_Assessments] PRIMARY KEY ([AssessmentId])
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentScoreSnapshots', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentScoreSnapshots] (
    [ScoreSnapshotId] bigint NOT NULL IDENTITY,
    [AssessmentId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [AssessmentFrameworkVersionId] int NOT NULL,
    [IsCalibrated] bit NOT NULL,
    [PerformanceScorePercent] decimal(9,6) NOT NULL,
    [PotentialScorePercent] decimal(9,6) NOT NULL,
    [PerformanceBand] nvarchar(20) NOT NULL,
    [PotentialBand] nvarchar(20) NOT NULL,
    [BoxNumber] int NULL,
    [CompletenessPercent] decimal(6,3) NOT NULL,
    [EvidenceCoveragePercent] decimal(6,3) NOT NULL,
    [ConfigurationJson] nvarchar(max) NOT NULL,
    [CriterionBreakdownJson] nvarchar(max) NOT NULL,
    [MissingItemsJson] nvarchar(max) NULL,
    [CalculatedAtUtc] datetime2 NOT NULL,
    [CalculatedByUserId] int NULL,
    CONSTRAINT [PK_TL_AssessmentScoreSnapshots] PRIMARY KEY ([ScoreSnapshotId])
);
END;

IF OBJECT_ID(N'dbo.TL_CalibrationApprovals', N'U') IS NULL
BEGIN
CREATE TABLE [TL_CalibrationApprovals] (
    [CalibrationApprovalId] int NOT NULL IDENTITY,
    [CalibrationAdjustmentId] int NOT NULL,
    [ApproverIndividualId] int NOT NULL,
    [Decision] nvarchar(20) NOT NULL,
    [Comment] nvarchar(1000) NULL,
    [DecidedAtUtc] datetime2 NOT NULL,
    CONSTRAINT [PK_TL_CalibrationApprovals] PRIMARY KEY ([CalibrationApprovalId])
);
END;

IF OBJECT_ID(N'dbo.TL_CalibrationSessions', N'U') IS NULL
BEGIN
CREATE TABLE [TL_CalibrationSessions] (
    [CalibrationSessionId] int NOT NULL IDENTITY,
    [AssessmentCycleId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [OrganisationStructureId] int NULL,
    [Name] nvarchar(200) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [ScheduledAtUtc] datetime2 NULL,
    [ClosedAtUtc] datetime2 NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_CalibrationSessions] PRIMARY KEY ([CalibrationSessionId])
);
END;

IF OBJECT_ID(N'dbo.TL_CriticalPositions', N'U') IS NULL
BEGIN
CREATE TABLE [TL_CriticalPositions] (
    [CriticalPositionId] int NOT NULL IDENTITY,
    [OrganisationId] int NOT NULL,
    [PositionId] int NOT NULL,
    [OrganisationStructureId] int NULL,
    [RiskLevel] nvarchar(20) NOT NULL,
    [Rationale] nvarchar(1000) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_CriticalPositions] PRIMARY KEY ([CriticalPositionId])
);
END;

IF OBJECT_ID(N'dbo.TL_DevelopmentPlans', N'U') IS NULL
BEGIN
CREATE TABLE [TL_DevelopmentPlans] (
    [DevelopmentPlanId] int NOT NULL IDENTITY,
    [OrganisationId] int NOT NULL,
    [IndividualId] int NOT NULL,
    [JobId] int NULL,
    [AssessmentId] int NULL,
    [BoxNumber] int NULL,
    [ResponsibleSupervisorIndividualId] int NULL,
    [MentorIndividualId] int NULL,
    [CareerPathway] nvarchar(40) NULL,
    [Status] nvarchar(20) NOT NULL,
    [StartDate] datetime2 NOT NULL,
    [TargetCompletionDate] datetime2 NULL,
    [NextReviewDate] datetime2 NULL,
    [ProgressPercent] decimal(5,2) NOT NULL,
    [IsAiAssisted] bit NOT NULL,
    [ApprovedByUserId] int NULL,
    [ApprovedAtUtc] datetime2 NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_DevelopmentPlans] PRIMARY KEY ([DevelopmentPlanId])
);
END;

IF OBJECT_ID(N'dbo.TL_MatrixConfigurations', N'U') IS NULL
BEGIN
CREATE TABLE [TL_MatrixConfigurations] (
    [MatrixConfigurationId] int NOT NULL IDENTITY,
    [OrganisationId] int NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [VersionNumber] int NOT NULL,
    [PerformanceLowUpperThreshold] decimal(5,2) NOT NULL,
    [PerformanceHighLowerThreshold] decimal(5,2) NOT NULL,
    [PotentialLowUpperThreshold] decimal(5,2) NOT NULL,
    [PotentialHighLowerThreshold] decimal(5,2) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_MatrixConfigurations] PRIMARY KEY ([MatrixConfigurationId])
);
END;

IF OBJECT_ID(N'dbo.TL_MatrixPlacements', N'U') IS NULL
BEGIN
CREATE TABLE [TL_MatrixPlacements] (
    [MatrixPlacementId] int NOT NULL IDENTITY,
    [AssessmentCycleId] int NOT NULL,
    [AssessmentId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [IndividualId] int NOT NULL,
    [JobId] int NOT NULL,
    [OrganisationStructureId] int NULL,
    [BoxNumber] int NOT NULL,
    [PerformanceBand] nvarchar(20) NOT NULL,
    [PotentialBand] nvarchar(20) NOT NULL,
    [PerformanceScorePercent] decimal(9,6) NOT NULL,
    [PotentialScorePercent] decimal(9,6) NOT NULL,
    [IsCalibrated] bit NOT NULL,
    [IsApproved] bit NOT NULL,
    [IsFinal] bit NOT NULL,
    [IsActive] bit NOT NULL,
    [PlacedAtUtc] datetime2 NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_MatrixPlacements] PRIMARY KEY ([MatrixPlacementId])
);
END;

IF OBJECT_ID(N'dbo.TL_SuccessionReadinessAssessments', N'U') IS NULL
BEGIN
CREATE TABLE [TL_SuccessionReadinessAssessments] (
    [ReadinessAssessmentId] int NOT NULL IDENTITY,
    [SuccessionCandidateId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [ReadinessStatus] nvarchar(30) NOT NULL,
    [AssessmentId] int NULL,
    [Rationale] nvarchar(2000) NULL,
    [AssessedByIndividualId] int NOT NULL,
    [AssessedAtUtc] datetime2 NOT NULL,
    CONSTRAINT [PK_TL_SuccessionReadinessAssessments] PRIMARY KEY ([ReadinessAssessmentId])
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentCycleEmployees', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentCycleEmployees] (
    [CycleEmployeeId] int NOT NULL IDENTITY,
    [AssessmentCycleId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [IndividualId] int NOT NULL,
    [JobId] int NOT NULL,
    [OrganisationStructureId] int NULL,
    [AssessmentFrameworkVersionId] int NOT NULL,
    [IsEligible] bit NOT NULL,
    [IneligibleReason] nvarchar(500) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentCycleEmployees] PRIMARY KEY ([CycleEmployeeId]),
    CONSTRAINT [FK_TL_AssessmentCycleEmployees_TL_AssessmentCycles_AssessmentCycleId] FOREIGN KEY ([AssessmentCycleId]) REFERENCES [TL_AssessmentCycles] ([AssessmentCycleId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentFrameworkVersions', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentFrameworkVersions] (
    [AssessmentFrameworkVersionId] int NOT NULL IDENTITY,
    [AssessmentFrameworkId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [VersionNumber] int NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [LowUpperThreshold] decimal(5,2) NOT NULL,
    [HighLowerThreshold] decimal(5,2) NOT NULL,
    [MaxRatingValue] int NOT NULL,
    [MinimumEvaluatorSources] int NOT NULL,
    [MinimumPeerRespondents] int NOT NULL,
    [ExtremeLowRatingThreshold] decimal(4,2) NOT NULL,
    [ExtremeHighRatingThreshold] decimal(4,2) NOT NULL,
    [RequireEvidenceForExtremeRatings] bit NOT NULL,
    [RequireCommentsForExtremeRatings] bit NOT NULL,
    [AllowNotApplicableReweighting] bit NOT NULL,
    [AllowMissingSourceReweighting] bit NOT NULL,
    [PublishedAtUtc] datetime2 NOT NULL,
    [VersionNotes] nvarchar(1000) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentFrameworkVersions] PRIMARY KEY ([AssessmentFrameworkVersionId]),
    CONSTRAINT [FK_TL_AssessmentFrameworkVersions_TL_AssessmentFrameworks_AssessmentFrameworkId] FOREIGN KEY ([AssessmentFrameworkId]) REFERENCES [TL_AssessmentFrameworks] ([AssessmentFrameworkId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentEvaluators', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentEvaluators] (
    [AssessmentEvaluatorId] int NOT NULL IDENTITY,
    [AssessmentId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [EvaluatorIndividualId] int NOT NULL,
    [SourceType] nvarchar(40) NOT NULL,
    [CompletesPerformance] bit NOT NULL,
    [CompletesPotential] bit NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [IsAnonymous] bit NOT NULL,
    [SubmittedAtUtc] datetime2 NULL,
    [OverallComment] nvarchar(4000) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentEvaluators] PRIMARY KEY ([AssessmentEvaluatorId]),
    CONSTRAINT [FK_TL_AssessmentEvaluators_TL_Assessments_AssessmentId] FOREIGN KEY ([AssessmentId]) REFERENCES [TL_Assessments] ([AssessmentId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentEvidence', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentEvidence] (
    [AssessmentEvidenceId] bigint NOT NULL IDENTITY,
    [AssessmentId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [AssessmentCriterionId] int NULL,
    [SourceModule] nvarchar(40) NOT NULL,
    [SourceReference] nvarchar(200) NOT NULL,
    [Summary] nvarchar(2000) NOT NULL,
    [SuggestedRatingValue] decimal(6,3) NULL,
    [IsSystemGenerated] bit NOT NULL,
    [IsContextAdjusted] bit NOT NULL,
    [ContextNote] nvarchar(500) NULL,
    [CollectedAtUtc] datetime2 NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentEvidence] PRIMARY KEY ([AssessmentEvidenceId]),
    CONSTRAINT [FK_TL_AssessmentEvidence_TL_Assessments_AssessmentId] FOREIGN KEY ([AssessmentId]) REFERENCES [TL_Assessments] ([AssessmentId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentRatings', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentRatings] (
    [AssessmentRatingId] bigint NOT NULL IDENTITY,
    [AssessmentId] int NOT NULL,
    [AssessmentEvaluatorId] int NOT NULL,
    [AssessmentCriterionId] int NOT NULL,
    [SourceType] nvarchar(40) NOT NULL,
    [RatingState] nvarchar(30) NOT NULL,
    [RatingValue] decimal(6,3) NULL,
    [Comment] nvarchar(2000) NULL,
    [EvidenceReference] nvarchar(500) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentRatings] PRIMARY KEY ([AssessmentRatingId]),
    CONSTRAINT [FK_TL_AssessmentRatings_TL_Assessments_AssessmentId] FOREIGN KEY ([AssessmentId]) REFERENCES [TL_Assessments] ([AssessmentId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_CalibrationAdjustments', N'U') IS NULL
BEGIN
CREATE TABLE [TL_CalibrationAdjustments] (
    [CalibrationAdjustmentId] int NOT NULL IDENTITY,
    [CalibrationSessionId] int NOT NULL,
    [AssessmentId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [AssessmentCriterionId] int NULL,
    [SourceType] nvarchar(40) NULL,
    [Dimension] nvarchar(20) NOT NULL,
    [OriginalValue] decimal(9,6) NOT NULL,
    [ProposedValue] decimal(9,6) NOT NULL,
    [Reason] nvarchar(2000) NOT NULL,
    [EvidenceReference] nvarchar(1000) NULL,
    [ProposedByIndividualId] int NOT NULL,
    [ProposedAtUtc] datetime2 NOT NULL,
    [ApprovalStatus] nvarchar(20) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_CalibrationAdjustments] PRIMARY KEY ([CalibrationAdjustmentId]),
    CONSTRAINT [FK_TL_CalibrationAdjustments_TL_CalibrationSessions_CalibrationSessionId] FOREIGN KEY ([CalibrationSessionId]) REFERENCES [TL_CalibrationSessions] ([CalibrationSessionId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_CalibrationParticipants', N'U') IS NULL
BEGIN
CREATE TABLE [TL_CalibrationParticipants] (
    [CalibrationParticipantId] int NOT NULL IDENTITY,
    [CalibrationSessionId] int NOT NULL,
    [ParticipantIndividualId] int NOT NULL,
    [Role] nvarchar(20) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_CalibrationParticipants] PRIMARY KEY ([CalibrationParticipantId]),
    CONSTRAINT [FK_TL_CalibrationParticipants_TL_CalibrationSessions_CalibrationSessionId] FOREIGN KEY ([CalibrationSessionId]) REFERENCES [TL_CalibrationSessions] ([CalibrationSessionId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_SuccessionPlans', N'U') IS NULL
BEGIN
CREATE TABLE [TL_SuccessionPlans] (
    [SuccessionPlanId] int NOT NULL IDENTITY,
    [CriticalPositionId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [CurrentHolderIndividualId] int NULL,
    [Status] nvarchar(20) NOT NULL,
    [Notes] nvarchar(2000) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_SuccessionPlans] PRIMARY KEY ([SuccessionPlanId]),
    CONSTRAINT [FK_TL_SuccessionPlans_TL_CriticalPositions_CriticalPositionId] FOREIGN KEY ([CriticalPositionId]) REFERENCES [TL_CriticalPositions] ([CriticalPositionId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_DevelopmentObjectives', N'U') IS NULL
BEGIN
CREATE TABLE [TL_DevelopmentObjectives] (
    [DevelopmentObjectiveId] int NOT NULL IDENTITY,
    [DevelopmentPlanId] int NOT NULL,
    [Objective] nvarchar(1000) NOT NULL,
    [RequiredCompetency] nvarchar(300) NULL,
    [SuccessCriteria] nvarchar(1000) NULL,
    [ProgressPercent] decimal(5,2) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_DevelopmentObjectives] PRIMARY KEY ([DevelopmentObjectiveId]),
    CONSTRAINT [FK_TL_DevelopmentObjectives_TL_DevelopmentPlans_DevelopmentPlanId] FOREIGN KEY ([DevelopmentPlanId]) REFERENCES [TL_DevelopmentPlans] ([DevelopmentPlanId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_DevelopmentReviews', N'U') IS NULL
BEGIN
CREATE TABLE [TL_DevelopmentReviews] (
    [DevelopmentReviewId] int NOT NULL IDENTITY,
    [DevelopmentPlanId] int NOT NULL,
    [ReviewerIndividualId] int NOT NULL,
    [ReviewDate] datetime2 NOT NULL,
    [ProgressPercent] decimal(5,2) NOT NULL,
    [Comments] nvarchar(2000) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_DevelopmentReviews] PRIMARY KEY ([DevelopmentReviewId]),
    CONSTRAINT [FK_TL_DevelopmentReviews_TL_DevelopmentPlans_DevelopmentPlanId] FOREIGN KEY ([DevelopmentPlanId]) REFERENCES [TL_DevelopmentPlans] ([DevelopmentPlanId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_MatrixCategories', N'U') IS NULL
BEGIN
CREATE TABLE [TL_MatrixCategories] (
    [MatrixCategoryId] int NOT NULL IDENTITY,
    [MatrixConfigurationId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [BoxNumber] int NOT NULL,
    [Code] nvarchar(20) NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [PerformanceBand] nvarchar(20) NOT NULL,
    [PotentialBand] nvarchar(20) NOT NULL,
    [ColorHex] nvarchar(9) NOT NULL,
    [BadgeClass] nvarchar(200) NOT NULL,
    [Description] nvarchar(1000) NOT NULL,
    [RecommendedActionsJson] nvarchar(max) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_MatrixCategories] PRIMARY KEY ([MatrixCategoryId]),
    CONSTRAINT [FK_TL_MatrixCategories_TL_MatrixConfigurations_MatrixConfigurationId] FOREIGN KEY ([MatrixConfigurationId]) REFERENCES [TL_MatrixConfigurations] ([MatrixConfigurationId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentCriteria', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentCriteria] (
    [AssessmentCriterionId] int NOT NULL IDENTITY,
    [AssessmentFrameworkVersionId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [Code] nvarchar(60) NOT NULL,
    [Dimension] nvarchar(20) NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(1000) NOT NULL,
    [IsMandatory] bit NOT NULL,
    [MandatoryEvidence] bit NOT NULL,
    [IsActive] bit NOT NULL,
    [SortOrder] int NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentCriteria] PRIMARY KEY ([AssessmentCriterionId]),
    CONSTRAINT [FK_TL_AssessmentCriteria_TL_AssessmentFrameworkVersions_AssessmentFrameworkVersionId] FOREIGN KEY ([AssessmentFrameworkVersionId]) REFERENCES [TL_AssessmentFrameworkVersions] ([AssessmentFrameworkVersionId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentRatingScales', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentRatingScales] (
    [AssessmentRatingScaleId] int NOT NULL IDENTITY,
    [AssessmentFrameworkVersionId] int NOT NULL,
    [RatingValue] int NOT NULL,
    [Label] nvarchar(120) NOT NULL,
    [Description] nvarchar(1000) NOT NULL,
    [RequiresJustification] bit NOT NULL,
    [RequiresEvidence] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentRatingScales] PRIMARY KEY ([AssessmentRatingScaleId]),
    CONSTRAINT [FK_TL_AssessmentRatingScales_TL_AssessmentFrameworkVersions_AssessmentFrameworkVersionId] FOREIGN KEY ([AssessmentFrameworkVersionId]) REFERENCES [TL_AssessmentFrameworkVersions] ([AssessmentFrameworkVersionId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentSourceWeights', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentSourceWeights] (
    [AssessmentSourceWeightId] int NOT NULL IDENTITY,
    [AssessmentFrameworkVersionId] int NOT NULL,
    [SourceType] nvarchar(40) NOT NULL,
    [PerformanceWeightPercent] decimal(5,2) NOT NULL,
    [PotentialWeightPercent] decimal(5,2) NOT NULL,
    [IncludeInNumericalScore] bit NOT NULL,
    [IsConfidentialSource] bit NOT NULL,
    [MinimumRespondentCount] int NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentSourceWeights] PRIMARY KEY ([AssessmentSourceWeightId]),
    CONSTRAINT [FK_TL_AssessmentSourceWeights_TL_AssessmentFrameworkVersions_AssessmentFrameworkVersionId] FOREIGN KEY ([AssessmentFrameworkVersionId]) REFERENCES [TL_AssessmentFrameworkVersions] ([AssessmentFrameworkVersionId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_SuccessionCandidates', N'U') IS NULL
BEGIN
CREATE TABLE [TL_SuccessionCandidates] (
    [SuccessionCandidateId] int NOT NULL IDENTITY,
    [SuccessionPlanId] int NOT NULL,
    [OrganisationId] int NOT NULL,
    [IndividualId] int NOT NULL,
    [ReadinessStatus] nvarchar(30) NOT NULL,
    [CompetencyMatchPercent] decimal(5,2) NULL,
    [QualificationMatchPercent] decimal(5,2) NULL,
    [DevelopmentRequirements] nvarchar(2000) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_SuccessionCandidates] PRIMARY KEY ([SuccessionCandidateId]),
    CONSTRAINT [FK_TL_SuccessionCandidates_TL_SuccessionPlans_SuccessionPlanId] FOREIGN KEY ([SuccessionPlanId]) REFERENCES [TL_SuccessionPlans] ([SuccessionPlanId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_DevelopmentActions', N'U') IS NULL
BEGIN
CREATE TABLE [TL_DevelopmentActions] (
    [DevelopmentActionId] int NOT NULL IDENTITY,
    [DevelopmentObjectiveId] int NOT NULL,
    [Action] nvarchar(1000) NOT NULL,
    [ActionType] nvarchar(30) NOT NULL,
    [LinkedProjectId] int NULL,
    [LinkedTaskId] int NULL,
    [StartDate] datetime2 NULL,
    [TargetDate] datetime2 NULL,
    [ProgressPercent] decimal(5,2) NOT NULL,
    [CompletionEvidence] nvarchar(1000) NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_DevelopmentActions] PRIMARY KEY ([DevelopmentActionId]),
    CONSTRAINT [FK_TL_DevelopmentActions_TL_DevelopmentObjectives_DevelopmentObjectiveId] FOREIGN KEY ([DevelopmentObjectiveId]) REFERENCES [TL_DevelopmentObjectives] ([DevelopmentObjectiveId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentCriterionWeights', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentCriterionWeights] (
    [AssessmentCriterionWeightId] int NOT NULL IDENTITY,
    [AssessmentFrameworkVersionId] int NOT NULL,
    [AssessmentCriterionId] int NOT NULL,
    [Dimension] nvarchar(20) NOT NULL,
    [WeightPercent] decimal(5,2) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentCriterionWeights] PRIMARY KEY ([AssessmentCriterionWeightId]),
    CONSTRAINT [FK_TL_AssessmentCriterionWeights_TL_AssessmentCriteria_AssessmentCriterionId] FOREIGN KEY ([AssessmentCriterionId]) REFERENCES [TL_AssessmentCriteria] ([AssessmentCriterionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TL_AssessmentCriterionWeights_TL_AssessmentFrameworkVersions_AssessmentFrameworkVersionId] FOREIGN KEY ([AssessmentFrameworkVersionId]) REFERENCES [TL_AssessmentFrameworkVersions] ([AssessmentFrameworkVersionId]) ON DELETE NO ACTION
);
END;

IF OBJECT_ID(N'dbo.TL_AssessmentRatingDescriptions', N'U') IS NULL
BEGIN
CREATE TABLE [TL_AssessmentRatingDescriptions] (
    [AssessmentRatingDescriptionId] int NOT NULL IDENTITY,
    [AssessmentCriterionId] int NOT NULL,
    [RatingValue] int NOT NULL,
    [BehavioralAnchor] nvarchar(1000) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [CreatedByUserId] int NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [UpdatedByUserId] int NULL,
    [IsValid] bit NOT NULL,
    [ConcurrencyVersion] int NOT NULL,
    [OperationLogId] int NULL,
    CONSTRAINT [PK_TL_AssessmentRatingDescriptions] PRIMARY KEY ([AssessmentRatingDescriptionId]),
    CONSTRAINT [FK_TL_AssessmentRatingDescriptions_TL_AssessmentCriteria_AssessmentCriterionId] FOREIGN KEY ([AssessmentCriterionId]) REFERENCES [TL_AssessmentCriteria] ([AssessmentCriterionId]) ON DELETE NO ACTION
);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentCriteria_AssessmentFrameworkVersionId_Code' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentCriteria'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentCriteria_AssessmentFrameworkVersionId_Code] ON [TL_AssessmentCriteria] ([AssessmentFrameworkVersionId], [Code]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentCriterionWeights_AssessmentCriterionId' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentCriterionWeights'))
BEGIN
CREATE INDEX [IX_TL_AssessmentCriterionWeights_AssessmentCriterionId] ON [TL_AssessmentCriterionWeights] ([AssessmentCriterionId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentCriterionWeights_AssessmentFrameworkVersionId_AssessmentCriterionId' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentCriterionWeights'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentCriterionWeights_AssessmentFrameworkVersionId_AssessmentCriterionId] ON [TL_AssessmentCriterionWeights] ([AssessmentFrameworkVersionId], [AssessmentCriterionId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentCycleEmployees_AssessmentCycleId_IndividualId_JobId' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentCycleEmployees'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentCycleEmployees_AssessmentCycleId_IndividualId_JobId] ON [TL_AssessmentCycleEmployees] ([AssessmentCycleId], [IndividualId], [JobId]) WHERE [IsValid] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentCycleEmployees_OrganisationId_IndividualId' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentCycleEmployees'))
BEGIN
CREATE INDEX [IX_TL_AssessmentCycleEmployees_OrganisationId_IndividualId] ON [TL_AssessmentCycleEmployees] ([OrganisationId], [IndividualId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentCycles_OrganisationId_Name' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentCycles'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentCycles_OrganisationId_Name] ON [TL_AssessmentCycles] ([OrganisationId], [Name]) WHERE [IsValid] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentCycles_OrganisationId_Status' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentCycles'))
BEGIN
CREATE INDEX [IX_TL_AssessmentCycles_OrganisationId_Status] ON [TL_AssessmentCycles] ([OrganisationId], [Status]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentEvaluators_AssessmentId_EvaluatorIndividualId_SourceType' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentEvaluators'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentEvaluators_AssessmentId_EvaluatorIndividualId_SourceType] ON [TL_AssessmentEvaluators] ([AssessmentId], [EvaluatorIndividualId], [SourceType]) WHERE [IsValid] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentEvaluators_OrganisationId_EvaluatorIndividualId_Status' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentEvaluators'))
BEGIN
CREATE INDEX [IX_TL_AssessmentEvaluators_OrganisationId_EvaluatorIndividualId_Status] ON [TL_AssessmentEvaluators] ([OrganisationId], [EvaluatorIndividualId], [Status]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentEvidence_AssessmentId_SourceModule_SourceReference' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentEvidence'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentEvidence_AssessmentId_SourceModule_SourceReference] ON [TL_AssessmentEvidence] ([AssessmentId], [SourceModule], [SourceReference]) WHERE [IsValid] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentFrameworks_OrganisationId_Code' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentFrameworks'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentFrameworks_OrganisationId_Code] ON [TL_AssessmentFrameworks] ([OrganisationId], [Code]) WHERE [IsValid] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentFrameworks_OrganisationId_IsActive' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentFrameworks'))
BEGIN
CREATE INDEX [IX_TL_AssessmentFrameworks_OrganisationId_IsActive] ON [TL_AssessmentFrameworks] ([OrganisationId], [IsActive]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentFrameworkVersions_AssessmentFrameworkId_VersionNumber' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentFrameworkVersions'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentFrameworkVersions_AssessmentFrameworkId_VersionNumber] ON [TL_AssessmentFrameworkVersions] ([AssessmentFrameworkId], [VersionNumber]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentFrameworkVersions_OrganisationId' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentFrameworkVersions'))
BEGIN
CREATE INDEX [IX_TL_AssessmentFrameworkVersions_OrganisationId] ON [TL_AssessmentFrameworkVersions] ([OrganisationId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentRatingDescriptions_AssessmentCriterionId_RatingValue' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentRatingDescriptions'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentRatingDescriptions_AssessmentCriterionId_RatingValue] ON [TL_AssessmentRatingDescriptions] ([AssessmentCriterionId], [RatingValue]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentRatings_AssessmentEvaluatorId_AssessmentCriterionId' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentRatings'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentRatings_AssessmentEvaluatorId_AssessmentCriterionId] ON [TL_AssessmentRatings] ([AssessmentEvaluatorId], [AssessmentCriterionId]) WHERE [IsValid] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentRatings_AssessmentId' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentRatings'))
BEGIN
CREATE INDEX [IX_TL_AssessmentRatings_AssessmentId] ON [TL_AssessmentRatings] ([AssessmentId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentRatingScales_AssessmentFrameworkVersionId_RatingValue' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentRatingScales'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentRatingScales_AssessmentFrameworkVersionId_RatingValue] ON [TL_AssessmentRatingScales] ([AssessmentFrameworkVersionId], [RatingValue]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_Assessments_AssessmentCycleId_IndividualId_JobId' AND object_id = OBJECT_ID(N'dbo.TL_Assessments'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_Assessments_AssessmentCycleId_IndividualId_JobId] ON [TL_Assessments] ([AssessmentCycleId], [IndividualId], [JobId]) WHERE [IsValid] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_Assessments_OrganisationId_IndividualId' AND object_id = OBJECT_ID(N'dbo.TL_Assessments'))
BEGIN
CREATE INDEX [IX_TL_Assessments_OrganisationId_IndividualId] ON [TL_Assessments] ([OrganisationId], [IndividualId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_Assessments_OrganisationId_OrganisationStructureId' AND object_id = OBJECT_ID(N'dbo.TL_Assessments'))
BEGIN
CREATE INDEX [IX_TL_Assessments_OrganisationId_OrganisationStructureId] ON [TL_Assessments] ([OrganisationId], [OrganisationStructureId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_Assessments_OrganisationId_PerformanceScorePercent_PotentialScorePercent' AND object_id = OBJECT_ID(N'dbo.TL_Assessments'))
BEGIN
CREATE INDEX [IX_TL_Assessments_OrganisationId_PerformanceScorePercent_PotentialScorePercent] ON [TL_Assessments] ([OrganisationId], [PerformanceScorePercent], [PotentialScorePercent]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_Assessments_OrganisationId_RecommendedBoxNumber' AND object_id = OBJECT_ID(N'dbo.TL_Assessments'))
BEGIN
CREATE INDEX [IX_TL_Assessments_OrganisationId_RecommendedBoxNumber] ON [TL_Assessments] ([OrganisationId], [RecommendedBoxNumber]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_Assessments_OrganisationId_Status' AND object_id = OBJECT_ID(N'dbo.TL_Assessments'))
BEGIN
CREATE INDEX [IX_TL_Assessments_OrganisationId_Status] ON [TL_Assessments] ([OrganisationId], [Status]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentScoreSnapshots_AssessmentId_CalculatedAtUtc' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentScoreSnapshots'))
BEGIN
CREATE INDEX [IX_TL_AssessmentScoreSnapshots_AssessmentId_CalculatedAtUtc] ON [TL_AssessmentScoreSnapshots] ([AssessmentId], [CalculatedAtUtc]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentScoreSnapshots_OrganisationId' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentScoreSnapshots'))
BEGIN
CREATE INDEX [IX_TL_AssessmentScoreSnapshots_OrganisationId] ON [TL_AssessmentScoreSnapshots] ([OrganisationId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_AssessmentSourceWeights_AssessmentFrameworkVersionId_SourceType' AND object_id = OBJECT_ID(N'dbo.TL_AssessmentSourceWeights'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_AssessmentSourceWeights_AssessmentFrameworkVersionId_SourceType] ON [TL_AssessmentSourceWeights] ([AssessmentFrameworkVersionId], [SourceType]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_CalibrationAdjustments_AssessmentId_ApprovalStatus' AND object_id = OBJECT_ID(N'dbo.TL_CalibrationAdjustments'))
BEGIN
CREATE INDEX [IX_TL_CalibrationAdjustments_AssessmentId_ApprovalStatus] ON [TL_CalibrationAdjustments] ([AssessmentId], [ApprovalStatus]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_CalibrationAdjustments_CalibrationSessionId' AND object_id = OBJECT_ID(N'dbo.TL_CalibrationAdjustments'))
BEGIN
CREATE INDEX [IX_TL_CalibrationAdjustments_CalibrationSessionId] ON [TL_CalibrationAdjustments] ([CalibrationSessionId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_CalibrationApprovals_CalibrationAdjustmentId' AND object_id = OBJECT_ID(N'dbo.TL_CalibrationApprovals'))
BEGIN
CREATE INDEX [IX_TL_CalibrationApprovals_CalibrationAdjustmentId] ON [TL_CalibrationApprovals] ([CalibrationAdjustmentId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_CalibrationParticipants_CalibrationSessionId_ParticipantIndividualId' AND object_id = OBJECT_ID(N'dbo.TL_CalibrationParticipants'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_CalibrationParticipants_CalibrationSessionId_ParticipantIndividualId] ON [TL_CalibrationParticipants] ([CalibrationSessionId], [ParticipantIndividualId]) WHERE [IsValid] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_CalibrationSessions_OrganisationId_AssessmentCycleId' AND object_id = OBJECT_ID(N'dbo.TL_CalibrationSessions'))
BEGIN
CREATE INDEX [IX_TL_CalibrationSessions_OrganisationId_AssessmentCycleId] ON [TL_CalibrationSessions] ([OrganisationId], [AssessmentCycleId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_CriticalPositions_OrganisationId_PositionId' AND object_id = OBJECT_ID(N'dbo.TL_CriticalPositions'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_CriticalPositions_OrganisationId_PositionId] ON [TL_CriticalPositions] ([OrganisationId], [PositionId]) WHERE [IsValid] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_DevelopmentActions_DevelopmentObjectiveId' AND object_id = OBJECT_ID(N'dbo.TL_DevelopmentActions'))
BEGIN
CREATE INDEX [IX_TL_DevelopmentActions_DevelopmentObjectiveId] ON [TL_DevelopmentActions] ([DevelopmentObjectiveId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_DevelopmentObjectives_DevelopmentPlanId' AND object_id = OBJECT_ID(N'dbo.TL_DevelopmentObjectives'))
BEGIN
CREATE INDEX [IX_TL_DevelopmentObjectives_DevelopmentPlanId] ON [TL_DevelopmentObjectives] ([DevelopmentPlanId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_DevelopmentPlans_AssessmentId' AND object_id = OBJECT_ID(N'dbo.TL_DevelopmentPlans'))
BEGIN
CREATE INDEX [IX_TL_DevelopmentPlans_AssessmentId] ON [TL_DevelopmentPlans] ([AssessmentId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_DevelopmentPlans_OrganisationId_IndividualId_Status' AND object_id = OBJECT_ID(N'dbo.TL_DevelopmentPlans'))
BEGIN
CREATE INDEX [IX_TL_DevelopmentPlans_OrganisationId_IndividualId_Status] ON [TL_DevelopmentPlans] ([OrganisationId], [IndividualId], [Status]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_DevelopmentReviews_DevelopmentPlanId' AND object_id = OBJECT_ID(N'dbo.TL_DevelopmentReviews'))
BEGIN
CREATE INDEX [IX_TL_DevelopmentReviews_DevelopmentPlanId] ON [TL_DevelopmentReviews] ([DevelopmentPlanId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_MatrixCategories_MatrixConfigurationId_BoxNumber' AND object_id = OBJECT_ID(N'dbo.TL_MatrixCategories'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_MatrixCategories_MatrixConfigurationId_BoxNumber] ON [TL_MatrixCategories] ([MatrixConfigurationId], [BoxNumber]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_MatrixConfigurations_OrganisationId_VersionNumber' AND object_id = OBJECT_ID(N'dbo.TL_MatrixConfigurations'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_MatrixConfigurations_OrganisationId_VersionNumber] ON [TL_MatrixConfigurations] ([OrganisationId], [VersionNumber]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_MatrixPlacements_AssessmentCycleId_IndividualId_JobId' AND object_id = OBJECT_ID(N'dbo.TL_MatrixPlacements'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_MatrixPlacements_AssessmentCycleId_IndividualId_JobId] ON [TL_MatrixPlacements] ([AssessmentCycleId], [IndividualId], [JobId]) WHERE [IsValid] = 1 AND [IsActive] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_MatrixPlacements_OrganisationId_AssessmentCycleId_BoxNumber' AND object_id = OBJECT_ID(N'dbo.TL_MatrixPlacements'))
BEGIN
CREATE INDEX [IX_TL_MatrixPlacements_OrganisationId_AssessmentCycleId_BoxNumber] ON [TL_MatrixPlacements] ([OrganisationId], [AssessmentCycleId], [BoxNumber]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_MatrixPlacements_OrganisationId_IndividualId' AND object_id = OBJECT_ID(N'dbo.TL_MatrixPlacements'))
BEGIN
CREATE INDEX [IX_TL_MatrixPlacements_OrganisationId_IndividualId] ON [TL_MatrixPlacements] ([OrganisationId], [IndividualId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_MatrixPlacements_OrganisationId_OrganisationStructureId' AND object_id = OBJECT_ID(N'dbo.TL_MatrixPlacements'))
BEGIN
CREATE INDEX [IX_TL_MatrixPlacements_OrganisationId_OrganisationStructureId] ON [TL_MatrixPlacements] ([OrganisationId], [OrganisationStructureId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_SuccessionCandidates_SuccessionPlanId_IndividualId' AND object_id = OBJECT_ID(N'dbo.TL_SuccessionCandidates'))
BEGIN
CREATE UNIQUE INDEX [IX_TL_SuccessionCandidates_SuccessionPlanId_IndividualId] ON [TL_SuccessionCandidates] ([SuccessionPlanId], [IndividualId]) WHERE [IsValid] = 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_SuccessionPlans_CriticalPositionId' AND object_id = OBJECT_ID(N'dbo.TL_SuccessionPlans'))
BEGIN
CREATE INDEX [IX_TL_SuccessionPlans_CriticalPositionId] ON [TL_SuccessionPlans] ([CriticalPositionId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_SuccessionPlans_OrganisationId_CriticalPositionId' AND object_id = OBJECT_ID(N'dbo.TL_SuccessionPlans'))
BEGIN
CREATE INDEX [IX_TL_SuccessionPlans_OrganisationId_CriticalPositionId] ON [TL_SuccessionPlans] ([OrganisationId], [CriticalPositionId]);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TL_SuccessionReadinessAssessments_SuccessionCandidateId' AND object_id = OBJECT_ID(N'dbo.TL_SuccessionReadinessAssessments'))
BEGIN
CREATE INDEX [IX_TL_SuccessionReadinessAssessments_SuccessionCandidateId] ON [TL_SuccessionReadinessAssessments] ([SuccessionCandidateId]);
END;


-- Referential integrity to shared HR tables (guarded; NO ACTION so history is never cascaded away).
DECLARE @fk TABLE (T sysname, C sysname, Ref sysname, RefCol sysname);
INSERT INTO @fk VALUES
 (N'TL_Assessments', N'IndividualId', N'BE_Individuals', N'BusinessEntityId'),
 (N'TL_Assessments', N'JobId', N'Jobs', N'JobId'),
 (N'TL_Assessments', N'OrganisationId', N'Organisations', N'BusinessEntityID'),
 (N'TL_AssessmentCycles', N'OrganisationId', N'Organisations', N'BusinessEntityID'),
 (N'TL_AssessmentCycleEmployees', N'IndividualId', N'BE_Individuals', N'BusinessEntityId'),
 (N'TL_AssessmentCycleEmployees', N'JobId', N'Jobs', N'JobId'),
 (N'TL_MatrixPlacements', N'IndividualId', N'BE_Individuals', N'BusinessEntityId'),
 (N'TL_MatrixPlacements', N'JobId', N'Jobs', N'JobId'),
 (N'TL_DevelopmentPlans', N'IndividualId', N'BE_Individuals', N'BusinessEntityId'),
 (N'TL_AssessmentFrameworks', N'OrganisationId', N'Organisations', N'BusinessEntityID'),
 (N'TL_CriticalPositions', N'PositionId', N'Positions', N'PositionId');
DECLARE @t sysname, @c sysname, @r sysname, @rc sysname, @sql nvarchar(max);
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT T, C, Ref, RefCol FROM @fk;
OPEN cur; FETCH NEXT FROM cur INTO @t, @c, @r, @rc;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF OBJECT_ID(N'dbo.' + @t, N'U') IS NOT NULL AND OBJECT_ID(N'dbo.' + @r, N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_' + @t + N'_' + @r + N'_' + @c)
    BEGIN
        SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@t) + N' ADD CONSTRAINT ' + QUOTENAME(N'FK_' + @t + N'_' + @r + N'_' + @c) +
                   N' FOREIGN KEY (' + QUOTENAME(@c) + N') REFERENCES dbo.' + QUOTENAME(@r) + N'(' + QUOTENAME(@rc) + N');';
        EXEC sys.sp_executesql @sql;
    END
    FETCH NEXT FROM cur INTO @t, @c, @r, @rc;
END
CLOSE cur; DEALLOCATE cur;

-- Permissions (dbo.Roles)
DECLARE @AdminContextId INT = (SELECT TOP 1 ContextID FROM dbo.Context WHERE ContextKey = 'Admin' OR Name = 'Admin');
IF @AdminContextId IS NULL SET @AdminContextId = 1;
DECLARE @HrModuleId INT = (SELECT TOP 1 ModuleID FROM dbo.Modules WHERE Name = 'HR');
DECLARE @perm TABLE (K nvarchar(100), N nvarchar(200), D nvarchar(500));
INSERT INTO @perm VALUES
 (N'Talent.View', N'View Talent Module', N'Access the Talent and Performance Management module within authorised scope.'),
 (N'Talent.ViewOwn', N'View Own Talent Profile', N'Access own self-assessments, approved evaluations, career aspirations, and development plans.'),
 (N'Talent.ViewTeam', N'View Team Talent', N'View talent distributions, assessments, and development progress for supervised teams.'),
 (N'Talent.ViewDepartment', N'View Department Talent', N'View talent distributions, assessments, and analytics within authorised departments/divisions.'),
 (N'Talent.ViewOrganisation', N'View Organisation Talent', N'View organisation-wide talent matrix placements, cycles, and summaries.'),
 (N'Talent.ManageFrameworks', N'Manage Assessment Frameworks', N'Create, version, and configure performance/potential criteria, weights, rating scales, and 9-Box rules.'),
 (N'Talent.ManageCycles', N'Manage Talent Assessment Cycles', N'Create, publish, monitor, archive, or cancel talent assessment cycles and assign evaluators.'),
 (N'Talent.SubmitAssessment', N'Submit Talent Assessments', N'Complete and submit assigned performance, potential, 360-degree, or HR evaluations.'),
 (N'Talent.ViewConfidentialFeedback', N'View Confidential Evaluator Feedback', N'Access raw multi-source and confidential feedback where anonymity rules are satisfied.'),
 (N'Talent.Calibrate', N'Calibrate Talent Assessments', N'Participate in calibration sessions and propose documented score or placement adjustments.'),
 (N'Talent.Approve', N'Approve Talent Assessments & Plans', N'Review and approve calibrated assessments, adjustments, and individual development plans.'),
 (N'Talent.Finalise', N'Finalise Talent Assessments', N'Finalise approved assessments and lock official point-in-time 9-Box placements.'),
 (N'Talent.Reopen', N'Reopen Talent Assessments', N'Reopen submitted or finalised assessments under controlled audit justification.'),
 (N'Talent.ManageDevelopmentPlans', N'Manage Individual Development Plans', N'Create, assign, review, and approve employee Individual Development Plans (IDPs).'),
 (N'Talent.ManageSuccession', N'Manage Critical Roles & Succession', N'Configure critical positions, nominate potential successors, and record readiness assessments.'),
 (N'Talent.Export', N'Export Talent Reports', N'Export authorised PDF and Excel talent, matrix, calibration, development, and succession reports.'),
 (N'Talent.ViewAnalytics', N'View Talent Analytics', N'Access workforce talent analytics, score distributions, consistency metrics, and historical movement.');
INSERT INTO dbo.Roles (RoleKey, Name, Description, ParentRoleID, IsSystemRole, ContextID, OperationLogID, ModuleID)
SELECT p.K, p.N, p.D, NULL, 1, @AdminContextId, NULL, @HrModuleId
FROM @perm p WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.RoleKey = p.K);
