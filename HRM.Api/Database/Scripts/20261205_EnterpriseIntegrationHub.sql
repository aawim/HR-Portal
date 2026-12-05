-- =============================================================================
-- DHR / PeopleAxis Enterprise Integration Hub & SAP Integration Schema
-- Prefix: INT_ (per HRM.Api/Database/Scripts/TableNaming.md)
-- Additive and idempotent: preserves all existing DHR/HRM tables and data.
-- =============================================================================

IF OBJECT_ID('dbo.INT_IntegrationProviders', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationProviders (
        IntegrationProviderID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_IntegrationProviders PRIMARY KEY,
        ProviderCode NVARCHAR(64) NOT NULL,
        ProviderName NVARCHAR(150) NOT NULL,
        ProviderType NVARCHAR(64) NOT NULL,
        Description NVARCHAR(500) NOT NULL CONSTRAINT DF_INT_Providers_Desc DEFAULT (''),
        SupportedCapabilities NVARCHAR(1000) NOT NULL CONSTRAINT DF_INT_Providers_Caps DEFAULT (''),
        IsActive BIT NOT NULL CONSTRAINT DF_INT_Providers_IsActive DEFAULT (1),
        CreatedDate DATETIME2(3) NOT NULL CONSTRAINT DF_INT_Providers_Created DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_INT_IntegrationProviders_Code UNIQUE (ProviderCode)
    );
END;

IF OBJECT_ID('dbo.INT_IntegrationConnections', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationConnections (
        IntegrationConnectionID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_IntegrationConnections PRIMARY KEY,
        TenantID INT NULL,
        OrganisationID INT NOT NULL,
        IntegrationProviderID INT NOT NULL CONSTRAINT FK_INT_Connections_Provider REFERENCES dbo.INT_IntegrationProviders(IntegrationProviderID),
        ConnectionName NVARCHAR(150) NOT NULL,
        EnvironmentType INT NOT NULL CONSTRAINT DF_INT_Connections_Env DEFAULT (2),
        BaseUrl NVARCHAR(500) NOT NULL,
        AuthenticationType INT NOT NULL CONSTRAINT DF_INT_Connections_Auth DEFAULT (1),
        SecretReference NVARCHAR(300) NOT NULL CONSTRAINT DF_INT_Connections_SecretRef DEFAULT (''),
        SAPSystemID NVARCHAR(32) NULL,
        SAPClient NVARCHAR(16) NULL,
        SAPCompanyCode NVARCHAR(32) NULL,
        SAPLogicalSystem NVARCHAR(64) NULL,
        ConfigurationJson NVARCHAR(MAX) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_INT_Connections_IsActive DEFAULT (1),
        IsVerified BIT NOT NULL CONSTRAINT DF_INT_Connections_IsVerified DEFAULT (0),
        LastConnectionTestDate DATETIME2(3) NULL,
        LastSuccessfulConnectionDate DATETIME2(3) NULL,
        CreatedBy INT NULL,
        CreatedDate DATETIME2(3) NOT NULL CONSTRAINT DF_INT_Connections_Created DEFAULT (SYSUTCDATETIME()),
        ModifiedDate DATETIME2(3) NOT NULL CONSTRAINT DF_INT_Connections_Modified DEFAULT (SYSUTCDATETIME()),
        RowVersion ROWVERSION NOT NULL
    );
    CREATE INDEX IX_INT_Connections_Org ON dbo.INT_IntegrationConnections(OrganisationID, IsActive);
END;

IF OBJECT_ID('dbo.INT_IntegrationDefinitions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationDefinitions (
        IntegrationDefinitionID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_IntegrationDefinitions PRIMARY KEY,
        IntegrationConnectionID INT NOT NULL CONSTRAINT FK_INT_Definitions_Conn REFERENCES dbo.INT_IntegrationConnections(IntegrationConnectionID),
        OrganisationID INT NOT NULL,
        IntegrationCode NVARCHAR(64) NOT NULL,
        IntegrationName NVARCHAR(150) NOT NULL,
        EntityType NVARCHAR(64) NOT NULL,
        IntegrationDirection INT NOT NULL,
        TriggerType NVARCHAR(32) NOT NULL,
        ScheduleExpression NVARCHAR(100) NULL,
        SourceSystem NVARCHAR(64) NOT NULL,
        TargetSystem NVARCHAR(64) NOT NULL,
        MappingVersionID INT NULL,
        ConflictResolutionPolicy NVARCHAR(64) NOT NULL CONSTRAINT DF_INT_Def_Conflict DEFAULT ('FieldOwnershipManualReview'),
        ApprovalRequired BIT NOT NULL CONSTRAINT DF_INT_Def_Approval DEFAULT (0),
        BatchSize INT NOT NULL CONSTRAINT DF_INT_Def_Batch DEFAULT (100),
        IsActive BIT NOT NULL CONSTRAINT DF_INT_Def_Active DEFAULT (1)
    );
END;

IF OBJECT_ID('dbo.INT_IntegrationExternalReferences', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationExternalReferences (
        IntegrationExternalReferenceID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_ExternalReferences PRIMARY KEY,
        TenantID INT NULL,
        OrganisationID INT NOT NULL,
        IntegrationConnectionID INT NOT NULL CONSTRAINT FK_INT_ExtRef_Conn REFERENCES dbo.INT_IntegrationConnections(IntegrationConnectionID),
        EntityType NVARCHAR(64) NOT NULL,
        InternalEntityID NVARCHAR(100) NOT NULL,
        ExternalEntityID NVARCHAR(128) NOT NULL,
        ExternalEntityType NVARCHAR(64) NOT NULL,
        ExternalSystemCode NVARCHAR(64) NULL,
        ExternalCompanyCode NVARCHAR(32) NULL,
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        LastSynchronisedDate DATETIME2(3) NOT NULL CONSTRAINT DF_INT_ExtRef_LastSync DEFAULT (SYSUTCDATETIME()),
        ExternalVersion NVARCHAR(64) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_INT_ExtRef_Active DEFAULT (1),
        CONSTRAINT UQ_INT_ExtRef_Scope UNIQUE (OrganisationID, IntegrationConnectionID, EntityType, InternalEntityID, EffectiveFrom)
    );
    CREATE INDEX IX_INT_ExtRef_External ON dbo.INT_IntegrationExternalReferences(OrganisationID, IntegrationConnectionID, EntityType, ExternalEntityID);
END;

IF OBJECT_ID('dbo.INT_IntegrationMappings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationMappings (
        IntegrationMappingID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_Mappings PRIMARY KEY,
        IntegrationDefinitionID INT NOT NULL CONSTRAINT FK_INT_Mappings_Def REFERENCES dbo.INT_IntegrationDefinitions(IntegrationDefinitionID),
        MappingName NVARCHAR(150) NOT NULL,
        MappingVersion INT NOT NULL CONSTRAINT DF_INT_Mappings_Ver DEFAULT (1),
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        IsPublished BIT NOT NULL CONSTRAINT DF_INT_Mappings_Pub DEFAULT (0),
        CreatedBy INT NULL,
        CreatedDate DATETIME2(3) NOT NULL CONSTRAINT DF_INT_Mappings_Created DEFAULT (SYSUTCDATETIME())
    );
END;

IF OBJECT_ID('dbo.INT_IntegrationMappingFields', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationMappingFields (
        IntegrationMappingFieldID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_MappingFields PRIMARY KEY,
        IntegrationMappingID INT NOT NULL CONSTRAINT FK_INT_MappingFields_Map REFERENCES dbo.INT_IntegrationMappings(IntegrationMappingID),
        SourceField NVARCHAR(128) NOT NULL,
        TargetField NVARCHAR(128) NOT NULL,
        DataType NVARCHAR(32) NOT NULL,
        TransformationType INT NOT NULL,
        TransformationConfiguration NVARCHAR(MAX) NULL,
        DefaultValue NVARCHAR(256) NULL,
        IsRequired BIT NOT NULL CONSTRAINT DF_INT_MapFields_Req DEFAULT (0),
        IsSensitive BIT NOT NULL CONSTRAINT DF_INT_MapFields_Sens DEFAULT (0),
        Sequence INT NOT NULL CONSTRAINT DF_INT_MapFields_Seq DEFAULT (0)
    );
END;

IF OBJECT_ID('dbo.INT_IntegrationJobs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationJobs (
        IntegrationJobID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_Jobs PRIMARY KEY,
        IntegrationDefinitionID INT NULL,
        OrganisationID INT NOT NULL,
        CorrelationID NVARCHAR(64) NOT NULL,
        IdempotencyKey NVARCHAR(200) NOT NULL,
        TriggerType NVARCHAR(32) NOT NULL,
        RequestedBy INT NULL,
        Status INT NOT NULL,
        Priority INT NOT NULL CONSTRAINT DF_INT_Jobs_Priority DEFAULT (5),
        RequestedDate DATETIME2(3) NOT NULL CONSTRAINT DF_INT_Jobs_Req DEFAULT (SYSUTCDATETIME()),
        ScheduledDate DATETIME2(3) NULL,
        StartedDate DATETIME2(3) NULL,
        CompletedDate DATETIME2(3) NULL,
        TotalRecords INT NOT NULL CONSTRAINT DF_INT_Jobs_Total DEFAULT (0),
        SuccessfulRecords INT NOT NULL CONSTRAINT DF_INT_Jobs_Succ DEFAULT (0),
        FailedRecords INT NOT NULL CONSTRAINT DF_INT_Jobs_Fail DEFAULT (0),
        RetryCount INT NOT NULL CONSTRAINT DF_INT_Jobs_Retry DEFAULT (0),
        NextRetryDate DATETIME2(3) NULL,
        LeaseOwner NVARCHAR(128) NULL,
        LeaseExpiresAt DATETIME2(3) NULL,
        ErrorSummary NVARCHAR(2000) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_INT_Jobs_Org_Idempotency UNIQUE (OrganisationID, IdempotencyKey)
    );
    CREATE INDEX IX_INT_Jobs_Queue ON dbo.INT_IntegrationJobs(Status, Priority, NextRetryDate, RequestedDate);
END;

IF OBJECT_ID('dbo.INT_IntegrationJobItems', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationJobItems (
        IntegrationJobItemID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_JobItems PRIMARY KEY,
        IntegrationJobID INT NOT NULL CONSTRAINT FK_INT_JobItems_Job REFERENCES dbo.INT_IntegrationJobs(IntegrationJobID),
        InternalEntityID NVARCHAR(100) NOT NULL,
        ExternalEntityID NVARCHAR(128) NULL,
        OperationType NVARCHAR(64) NOT NULL,
        IdempotencyKey NVARCHAR(200) NOT NULL,
        Status INT NOT NULL,
        AttemptCount INT NOT NULL CONSTRAINT DF_INT_JobItems_Attempts DEFAULT (0),
        RequestReference NVARCHAR(256) NULL,
        ResponseReference NVARCHAR(256) NULL,
        ExternalTransactionID NVARCHAR(128) NULL,
        ExternalDocumentNumber NVARCHAR(128) NULL,
        ErrorCode NVARCHAR(64) NULL,
        ErrorMessage NVARCHAR(1000) NULL,
        ProcessedDate DATETIME2(3) NULL
    );
END;

IF OBJECT_ID('dbo.INT_IntegrationSyncCheckpoints', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationSyncCheckpoints (
        IntegrationSyncCheckpointID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_SyncCheckpoints PRIMARY KEY,
        IntegrationDefinitionID INT NOT NULL CONSTRAINT FK_INT_Checkpoints_Def REFERENCES dbo.INT_IntegrationDefinitions(IntegrationDefinitionID),
        LastSuccessfulSyncDate DATETIME2(3) NOT NULL,
        ExternalCursor NVARCHAR(256) NULL,
        Watermark NVARCHAR(256) NULL,
        CheckpointVersion INT NOT NULL CONSTRAINT DF_INT_Checkpoints_Ver DEFAULT (1),
        LastProcessedExternalID NVARCHAR(128) NULL
    );
END;

IF OBJECT_ID('dbo.INT_IntegrationSchedules', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationSchedules (
        IntegrationScheduleID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_Schedules PRIMARY KEY,
        IntegrationDefinitionID INT NOT NULL CONSTRAINT FK_INT_Schedules_Def REFERENCES dbo.INT_IntegrationDefinitions(IntegrationDefinitionID),
        ScheduleType NVARCHAR(32) NOT NULL,
        CronExpression NVARCHAR(100) NULL,
        TimeZone NVARCHAR(100) NOT NULL CONSTRAINT DF_INT_Schedules_TZ DEFAULT ('Indian/Maldives'),
        NextExecutionDate DATETIME2(3) NULL,
        LastExecutionDate DATETIME2(3) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_INT_Schedules_Active DEFAULT (1)
    );
END;

IF OBJECT_ID('dbo.INT_FinanceCostCentres', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_FinanceCostCentres (
        CostCentreID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_FinanceCostCentres PRIMARY KEY,
        OrganisationID INT NOT NULL,
        CostCentreCode NVARCHAR(64) NOT NULL,
        CostCentreName NVARCHAR(200) NOT NULL,
        ExternalCostCentreCode NVARCHAR(64) NOT NULL,
        CompanyCode NVARCHAR(32) NOT NULL,
        ControllingArea NVARCHAR(32) NOT NULL CONSTRAINT DF_INT_CC_CtrlArea DEFAULT (''),
        ParentCostCentreID INT NULL,
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_INT_CC_Active DEFAULT (1),
        CONSTRAINT UQ_INT_FinanceCostCentres_Code UNIQUE (OrganisationID, CompanyCode, CostCentreCode, EffectiveFrom)
    );
END;

IF OBJECT_ID('dbo.INT_JobCostCentreAllocations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_JobCostCentreAllocations (
        JobCostCentreAllocationID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_JobCostCentreAllocations PRIMARY KEY,
        JobID INT NOT NULL,
        CostCentreID INT NOT NULL CONSTRAINT FK_INT_JobCC_CC REFERENCES dbo.INT_FinanceCostCentres(CostCentreID),
        AllocationPercentage DECIMAL(5,2) NOT NULL,
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        IsPrimary BIT NOT NULL CONSTRAINT DF_INT_JobCC_Primary DEFAULT (0),
        IsActive BIT NOT NULL CONSTRAINT DF_INT_JobCC_Active DEFAULT (1)
    );
END;

IF OBJECT_ID('dbo.INT_PayrollCostCentreAllocations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_PayrollCostCentreAllocations (
        PayrollCostCentreAllocationID BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_PayrollCostCentreAllocations PRIMARY KEY,
        PayrollRunID INT NOT NULL,
        JobID INT NOT NULL,
        CostCentreID INT NOT NULL,
        CostCentreCode NVARCHAR(64) NOT NULL,
        AllocationPercentage DECIMAL(5,2) NOT NULL,
        AllocatedAmount DECIMAL(18,4) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        SnapshotDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_INT_PayCC_Snap DEFAULT (SYSUTCDATETIME())
    );
END;

IF OBJECT_ID('dbo.INT_PayrollGLMappings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_PayrollGLMappings (
        PayrollGLMappingID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_PayrollGLMappings PRIMARY KEY,
        OrganisationID INT NOT NULL,
        IntegrationConnectionID INT NOT NULL CONSTRAINT FK_INT_GLMap_Conn REFERENCES dbo.INT_IntegrationConnections(IntegrationConnectionID),
        PayrollComponentCode NVARCHAR(64) NOT NULL,
        PayrollComponentType NVARCHAR(40) NOT NULL,
        CompanyCode NVARCHAR(32) NOT NULL,
        ChartOfAccounts NVARCHAR(32) NOT NULL,
        DebitGLAccount NVARCHAR(32) NULL,
        CreditGLAccount NVARCHAR(32) NULL,
        CostCentreRequired BIT NOT NULL CONSTRAINT DF_INT_GLMap_CCReq DEFAULT (0),
        PostingRule NVARCHAR(128) NULL,
        IsApprovedByFinance BIT NOT NULL CONSTRAINT DF_INT_GLMap_Approved DEFAULT (0),
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_INT_GLMap_Active DEFAULT (1)
    );
END;

IF OBJECT_ID('dbo.INT_PayrollIntegrationBatches', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_PayrollIntegrationBatches (
        PayrollIntegrationBatchID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_PayrollBatches PRIMARY KEY,
        PayrollRunID INT NOT NULL,
        OrganisationID INT NOT NULL,
        IntegrationConnectionID INT NOT NULL CONSTRAINT FK_INT_PayBatch_Conn REFERENCES dbo.INT_IntegrationConnections(IntegrationConnectionID),
        CompanyCode NVARCHAR(32) NOT NULL,
        FiscalYear INT NOT NULL,
        PostingPeriod INT NOT NULL,
        DocumentDate DATE NOT NULL,
        PostingDate DATE NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        PostingPurpose NVARCHAR(40) NOT NULL CONSTRAINT DF_INT_PayBatch_Purpose DEFAULT ('RegularPayroll'),
        MappingVersion INT NOT NULL CONSTRAINT DF_INT_PayBatch_MapVer DEFAULT (1),
        SnapshotHash NVARCHAR(64) NOT NULL,
        IdempotencyKey NVARCHAR(200) NOT NULL,
        TotalDebit DECIMAL(18,4) NOT NULL,
        TotalCredit DECIMAL(18,4) NOT NULL,
        PostingStatus INT NOT NULL,
        PreparedBy INT NOT NULL,
        ApprovedBy INT NULL,
        ApprovedDate DATETIME2(3) NULL,
        CreatedDate DATETIME2(3) NOT NULL CONSTRAINT DF_INT_PayBatch_Created DEFAULT (SYSUTCDATETIME()),
        PostedDate DATETIME2(3) NULL,
        ExternalDocumentNumber NVARCHAR(128) NULL,
        ExternalDocumentReference NVARCHAR(200) NULL,
        CONSTRAINT UQ_INT_PayBatch_Idempotency UNIQUE (OrganisationID, IdempotencyKey),
        CONSTRAINT CK_INT_PayBatch_Balanced CHECK (TotalDebit = TotalCredit)
    );
END;

IF OBJECT_ID('dbo.INT_PayrollIntegrationBatchLines', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_PayrollIntegrationBatchLines (
        PayrollIntegrationBatchLineID BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_PayrollBatchLines PRIMARY KEY,
        PayrollIntegrationBatchID INT NOT NULL CONSTRAINT FK_INT_PayLines_Batch REFERENCES dbo.INT_PayrollIntegrationBatches(PayrollIntegrationBatchID),
        PayrollComponentCode NVARCHAR(64) NOT NULL,
        GLAccount NVARCHAR(32) NOT NULL,
        CostCentreCode NVARCHAR(64) NULL,
        ProfitCentreCode NVARCHAR(64) NULL,
        DebitAmount DECIMAL(18,4) NOT NULL CONSTRAINT DF_INT_PayLines_Dr DEFAULT (0),
        CreditAmount DECIMAL(18,4) NOT NULL CONSTRAINT DF_INT_PayLines_Cr DEFAULT (0),
        CurrencyCode NVARCHAR(8) NOT NULL,
        ExternalPersonnelNumber NVARCHAR(64) NULL,
        AssignmentReference NVARCHAR(128) NULL,
        LineDescription NVARCHAR(250) NOT NULL,
        SourceRecordReference NVARCHAR(128) NULL
    );
END;

IF OBJECT_ID('dbo.INT_PayrollIntegrationDocuments', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_PayrollIntegrationDocuments (
        PayrollIntegrationDocumentID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_PayrollDocs PRIMARY KEY,
        PayrollIntegrationBatchID INT NOT NULL CONSTRAINT FK_INT_PayDocs_Batch REFERENCES dbo.INT_PayrollIntegrationBatches(PayrollIntegrationBatchID),
        CompanyCode NVARCHAR(32) NOT NULL,
        FiscalYear INT NOT NULL,
        SAPAccountingDocumentNumber NVARCHAR(128) NOT NULL,
        ExternalTransactionReference NVARCHAR(200) NOT NULL,
        DocumentType NVARCHAR(16) NOT NULL CONSTRAINT DF_INT_PayDocs_Type DEFAULT ('SA'),
        PostingDate DATE NOT NULL,
        DocumentAmount DECIMAL(18,4) NOT NULL,
        DocumentCurrency NVARCHAR(8) NOT NULL,
        ReversalReference NVARCHAR(128) NULL,
        ConfirmationStatus NVARCHAR(40) NOT NULL,
        IsSimulated BIT NOT NULL CONSTRAINT DF_INT_PayDocs_Sim DEFAULT (0)
    );
END;

IF OBJECT_ID('dbo.INT_IntegrationReconciliations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationReconciliations (
        IntegrationReconciliationID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_Reconciliations PRIMARY KEY,
        OrganisationID INT NOT NULL,
        IntegrationDefinitionID INT NULL,
        IntegrationJobID INT NULL,
        PayrollIntegrationBatchID INT NULL,
        SourceRecordCount INT NOT NULL,
        TargetRecordCount INT NOT NULL,
        SourceTotal DECIMAL(18,4) NOT NULL,
        TargetTotal DECIMAL(18,4) NOT NULL,
        DifferenceAmount DECIMAL(18,4) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        ReconciliationStatus INT NOT NULL,
        ReconciliationDate DATETIME2(3) NOT NULL CONSTRAINT DF_INT_Rec_Date DEFAULT (SYSUTCDATETIME()),
        ReviewedBy INT NULL,
        ReviewedDate DATETIME2(3) NULL,
        Comments NVARCHAR(1000) NULL
    );
END;

IF OBJECT_ID('dbo.INT_IntegrationConflicts', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationConflicts (
        IntegrationConflictID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_Conflicts PRIMARY KEY,
        OrganisationID INT NOT NULL,
        EntityType NVARCHAR(64) NOT NULL,
        InternalEntityID NVARCHAR(100) NOT NULL,
        FieldName NVARCHAR(128) NOT NULL,
        SourceValue NVARCHAR(500) NULL,
        TargetValue NVARCHAR(500) NULL,
        FieldOwner NVARCHAR(32) NOT NULL,
        IsResolved BIT NOT NULL CONSTRAINT DF_INT_Conflicts_Res DEFAULT (0),
        ResolutionDecision NVARCHAR(256) NULL,
        DetectedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_INT_Conflicts_Det DEFAULT (SYSUTCDATETIME())
    );
END;

IF OBJECT_ID('dbo.INT_IntegrationDeadLetters', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationDeadLetters (
        IntegrationDeadLetterID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_DeadLetters PRIMARY KEY,
        OrganisationID INT NOT NULL,
        IntegrationJobID INT NOT NULL,
        IdempotencyKey NVARCHAR(200) NOT NULL,
        FailureCategory INT NOT NULL,
        ErrorSummary NVARCHAR(2000) NOT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_INT_DL_Created DEFAULT (SYSUTCDATETIME()),
        IsResolved BIT NOT NULL CONSTRAINT DF_INT_DL_Res DEFAULT (0)
    );
END;

IF OBJECT_ID('dbo.INT_IntegrationOutbox', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationOutbox (
        OutboxMessageID BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_Outbox PRIMARY KEY,
        OrganisationID INT NOT NULL,
        EventType NVARCHAR(100) NOT NULL,
        CorrelationID NVARCHAR(64) NOT NULL,
        PayloadJson NVARCHAR(MAX) NOT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_INT_Outbox_Created DEFAULT (SYSUTCDATETIME()),
        ProcessedAtUtc DATETIME2(3) NULL
    );
    CREATE INDEX IX_INT_Outbox_Unprocessed ON dbo.INT_IntegrationOutbox(ProcessedAtUtc, CreatedAtUtc);
END;

IF OBJECT_ID('dbo.INT_IntegrationInbox', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INT_IntegrationInbox (
        InboxMessageID BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_INT_Inbox PRIMARY KEY,
        OrganisationID INT NOT NULL,
        ExternalMessageID NVARCHAR(200) NOT NULL,
        SourceSystem NVARCHAR(64) NOT NULL,
        ReceivedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_INT_Inbox_Received DEFAULT (SYSUTCDATETIME()),
        ProcessedAtUtc DATETIME2(3) NULL,
        CONSTRAINT UQ_INT_Inbox_Dedup UNIQUE (OrganisationID, SourceSystem, ExternalMessageID)
    );
END;
