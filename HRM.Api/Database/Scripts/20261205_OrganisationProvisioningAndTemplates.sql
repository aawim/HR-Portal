/* ============================================================================
   PeopleAxis — Industry Solution Packs, Intelligent Organisation Provisioning,
   Global Template Library & Default Work Arrangement Policies
   Idempotent SQL Server Schema Script (Prefixes: CFG_, WP_)
   ============================================================================ */

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.CFG_Industries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_Industries (
        IndustryID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        ParentIndustryID BIGINT NULL,
        IndustryCode NVARCHAR(60) NOT NULL UNIQUE,
        IndustryName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT FK_CFG_Industries_Parent FOREIGN KEY (ParentIndustryID) REFERENCES dbo.CFG_Industries (IndustryID)
    );
END;

IF OBJECT_ID(N'dbo.CFG_OperatingModels', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_OperatingModels (
        OperatingModelCode NVARCHAR(60) NOT NULL PRIMARY KEY,
        Name NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NULL,
        Supports24x7 BIT NOT NULL DEFAULT 0,
        SupportsShifts BIT NOT NULL DEFAULT 0,
        SupportsFlexible BIT NOT NULL DEFAULT 0
    );
END;

IF OBJECT_ID(N'dbo.CFG_IndustryOperatingModels', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_IndustryOperatingModels (
        IndustryID BIGINT NOT NULL,
        OperatingModelCode NVARCHAR(60) NOT NULL,
        CONSTRAINT PK_CFG_IndustryOperatingModels PRIMARY KEY (IndustryID, OperatingModelCode),
        CONSTRAINT FK_CFG_IOM_Industry FOREIGN KEY (IndustryID) REFERENCES dbo.CFG_Industries (IndustryID),
        CONSTRAINT FK_CFG_IOM_Model FOREIGN KEY (OperatingModelCode) REFERENCES dbo.CFG_OperatingModels (OperatingModelCode)
    );
END;

IF OBJECT_ID(N'dbo.CFG_GlobalTemplates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_GlobalTemplates (
        GlobalTemplateID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        TemplateCode NVARCHAR(80) NOT NULL UNIQUE,
        TemplateName NVARCHAR(180) NOT NULL,
        Description NVARCHAR(500) NULL,
        TemplateCategory NVARCHAR(60) NOT NULL,
        RequiredFeatureKey NVARCHAR(100) NULL,
        RequiresConfirmation BIT NOT NULL DEFAULT 0,
        IsSystemProtected BIT NOT NULL DEFAULT 1,
        CurrentPublishedVersion INT NOT NULL DEFAULT 1,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL
    );
END;

IF OBJECT_ID(N'dbo.CFG_GlobalTemplateVersions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_GlobalTemplateVersions (
        VersionID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        GlobalTemplateID BIGINT NOT NULL,
        VersionNumber INT NOT NULL,
        LifecycleStatus NVARCHAR(30) NOT NULL DEFAULT N'Draft',
        ReleaseNotes NVARCHAR(500) NULL,
        ContentChecksum NVARCHAR(128) NOT NULL,
        SettingsJson NVARCHAR(MAX) NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        PublishedAtUtc DATETIME2 NULL,
        CONSTRAINT UQ_CFG_GlobalTemplateVersions UNIQUE (GlobalTemplateID, VersionNumber),
        CONSTRAINT FK_CFG_GTV_Template FOREIGN KEY (GlobalTemplateID) REFERENCES dbo.CFG_GlobalTemplates (GlobalTemplateID)
    );
END;

IF OBJECT_ID(N'dbo.CFG_TemplateDependencies', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_TemplateDependencies (
        VersionID BIGINT NOT NULL,
        DependsOnTemplateCode NVARCHAR(80) NOT NULL,
        CONSTRAINT PK_CFG_TemplateDependencies PRIMARY KEY (VersionID, DependsOnTemplateCode),
        CONSTRAINT FK_CFG_TemplateDep_Ver FOREIGN KEY (VersionID) REFERENCES dbo.CFG_GlobalTemplateVersions (VersionID)
    );
END;

IF OBJECT_ID(N'dbo.CFG_SolutionPacks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_SolutionPacks (
        SolutionPackID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        PackCode NVARCHAR(80) NOT NULL UNIQUE,
        PackName NVARCHAR(180) NOT NULL,
        Description NVARCHAR(500) NULL,
        PrimaryIndustryCode NVARCHAR(60) NOT NULL,
        PackType NVARCHAR(40) NOT NULL DEFAULT N'PrimaryIndustry',
        CurrentPublishedVersion INT NOT NULL DEFAULT 1,
        RequiredEntitlement NVARCHAR(100) NULL,
        CommercialPriority INT NOT NULL DEFAULT 10,
        IsRecommended BIT NOT NULL DEFAULT 1,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL
    );
END;

IF OBJECT_ID(N'dbo.CFG_SolutionPackItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_SolutionPackItems (
        SolutionPackItemID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        SolutionPackID BIGINT NOT NULL,
        GlobalTemplateCode NVARCHAR(80) NOT NULL,
        TemplateVersion INT NOT NULL DEFAULT 1,
        ConfigurationCategory NVARCHAR(60) NOT NULL,
        ExecutionOrder INT NOT NULL,
        IsRequired BIT NOT NULL DEFAULT 0,
        IsRecommended BIT NOT NULL DEFAULT 1,
        RequiresConfirmation BIT NOT NULL DEFAULT 0,
        DefaultSelected BIT NOT NULL DEFAULT 1,
        CONSTRAINT FK_CFG_SPI_Pack FOREIGN KEY (SolutionPackID) REFERENCES dbo.CFG_SolutionPacks (SolutionPackID)
    );
END;

IF OBJECT_ID(N'dbo.CFG_OrganisationPacks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_OrganisationPacks (
        OrganisationPackID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        SolutionPackID BIGINT NOT NULL,
        AdoptedVersion INT NOT NULL DEFAULT 1,
        AdoptionStatus NVARCHAR(40) NOT NULL DEFAULT N'Adopted',
        ProvisioningJobID BIGINT NULL,
        AdoptedBy BIGINT NOT NULL,
        AdoptedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_CFG_OrgPacks UNIQUE (OrganisationID, SolutionPackID)
    );
END;

IF OBJECT_ID(N'dbo.CFG_OrganisationTemplateMappings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_OrganisationTemplateMappings (
        LocalTemplateID BIGINT IDENTITY(5000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        GlobalTemplateID BIGINT NULL,
        GlobalTemplateCode NVARCHAR(80) NULL,
        AdoptedVersionNumber INT NULL,
        TemplateCode NVARCHAR(100) NOT NULL,
        TemplateName NVARCHAR(180) NOT NULL,
        TemplateCategory NVARCHAR(60) NOT NULL,
        SourceType NVARCHAR(40) NOT NULL DEFAULT N'IndustryPack',
        CustomisationStatus NVARCHAR(40) NOT NULL DEFAULT N'Unmodified',
        AdoptedSourceSettingsJson NVARCHAR(MAX) NOT NULL,
        CurrentLocalSettingsJson NVARCHAR(MAX) NOT NULL,
        IsOperationallyReferenced BIT NOT NULL DEFAULT 0,
        PendingConfirmation BIT NOT NULL DEFAULT 0,
        AssignedEmployeeCount INT NOT NULL DEFAULT 0,
        IsActive BIT NOT NULL DEFAULT 1,
        ImportedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL
    );
    CREATE INDEX IX_CFG_OrgTemplates_Org_Cat ON dbo.CFG_OrganisationTemplateMappings (OrganisationID, TemplateCategory, IsActive);
END;

IF OBJECT_ID(N'dbo.CFG_ProvisioningJobs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_ProvisioningJobs (
        ProvisioningJobID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        IdempotencyKey NVARCHAR(128) NOT NULL,
        PackCodesJson NVARCHAR(500) NOT NULL,
        RequestedBy BIGINT NOT NULL,
        RequestedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CompletedAtUtc DATETIME2 NULL,
        JobStatus NVARCHAR(40) NOT NULL,
        TotalItems INT NOT NULL DEFAULT 0,
        CompletedItems INT NOT NULL DEFAULT 0,
        SkippedItems INT NOT NULL DEFAULT 0,
        FailedItems INT NOT NULL DEFAULT 0,
        CorrelationID NVARCHAR(64) NOT NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_CFG_ProvisioningJobs_Org_Idem UNIQUE (OrganisationID, IdempotencyKey)
    );
END;

IF OBJECT_ID(N'dbo.CFG_ProvisioningJobItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CFG_ProvisioningJobItems (
        JobItemID BIGINT IDENTITY(10000,1) NOT NULL PRIMARY KEY,
        ProvisioningJobID BIGINT NOT NULL,
        TemplateCode NVARCHAR(80) NOT NULL,
        TemplateName NVARCHAR(180) NOT NULL,
        TemplateCategory NVARCHAR(60) NOT NULL,
        HandlerType NVARCHAR(80) NOT NULL,
        ItemStatus NVARCHAR(40) NOT NULL,
        CreatedLocalEntityID BIGINT NULL,
        Message NVARCHAR(500) NULL,
        CONSTRAINT FK_CFG_PJI_Job FOREIGN KEY (ProvisioningJobID) REFERENCES dbo.CFG_ProvisioningJobs (ProvisioningJobID)
    );
END;

IF OBJECT_ID(N'dbo.WP_RotationTemplates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WP_RotationTemplates (
        RotationTemplateID BIGINT IDENTITY(5000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        RotationCode NVARCHAR(80) NOT NULL,
        RotationName NVARCHAR(180) NOT NULL,
        IndustryHint NVARCHAR(80) NULL,
        AnchorDate DATE NOT NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_WP_RotationTemplates_Org_Code UNIQUE (OrganisationID, RotationCode)
    );
END;

IF OBJECT_ID(N'dbo.WP_RotationTemplateDays', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WP_RotationTemplateDays (
        RotationDayID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        RotationTemplateID BIGINT NOT NULL,
        DayIndex INT NOT NULL,
        ShiftCode NVARCHAR(20) NOT NULL,
        ShiftLabel NVARCHAR(80) NOT NULL,
        ScheduledHours DECIMAL(5,2) NOT NULL DEFAULT 0,
        CONSTRAINT FK_WP_RTD_Template FOREIGN KEY (RotationTemplateID) REFERENCES dbo.WP_RotationTemplates (RotationTemplateID)
    );
END;

IF OBJECT_ID(N'dbo.WP_DefaultAssignmentPolicies', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WP_DefaultAssignmentPolicies (
        AssignmentPolicyID BIGINT IDENTITY(5000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        PolicyName NVARCHAR(180) NOT NULL,
        PolicyDescription NVARCHAR(500) NULL,
        WorkTemplateCode NVARCHAR(100) NULL,
        RotationTemplateCode NVARCHAR(100) NULL,
        ArrangementLabel NVARCHAR(180) NOT NULL,
        AssignmentMode NVARCHAR(30) NOT NULL DEFAULT N'DraftRoster',
        Priority INT NOT NULL DEFAULT 100,
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT CK_WP_DefaultPolicy_ExclusiveTemplate CHECK (
            (WorkTemplateCode IS NOT NULL AND RotationTemplateCode IS NULL) OR
            (WorkTemplateCode IS NULL AND RotationTemplateCode IS NOT NULL)
        )
    );
    CREATE INDEX IX_WP_DefaultPolicies_Org_Priority ON dbo.WP_DefaultAssignmentPolicies (OrganisationID, IsActive, Priority DESC);
END;

IF OBJECT_ID(N'dbo.WP_DefaultAssignmentPolicyConditions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WP_DefaultAssignmentPolicyConditions (
        ConditionID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        AssignmentPolicyID BIGINT NOT NULL,
        FieldName NVARCHAR(60) NOT NULL,
        Operator NVARCHAR(20) NOT NULL DEFAULT N'Equals',
        FieldValue NVARCHAR(200) NOT NULL,
        CONSTRAINT FK_WP_PolicyCond_Policy FOREIGN KEY (AssignmentPolicyID) REFERENCES dbo.WP_DefaultAssignmentPolicies (AssignmentPolicyID)
    );
END;
