using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations
{
    [DbContext(typeof(HrmTeContext))]
    [Migration("20261203120000_EnterprisePayrollAdjustmentEngine")]
    public sealed class EnterprisePayrollAdjustmentEngine : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
-- 1. Extend existing PAY_PayrollAdjustments additively (preserving all existing financial records)
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'AdjustmentCode') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD AdjustmentCode NVARCHAR(60) NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'OriginType') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD OriginType INT NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_OriginType DEFAULT (2);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'Direction') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD Direction INT NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_Direction DEFAULT (1);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'CalculationMethod') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD CalculationMethod INT NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_CalculationMethod DEFAULT (4);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'Strategy') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD Strategy INT NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_Strategy DEFAULT (1);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'Status') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD Status INT NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_Status DEFAULT (6);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'OriginalPayrollPeriodId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD OriginalPayrollPeriodId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'TargetPayrollPeriodId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD TargetPayrollPeriodId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'EffectiveFrom') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD EffectiveFrom DATE NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'EffectiveTo') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD EffectiveTo DATE NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'Rate') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD Rate DECIMAL(18,4) NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_Rate DEFAULT (0);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'Quantity') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD Quantity DECIMAL(18,4) NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_Quantity DEFAULT (1);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'OriginalCalculatedAmount') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD OriginalCalculatedAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_OriginalCalculatedAmount DEFAULT (0);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'ManualAdjustmentAmount') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD ManualAdjustmentAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_ManualAdjustmentAmount DEFAULT (0);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'FinalPayableAmount') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD FinalPayableAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_FinalPayableAmount DEFAULT (0);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'IsTaxable') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD IsTaxable BIT NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_IsTaxable DEFAULT (1);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'IsPensionable') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD IsPensionable BIT NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_IsPensionable DEFAULT (0);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'PolicyOverrideRequested') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD PolicyOverrideRequested BIT NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_PolicyOverrideRequested DEFAULT (0);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'PolicyOverrideApprovedByUserId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD PolicyOverrideApprovedByUserId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'AdjustmentReasonId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD AdjustmentReasonId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'ReasonText') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD ReasonText NVARCHAR(300) NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'Remarks') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD Remarks NVARCHAR(1000) NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'SupportingDocumentRef') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD SupportingDocumentRef NVARCHAR(500) NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'OriginalPayrollLineId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD OriginalPayrollLineId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'OriginalAdjustmentId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD OriginalAdjustmentId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'RemunerationRevisionId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD RemunerationRevisionId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'IdempotencyKey') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD IdempotencyKey NVARCHAR(160) NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'RiskLevel') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD RiskLevel INT NOT NULL CONSTRAINT DF_PAY_PayrollAdjustments_RiskLevel DEFAULT (1);
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'PolicyVersion') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD PolicyVersion NVARCHAR(40) NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'DivisionStructureId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD DivisionStructureId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'CreatedByUserId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD CreatedByUserId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'SubmittedByUserId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD SubmittedByUserId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'SubmittedAtUtc') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD SubmittedAtUtc DATETIME2 NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'VerifiedByUserId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD VerifiedByUserId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'VerifiedAtUtc') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD VerifiedAtUtc DATETIME2 NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'RejectedByUserId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD RejectedByUserId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'RejectedAtUtc') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD RejectedAtUtc DATETIME2 NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'RejectionReason') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD RejectionReason NVARCHAR(500) NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'ReversedByUserId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD ReversedByUserId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'ReversedAtUtc') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD ReversedAtUtc DATETIME2 NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'UpdatedAtUtc') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD UpdatedAtUtc DATETIME2 NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'OperationLogId') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD OperationLogId INT NULL;
IF COL_LENGTH('dbo.PAY_PayrollAdjustments', 'RowVersion') IS NULL
    ALTER TABLE dbo.PAY_PayrollAdjustments ADD RowVersion ROWVERSION NOT NULL;
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PAY_PayrollAdjustments_Org_Status_TargetPeriod' AND object_id = OBJECT_ID('dbo.PAY_PayrollAdjustments'))
    CREATE NONCLUSTERED INDEX IX_PAY_PayrollAdjustments_Org_Status_TargetPeriod ON dbo.PAY_PayrollAdjustments (OrganisationId, Status, TargetPayrollPeriodId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PAY_PayrollAdjustments_Org_Individual_Component' AND object_id = OBJECT_ID('dbo.PAY_PayrollAdjustments'))
    CREATE NONCLUSTERED INDEX IX_PAY_PayrollAdjustments_Org_Individual_Component ON dbo.PAY_PayrollAdjustments (OrganisationId, IndividualId, ComponentCode);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_PAY_PayrollAdjustments_Org_IdempotencyKey' AND object_id = OBJECT_ID('dbo.PAY_PayrollAdjustments'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_PAY_PayrollAdjustments_Org_IdempotencyKey ON dbo.PAY_PayrollAdjustments (OrganisationId, IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;

-- 2. PAY_ComponentPeriodPolicies
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PAY_ComponentPeriodPolicies')
BEGIN
    CREATE TABLE dbo.PAY_ComponentPeriodPolicies (
        PayComponentPeriodPolicyId INT IDENTITY(1,1) NOT NULL,
        OrganisationId INT NOT NULL,
        ComponentCode NVARCHAR(50) NOT NULL,
        PolicyName NVARCHAR(150) NOT NULL,
        PeriodType INT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_PeriodType DEFAULT (1),
        StartDayOfMonth INT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_StartDay DEFAULT (1),
        EndDayOfMonth INT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_EndDay DEFAULT (0),
        StartMonthOffset INT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_StartOffset DEFAULT (0),
        EndMonthOffset INT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_EndOffset DEFAULT (0),
        CutoffDayOfMonth INT NULL,
        CutoffMonthOffset INT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_CutoffOffset DEFAULT (0),
        AdjustmentPeriodMonthOffset INT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_AdjOffset DEFAULT (0),
        BoundaryInclusivity INT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_Inclusivity DEFAULT (1),
        UseActualAttendanceRecords BIT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_AttRec DEFAULT (0),
        ValidateContiguousPeriods BIT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_Contiguous DEFAULT (1),
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_IsActive DEFAULT (1),
        PolicyVersion NVARCHAR(40) NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_Version DEFAULT ('1.0'),
        CreatedByUserId INT NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_PAY_ComponentPeriodPolicies_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2 NULL,
        OperationLogId INT NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_PAY_ComponentPeriodPolicies PRIMARY KEY CLUSTERED (PayComponentPeriodPolicyId),
        CONSTRAINT FK_PAY_ComponentPeriodPolicies_Organisations FOREIGN KEY (OrganisationId) REFERENCES dbo.Organisations (BusinessEntityID)
    );
    CREATE NONCLUSTERED INDEX IX_PAY_ComponentPeriodPolicies_Org_Comp_Eff ON dbo.PAY_ComponentPeriodPolicies (OrganisationId, ComponentCode, EffectiveFrom, EffectiveTo);
END;

-- 3. PAY_ComponentPolicies
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PAY_ComponentPolicies')
BEGIN
    CREATE TABLE dbo.PAY_ComponentPolicies (
        PayComponentPolicyId INT IDENTITY(1,1) NOT NULL,
        OrganisationId INT NOT NULL,
        ComponentCode NVARCHAR(50) NOT NULL,
        ComponentName NVARCHAR(150) NOT NULL,
        ComponentType INT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Type DEFAULT (2),
        DefaultCalculationMethod INT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Method DEFAULT (1),
        DefaultSalaryStrategy INT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Strategy DEFAULT (1),
        IsPensionable BIT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Pension DEFAULT (0),
        IsTaxable BIT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Tax DEFAULT (1),
        IsProratable BIT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Prorate DEFAULT (1),
        IsAttendanceBased BIT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Att DEFAULT (0),
        AllowManualAdjustment BIT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Manual DEFAULT (1),
        AllowPolicyOverride BIT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Override DEFAULT (0),
        MinorAdjustmentThreshold DECIMAL(18,2) NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Minor DEFAULT (500),
        MajorAdjustmentThreshold DECIMAL(18,2) NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Major DEFAULT (5000),
        RequireSecondApprovalAboveMajor BIT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_SecondApproval DEFAULT (1),
        RoundingMode INT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_RoundingMode DEFAULT (1),
        RoundingPrecision INT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_RoundingPrec DEFAULT (2),
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_IsActive DEFAULT (1),
        PolicyVersion NVARCHAR(40) NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_Version DEFAULT ('1.0'),
        CreatedByUserId INT NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_PAY_ComponentPolicies_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2 NULL,
        OperationLogId INT NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_PAY_ComponentPolicies PRIMARY KEY CLUSTERED (PayComponentPolicyId),
        CONSTRAINT FK_PAY_ComponentPolicies_Organisations FOREIGN KEY (OrganisationId) REFERENCES dbo.Organisations (BusinessEntityID)
    );
    CREATE NONCLUSTERED INDEX IX_PAY_ComponentPolicies_Org_Comp_Eff ON dbo.PAY_ComponentPolicies (OrganisationId, ComponentCode, EffectiveFrom);
END;

-- 4. PAY_EmployeeRemunerationHistories
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PAY_EmployeeRemunerationHistories')
BEGIN
    CREATE TABLE dbo.PAY_EmployeeRemunerationHistories (
        EmployeeRemunerationHistoryId INT IDENTITY(1,1) NOT NULL,
        OrganisationId INT NOT NULL,
        DivisionStructureId INT NULL,
        IndividualId INT NOT NULL,
        JobId INT NOT NULL,
        PositionId INT NULL,
        PositionMatrixId INT NULL,
        JobMatrixId INT NULL,
        StepNumber INT NULL,
        GradeCode NVARCHAR(50) NULL,
        ComponentCode NVARCHAR(50) NOT NULL,
        ComponentName NVARCHAR(150) NOT NULL,
        ComponentType INT NOT NULL CONSTRAINT DF_PAY_EmpRemHist_CompType DEFAULT (1),
        Rate DECIMAL(18,4) NOT NULL,
        RateType INT NOT NULL CONSTRAINT DF_PAY_EmpRemHist_RateType DEFAULT (1),
        CurrencyTypeId INT NOT NULL CONSTRAINT DF_PAY_EmpRemHist_Currency DEFAULT (1),
        IsPensionable BIT NOT NULL CONSTRAINT DF_PAY_EmpRemHist_Pension DEFAULT (0),
        IsTaxable BIT NOT NULL CONSTRAINT DF_PAY_EmpRemHist_Tax DEFAULT (1),
        IsProratable BIT NOT NULL CONSTRAINT DF_PAY_EmpRemHist_Prorate DEFAULT (1),
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_PAY_EmpRemHist_IsActive DEFAULT (1),
        SourceType INT NOT NULL CONSTRAINT DF_PAY_EmpRemHist_SourceType DEFAULT (8),
        SourceReference NVARCHAR(160) NULL,
        SourceEntityId INT NULL,
        Remarks NVARCHAR(500) NULL,
        CreatedByUserId INT NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_PAY_EmpRemHist_CreatedAt DEFAULT (SYSUTCDATETIME()),
        OperationLogId INT NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_PAY_EmployeeRemunerationHistories PRIMARY KEY CLUSTERED (EmployeeRemunerationHistoryId),
        CONSTRAINT FK_PAY_EmpRemHist_Organisations FOREIGN KEY (OrganisationId) REFERENCES dbo.Organisations (BusinessEntityID)
    );
    CREATE NONCLUSTERED INDEX IX_PAY_EmpRemHist_Org_Ind_Job_Comp ON dbo.PAY_EmployeeRemunerationHistories (OrganisationId, IndividualId, JobId, ComponentCode, EffectiveFrom);
    CREATE UNIQUE NONCLUSTERED INDEX UX_PAY_EmpRemHist_ActiveOpen ON dbo.PAY_EmployeeRemunerationHistories (OrganisationId, JobId, ComponentCode, IsActive) WHERE IsActive = 1 AND EffectiveTo IS NULL;
END;

-- 5. PAY_RemunerationRevisions
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PAY_RemunerationRevisions')
BEGIN
    CREATE TABLE dbo.PAY_RemunerationRevisions (
        RemunerationRevisionId INT IDENTITY(1,1) NOT NULL,
        OrganisationId INT NOT NULL,
        DivisionStructureId INT NULL,
        IndividualId INT NOT NULL,
        JobId INT NOT NULL,
        PreviousJobId INT NULL,
        PreviousPositionId INT NULL,
        NewPositionId INT NULL,
        PreviousStepNumber INT NULL,
        NewStepNumber INT NULL,
        RevisionCode NVARCHAR(60) NOT NULL,
        SourceType INT NOT NULL,
        SourceReference NVARCHAR(160) NOT NULL,
        SourceEntityId INT NULL,
        EffectiveDate DATE NOT NULL,
        IsApprovedSourceTransaction BIT NOT NULL CONSTRAINT DF_PAY_RemRev_Approved DEFAULT (0),
        Status INT NOT NULL CONSTRAINT DF_PAY_RemRev_Status DEFAULT (1),
        Summary NVARCHAR(500) NULL,
        IdempotencyKey NVARCHAR(160) NOT NULL,
        CreatedByUserId INT NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_PAY_RemRev_CreatedAt DEFAULT (SYSUTCDATETIME()),
        EvaluatedAtUtc DATETIME2 NULL,
        OperationLogId INT NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_PAY_RemunerationRevisions PRIMARY KEY CLUSTERED (RemunerationRevisionId),
        CONSTRAINT FK_PAY_RemRev_Organisations FOREIGN KEY (OrganisationId) REFERENCES dbo.Organisations (BusinessEntityID)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_PAY_RemRev_Org_Idempotency ON dbo.PAY_RemunerationRevisions (OrganisationId, IdempotencyKey);
    CREATE NONCLUSTERED INDEX IX_PAY_RemRev_Org_Ind_Eff ON dbo.PAY_RemunerationRevisions (OrganisationId, IndividualId, EffectiveDate);
END;

-- 6. PAY_RemunerationRevisionItems
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PAY_RemunerationRevisionItems')
BEGIN
    CREATE TABLE dbo.PAY_RemunerationRevisionItems (
        RemunerationRevisionItemId INT IDENTITY(1,1) NOT NULL,
        RemunerationRevisionId INT NOT NULL,
        ComponentCode NVARCHAR(50) NOT NULL,
        ComponentName NVARCHAR(150) NOT NULL,
        ComponentType INT NOT NULL,
        RateType INT NOT NULL CONSTRAINT DF_PAY_RemRevItems_RateType DEFAULT (1),
        PreviousRate DECIMAL(18,4) NOT NULL,
        NewRate DECIMAL(18,4) NOT NULL,
        RateDelta DECIMAL(18,4) NOT NULL,
        WasEligible BIT NOT NULL,
        IsEligible BIT NOT NULL,
        IsPensionable BIT NOT NULL,
        IsTaxable BIT NOT NULL,
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        CONSTRAINT PK_PAY_RemunerationRevisionItems PRIMARY KEY CLUSTERED (RemunerationRevisionItemId),
        CONSTRAINT FK_PAY_RemRevItems_Revisions FOREIGN KEY (RemunerationRevisionId) REFERENCES dbo.PAY_RemunerationRevisions (RemunerationRevisionId) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX IX_PAY_RemRevItems_Rev_Comp ON dbo.PAY_RemunerationRevisionItems (RemunerationRevisionId, ComponentCode);
END;

-- 7. PAY_PayrollAdjustmentDetails
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PAY_PayrollAdjustmentDetails')
BEGIN
    CREATE TABLE dbo.PAY_PayrollAdjustmentDetails (
        PayrollAdjustmentDetailId INT IDENTITY(1,1) NOT NULL,
        PayrollAdjustmentId INT NOT NULL,
        SegmentOrder INT NOT NULL,
        SegmentStart DATE NOT NULL,
        SegmentEnd DATE NOT NULL,
        PeriodTotalDays INT NOT NULL,
        SegmentDays INT NOT NULL,
        EligibleAttendedDays INT NULL,
        PreviousRate DECIMAL(18,4) NOT NULL,
        RevisedRate DECIMAL(18,4) NOT NULL,
        PreviousEntitlement DECIMAL(18,2) NOT NULL,
        RevisedEntitlement DECIMAL(18,2) NOT NULL,
        PreviouslyRecognisedAmount DECIMAL(18,2) NOT NULL,
        SegmentAdjustmentAmount DECIMAL(18,2) NOT NULL,
        PensionDelta DECIMAL(18,2) NOT NULL,
        TaxDelta DECIMAL(18,2) NOT NULL,
        FormulaDescription NVARCHAR(500) NULL,
        PolicyVersion NVARCHAR(40) NULL,
        CONSTRAINT PK_PAY_PayrollAdjustmentDetails PRIMARY KEY CLUSTERED (PayrollAdjustmentDetailId),
        CONSTRAINT FK_PAY_AdjDetails_Adjustments FOREIGN KEY (PayrollAdjustmentId) REFERENCES dbo.PAY_PayrollAdjustments (PayrollAdjustmentId) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX IX_PAY_AdjDetails_Adj_Order ON dbo.PAY_PayrollAdjustmentDetails (PayrollAdjustmentId, SegmentOrder);
END;

-- 8. PAY_AdjustmentReasons
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PAY_AdjustmentReasons')
BEGIN
    CREATE TABLE dbo.PAY_AdjustmentReasons (
        AdjustmentReasonId INT IDENTITY(1,1) NOT NULL,
        OrganisationId INT NOT NULL,
        ReasonCode NVARCHAR(50) NOT NULL,
        ReasonName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NULL,
        ApplicableOrigin INT NOT NULL CONSTRAINT DF_PAY_AdjReasons_Origin DEFAULT (2),
        DefaultRiskLevel INT NOT NULL CONSTRAINT DF_PAY_AdjReasons_Risk DEFAULT (1),
        RequiresSupportingDocument BIT NOT NULL CONSTRAINT DF_PAY_AdjReasons_Doc DEFAULT (0),
        RequiresSecondApproval BIT NOT NULL CONSTRAINT DF_PAY_AdjReasons_Second DEFAULT (0),
        IsActive BIT NOT NULL CONSTRAINT DF_PAY_AdjReasons_Active DEFAULT (1),
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_PAY_AdjReasons_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_PAY_AdjustmentReasons PRIMARY KEY CLUSTERED (AdjustmentReasonId),
        CONSTRAINT FK_PAY_AdjReasons_Organisations FOREIGN KEY (OrganisationId) REFERENCES dbo.Organisations (BusinessEntityID)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_PAY_AdjReasons_Org_Code ON dbo.PAY_AdjustmentReasons (OrganisationId, ReasonCode);
END;

-- 9. PAY_PayrollAdjustmentApprovals
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PAY_PayrollAdjustmentApprovals')
BEGIN
    CREATE TABLE dbo.PAY_PayrollAdjustmentApprovals (
        PayrollAdjustmentApprovalId INT IDENTITY(1,1) NOT NULL,
        PayrollAdjustmentId INT NOT NULL,
        OrganisationId INT NOT NULL,
        ApprovalStep INT NOT NULL CONSTRAINT DF_PAY_AdjApprovals_Step DEFAULT (1),
        Action NVARCHAR(50) NOT NULL,
        FromStatus INT NOT NULL,
        ToStatus INT NOT NULL,
        ActorUserId INT NOT NULL,
        ActorName NVARCHAR(150) NULL,
        Comment NVARCHAR(1000) NULL,
        ActionAtUtc DATETIME2 NOT NULL CONSTRAINT DF_PAY_AdjApprovals_ActionAt DEFAULT (SYSUTCDATETIME()),
        IpAddress NVARCHAR(50) NULL,
        CONSTRAINT PK_PAY_PayrollAdjustmentApprovals PRIMARY KEY CLUSTERED (PayrollAdjustmentApprovalId),
        CONSTRAINT FK_PAY_AdjApprovals_Adjustments FOREIGN KEY (PayrollAdjustmentId) REFERENCES dbo.PAY_PayrollAdjustments (PayrollAdjustmentId) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX IX_PAY_AdjApprovals_Adj_At ON dbo.PAY_PayrollAdjustmentApprovals (PayrollAdjustmentId, ActionAtUtc);
END;

-- 10. PAY_PayrollCalculationSnapshots
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PAY_PayrollCalculationSnapshots')
BEGIN
    CREATE TABLE dbo.PAY_PayrollCalculationSnapshots (
        PayrollCalculationSnapshotId INT IDENTITY(1,1) NOT NULL,
        OrganisationId INT NOT NULL,
        PayrollRunId INT NULL,
        PayrollPeriodId INT NULL,
        PayrollAdjustmentId INT NULL,
        IndividualId INT NOT NULL,
        JobId INT NOT NULL,
        SnapshotType NVARCHAR(60) NOT NULL,
        PolicyVersion NVARCHAR(40) NOT NULL CONSTRAINT DF_PAY_CalcSnap_Version DEFAULT ('1.0'),
        ContentHash NVARCHAR(128) NOT NULL,
        InputsJson NVARCHAR(MAX) NOT NULL,
        OutputsJson NVARCHAR(MAX) NOT NULL,
        IsFinalised BIT NOT NULL CONSTRAINT DF_PAY_CalcSnap_Finalised DEFAULT (0),
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_PAY_CalcSnap_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedByUserId INT NULL,
        CONSTRAINT PK_PAY_PayrollCalculationSnapshots PRIMARY KEY CLUSTERED (PayrollCalculationSnapshotId)
    );
    CREATE NONCLUSTERED INDEX IX_PAY_CalcSnap_Org_Run_Ind ON dbo.PAY_PayrollCalculationSnapshots (OrganisationId, PayrollRunId, IndividualId);
    CREATE NONCLUSTERED INDEX IX_PAY_CalcSnap_Org_Adj ON dbo.PAY_PayrollCalculationSnapshots (OrganisationId, PayrollAdjustmentId);
END;

-- 11. PAY_RemunerationChangeOutbox
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'PAY_RemunerationChangeOutbox')
BEGIN
    CREATE TABLE dbo.PAY_RemunerationChangeOutbox (
        OutboxId BIGINT IDENTITY(1,1) NOT NULL,
        OrganisationId INT NOT NULL,
        IndividualId INT NOT NULL,
        JobId INT NOT NULL,
        SourceType INT NOT NULL,
        SourceReference NVARCHAR(160) NOT NULL,
        EffectiveDate DATE NOT NULL,
        PayloadJson NVARCHAR(MAX) NOT NULL,
        IdempotencyKey NVARCHAR(160) NOT NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_PAY_RemOutbox_Status DEFAULT ('Pending'),
        AttemptCount INT NOT NULL CONSTRAINT DF_PAY_RemOutbox_Attempts DEFAULT (0),
        LastError NVARCHAR(1000) NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_PAY_RemOutbox_CreatedAt DEFAULT (SYSUTCDATETIME()),
        ProcessedAtUtc DATETIME2 NULL,
        CONSTRAINT PK_PAY_RemunerationChangeOutbox PRIMARY KEY CLUSTERED (OutboxId)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_PAY_RemOutbox_Org_Idempotency ON dbo.PAY_RemunerationChangeOutbox (OrganisationId, IdempotencyKey);
    CREATE NONCLUSTERED INDEX IX_PAY_RemOutbox_Status_Created ON dbo.PAY_RemunerationChangeOutbox (Status, CreatedAtUtc);
END;
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Non-destructive rollback policy: financial tables and historical columns are preserved.
        }
    }
}
