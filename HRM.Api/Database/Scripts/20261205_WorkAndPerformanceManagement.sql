/* ============================================================================
   PeopleAxis — Enterprise Work & Performance Management Schema
   Idempotent SQL Server DDL (Prefix: WM_)
   ============================================================================ */

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.WM_OrganisationSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_OrganisationSettings (
        OrganisationID BIGINT NOT NULL PRIMARY KEY,
        OperatingMode NVARCHAR(30) NOT NULL DEFAULT N'Professional',
        EnableStrategicCascading BIT NOT NULL DEFAULT 1,
        EnableAutomaticCapture BIT NOT NULL DEFAULT 1,
        AllowEssentialWithoutWorkPlan BIT NOT NULL DEFAULT 1,
        ReverseSourceInvalidatesCredit BIT NOT NULL DEFAULT 0,
        DefaultFrameworkCode NVARCHAR(60) NOT NULL DEFAULT N'GENERAL_COMMERCIAL',
        UpdatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL
    );
END;

IF OBJECT_ID(N'dbo.WM_WorkPlans', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_WorkPlans (
        WorkPlanID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        EmployeeID BIGINT NOT NULL,
        DepartmentID BIGINT NOT NULL,
        SupervisorUserID BIGINT NULL,
        EvaluationPeriod NVARCHAR(60) NOT NULL,
        PlanningApproach NVARCHAR(50) NOT NULL DEFAULT N'Mixed',
        VersionNumber INT NOT NULL DEFAULT 1,
        Status NVARCHAR(40) NOT NULL DEFAULT N'Draft',
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL
    );
    CREATE INDEX IX_WM_WorkPlans_Org_Emp ON dbo.WM_WorkPlans (OrganisationID, EmployeeID, Status);
END;

IF OBJECT_ID(N'dbo.WM_WorkObjectives', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_WorkObjectives (
        ObjectiveID BIGINT IDENTITY(10000,1) NOT NULL PRIMARY KEY,
        WorkPlanID BIGINT NOT NULL,
        Title NVARCHAR(220) NOT NULL,
        Description NVARCHAR(1000) NULL,
        MeasurementMethod NVARCHAR(60) NOT NULL DEFAULT N'Percentage',
        TargetValue DECIMAL(18,4) NOT NULL DEFAULT 100,
        AchievedValue DECIMAL(18,4) NOT NULL DEFAULT 0,
        Unit NVARCHAR(40) NOT NULL DEFAULT N'%',
        WeightPercent DECIMAL(5,2) NOT NULL DEFAULT 25,
        LowerIsBetter BIT NOT NULL DEFAULT 0,
        CONSTRAINT FK_WM_WorkObjectives_Plan FOREIGN KEY (WorkPlanID) REFERENCES dbo.WM_WorkPlans (WorkPlanID)
    );
END;

IF OBJECT_ID(N'dbo.WM_WorkItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_WorkItems (
        WorkItemID BIGINT IDENTITY(5000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        EmployeeID BIGINT NOT NULL,
        HistoricalDepartmentID BIGINT NOT NULL,
        Title NVARCHAR(250) NOT NULL,
        Description NVARCHAR(MAX) NULL,
        PlanningClassification NVARCHAR(30) NOT NULL DEFAULT N'Planned',
        WorkNature NVARCHAR(40) NOT NULL DEFAULT N'Operational',
        SourceType NVARCHAR(40) NOT NULL DEFAULT N'EmployeeCreated',
        ExecutionPattern NVARCHAR(40) NOT NULL DEFAULT N'OneTime',
        WorkPlanID BIGINT NULL,
        ObjectiveID BIGINT NULL,
        ProjectID BIGINT NULL,
        ProjectTaskID BIGINT NULL,
        Quantity DECIMAL(18,4) NOT NULL DEFAULT 1,
        Unit NVARCHAR(40) NOT NULL DEFAULT N'Deliverable',
        Status NVARCHAR(40) NOT NULL DEFAULT N'InProgress',
        IsEvaluationEligible BIT NOT NULL DEFAULT 0,
        FlaggedForObjectiveMapping BIT NOT NULL DEFAULT 0,
        SourceFactsReadOnly BIT NOT NULL DEFAULT 0,
        Confidentiality NVARCHAR(40) NOT NULL DEFAULT N'Standard',
        DisputeReason NVARCHAR(500) NULL,
        ReversalNote NVARCHAR(500) NULL,
        ApprovedByUserID BIGINT NULL,
        ApprovedAtUtc DATETIME2 NULL,
        WorkDateUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL
    );
    CREATE INDEX IX_WM_WorkItems_Org_Emp_Date ON dbo.WM_WorkItems (OrganisationID, EmployeeID, WorkDateUtc DESC);
    CREATE INDEX IX_WM_WorkItems_Org_Status ON dbo.WM_WorkItems (OrganisationID, Status);
END;

IF OBJECT_ID(N'dbo.WM_WorkContributions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_WorkContributions (
        ContributionID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        WorkItemID BIGINT NOT NULL,
        EmployeeID BIGINT NOT NULL,
        Role NVARCHAR(60) NOT NULL DEFAULT N'Contributor',
        ContributionDescription NVARCHAR(500) NULL,
        ContributionWeightPercent DECIMAL(5,2) NULL,
        IsApproved BIT NOT NULL DEFAULT 0,
        CONSTRAINT FK_WM_WorkContributions_Item FOREIGN KEY (WorkItemID) REFERENCES dbo.WM_WorkItems (WorkItemID)
    );
END;

IF OBJECT_ID(N'dbo.WM_WorkEvidence', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_WorkEvidence (
        EvidenceID BIGINT IDENTITY(20000,1) NOT NULL PRIMARY KEY,
        WorkItemID BIGINT NOT NULL,
        EvidenceType NVARCHAR(60) NOT NULL,
        Summary NVARCHAR(1000) NOT NULL,
        SourceReferenceID NVARCHAR(160) NULL,
        Confidentiality NVARCHAR(40) NOT NULL DEFAULT N'Standard',
        AttachedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_WM_WorkEvidence_Item FOREIGN KEY (WorkItemID) REFERENCES dbo.WM_WorkItems (WorkItemID)
    );
END;

IF OBJECT_ID(N'dbo.WM_WorkCaptureRules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_WorkCaptureRules (
        RuleID BIGINT IDENTITY(100,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        RuleName NVARCHAR(150) NOT NULL,
        SourceModule NVARCHAR(60) NOT NULL,
        EventType NVARCHAR(100) NOT NULL,
        WorkNature NVARCHAR(40) NOT NULL DEFAULT N'Operational',
        Granularity NVARCHAR(40) NOT NULL DEFAULT N'IndividualTransaction',
        ApprovalMethod NVARCHAR(40) NOT NULL DEFAULT N'BatchApproval',
        Confidentiality NVARCHAR(40) NOT NULL DEFAULT N'Standard',
        TitleTemplate NVARCHAR(250) NOT NULL,
        ExcludeSelfService BIT NOT NULL DEFAULT 1,
        IsEnabled BIT NOT NULL DEFAULT 1
    );
END;

IF OBJECT_ID(N'dbo.WM_WorkCaptureEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_WorkCaptureEvents (
        CaptureEventID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        DedupKey NVARCHAR(260) NOT NULL,
        SourceModule NVARCHAR(60) NOT NULL,
        EventType NVARCHAR(100) NOT NULL,
        SourceRecordID NVARCHAR(120) NOT NULL,
        WorkItemID BIGINT NULL,
        ProcessedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_WM_CaptureEvents_Org_Dedup UNIQUE (OrganisationID, DedupKey)
    );
END;

IF OBJECT_ID(N'dbo.WM_WorkRecurringRules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_WorkRecurringRules (
        RecurringRuleID BIGINT IDENTITY(100,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        EmployeeID BIGINT NOT NULL,
        DepartmentID BIGINT NOT NULL,
        Title NVARCHAR(220) NOT NULL,
        WorkNature NVARCHAR(40) NOT NULL DEFAULT N'Operational',
        Frequency NVARCHAR(30) NOT NULL DEFAULT N'Weekly',
        SkipOrReassignOnApprovedLeave BIT NOT NULL DEFAULT 1,
        CoverageEmployeeID BIGINT NULL,
        IsActive BIT NOT NULL DEFAULT 1
    );
END;

IF OBJECT_ID(N'dbo.WM_WorkEvaluationSnapshots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_WorkEvaluationSnapshots (
        SnapshotID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        EmployeeID BIGINT NOT NULL,
        EvaluationPeriod NVARCHAR(60) NOT NULL,
        FrameworkCode NVARCHAR(60) NOT NULL,
        FrameworkVersion INT NOT NULL,
        FrozenCriteriaWeightsJson NVARCHAR(MAX) NOT NULL,
        FinalScore DECIMAL(6,2) NULL,
        EvaluatedByUserID BIGINT NOT NULL,
        IsClosedImmutable BIT NOT NULL DEFAULT 1,
        ClosedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END;

IF OBJECT_ID(N'dbo.WM_WorkEvaluationSnapshotItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WM_WorkEvaluationSnapshotItems (
        SnapshotItemID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        SnapshotID BIGINT NOT NULL,
        WorkItemID BIGINT NOT NULL,
        Title NVARCHAR(250) NOT NULL,
        WorkNature NVARCHAR(40) NOT NULL,
        Quantity DECIMAL(18,4) NOT NULL,
        Unit NVARCHAR(40) NOT NULL,
        HistoricalDepartmentID BIGINT NOT NULL,
        CONSTRAINT FK_WM_SnapshotItems_Snapshot FOREIGN KEY (SnapshotID) REFERENCES dbo.WM_WorkEvaluationSnapshots (SnapshotID)
    );
END;
