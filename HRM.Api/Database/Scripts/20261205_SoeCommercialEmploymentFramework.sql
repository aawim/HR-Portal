-- =============================================================================
-- DHR / PeopleAxis Enterprise Commercial Employment & SOE Policy Framework
-- Prefix: EP_ (per HRM.Api/Database/Scripts/TableNaming.md)
-- Additive and idempotent: preserves all existing Civil Service & PF_/PAY_/LT_ tables.
-- =============================================================================

IF OBJECT_ID('dbo.EP_JurisdictionComplianceRules', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_JurisdictionComplianceRules (
        RuleID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_JurisdictionComplianceRules PRIMARY KEY,
        JurisdictionCode NVARCHAR(16) NOT NULL,
        PolicyType INT NOT NULL,
        RuleCode NVARCHAR(64) NOT NULL,
        ParameterKey NVARCHAR(100) NOT NULL,
        ConstraintOperator NVARCHAR(16) NOT NULL,
        RequiredValue DECIMAL(18,4) NOT NULL,
        LegalSourceReference NVARCHAR(300) NOT NULL,
        IsVerifiedRegulatorySource BIT NOT NULL CONSTRAINT DF_EP_JCR_Verified DEFAULT (0),
        IsMandatory BIT NOT NULL CONSTRAINT DF_EP_JCR_Mandatory DEFAULT (1),
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        CONSTRAINT UQ_EP_JCR_Code UNIQUE (JurisdictionCode, RuleCode, EffectiveFrom)
    );
END;

IF OBJECT_ID('dbo.EP_EmploymentRegimes', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_EmploymentRegimes (
        EmploymentRegimeID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_EmploymentRegimes PRIMARY KEY,
        RegimeCode NVARCHAR(64) NOT NULL,
        RegimeName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_EP_Regimes_Active DEFAULT (1),
        CONSTRAINT UQ_EP_EmploymentRegimes_Code UNIQUE (RegimeCode)
    );
END;

IF OBJECT_ID('dbo.EP_OrganisationEmploymentRegimes', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_OrganisationEmploymentRegimes (
        OrganisationEmploymentRegimeID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_OrgRegimes PRIMARY KEY,
        OrganisationID INT NOT NULL,
        LegalEntityID INT NULL,
        OrganisationClassification INT NOT NULL,
        IndustrySector NVARCHAR(100) NULL,
        EmploymentRegimeID INT NOT NULL CONSTRAINT FK_EP_OrgRegimes_Regime REFERENCES dbo.EP_EmploymentRegimes(EmploymentRegimeID),
        JurisdictionCode NVARCHAR(16) NOT NULL CONSTRAINT DF_EP_OrgRegimes_Juris DEFAULT ('MV'),
        IsDefault BIT NOT NULL CONSTRAINT DF_EP_OrgRegimes_Def DEFAULT (0),
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL
    );
END;

IF OBJECT_ID('dbo.EP_EmploymentPolicyFrameworks', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_EmploymentPolicyFrameworks (
        FrameworkID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_PolicyFrameworks PRIMARY KEY,
        OrganisationID INT NOT NULL,
        LegalEntityID INT NULL,
        FrameworkCode NVARCHAR(64) NOT NULL,
        FrameworkName NVARCHAR(200) NOT NULL,
        TemplateSourceCode NVARCHAR(64) NULL,
        Status INT NOT NULL CONSTRAINT DF_EP_FW_Status DEFAULT (1),
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_EP_Frameworks_OrgCode UNIQUE (OrganisationID, FrameworkCode)
    );
END;

IF OBJECT_ID('dbo.EP_EmploymentPolicies', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_EmploymentPolicies (
        PolicyID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_EmploymentPolicies PRIMARY KEY,
        OrganisationID INT NOT NULL,
        LegalEntityID INT NULL,
        FrameworkID INT NULL CONSTRAINT FK_EP_Policies_FW REFERENCES dbo.EP_EmploymentPolicyFrameworks(FrameworkID),
        PolicyCode NVARCHAR(64) NOT NULL,
        PolicyName NVARCHAR(200) NOT NULL,
        PolicyType INT NOT NULL,
        ScopeLevel INT NOT NULL,
        TargetRegime INT NULL,
        TargetBusinessUnitID INT NULL,
        TargetEmployeeCategory NVARCHAR(100) NULL,
        TargetJobID INT NULL,
        TargetContractID INT NULL,
        TargetIndividualID INT NULL,
        JurisdictionCode NVARCHAR(16) NOT NULL CONSTRAINT DF_EP_Pol_Juris DEFAULT ('MV'),
        VersionNumber INT NOT NULL CONSTRAINT DF_EP_Pol_Ver DEFAULT (1),
        Status INT NOT NULL CONSTRAINT DF_EP_Pol_Status DEFAULT (1),
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        ParametersJson NVARCHAR(MAX) NOT NULL,
        CreatedBy INT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_EP_Pol_Created DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_EP_Pol_Updated DEFAULT (SYSUTCDATETIME()),
        RowVersion ROWVERSION NOT NULL
    );
    CREATE INDEX IX_EP_Policies_Resolve ON dbo.EP_EmploymentPolicies(OrganisationID, PolicyType, Status, EffectiveFrom);
END;

IF OBJECT_ID('dbo.EP_EmploymentPolicyExceptions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_EmploymentPolicyExceptions (
        ExceptionID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_PolicyExceptions PRIMARY KEY,
        OrganisationID INT NOT NULL,
        PolicyID INT NOT NULL CONSTRAINT FK_EP_Exceptions_Policy REFERENCES dbo.EP_EmploymentPolicies(PolicyID),
        IndividualID INT NOT NULL,
        JobID INT NULL,
        Reason NVARCHAR(500) NOT NULL,
        OverrideParametersJson NVARCHAR(MAX) NOT NULL,
        ApprovedBy INT NOT NULL,
        ApprovedAtUtc DATETIME2(3) NOT NULL,
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL
    );
END;

IF OBJECT_ID('dbo.EP_EmploymentPolicyResolutionHistories', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_EmploymentPolicyResolutionHistories (
        ResolutionHistoryID BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_PolicyResHist PRIMARY KEY,
        OrganisationID INT NOT NULL,
        IndividualID INT NULL,
        JobID INT NULL,
        PolicyType INT NOT NULL,
        ResolvedPolicyID INT NULL,
        PolicyVersion INT NOT NULL,
        EffectiveDate DATE NOT NULL,
        ResolutionExplanation NVARCHAR(1000) NOT NULL,
        ResolvedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_EP_ResHist_At DEFAULT (SYSUTCDATETIME())
    );
END;

IF OBJECT_ID('dbo.EP_CorporateSalaryBands', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_CorporateSalaryBands (
        SalaryBandID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_CorporateSalaryBands PRIMARY KEY,
        OrganisationID INT NOT NULL,
        GradeCode NVARCHAR(64) NOT NULL,
        GradeName NVARCHAR(150) NOT NULL,
        JobFamily NVARCHAR(100) NULL,
        GradeCategory NVARCHAR(64) NOT NULL,
        ProgressionMode INT NOT NULL,
        MinimumSalary DECIMAL(18,2) NOT NULL,
        MidpointSalary DECIMAL(18,2) NOT NULL,
        MaximumSalary DECIMAL(18,2) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        BonusEligible BIT NOT NULL CONSTRAINT DF_EP_Bands_Bonus DEFAULT (1),
        OvertimeEligible BIT NOT NULL CONSTRAINT DF_EP_Bands_OT DEFAULT (0),
        IncrementEligible BIT NOT NULL CONSTRAINT DF_EP_Bands_Inc DEFAULT (1),
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL,
        IsApproved BIT NOT NULL CONSTRAINT DF_EP_Bands_App DEFAULT (0),
        CONSTRAINT CK_EP_Bands_Range CHECK (MaximumSalary >= MinimumSalary)
    );
END;

IF OBJECT_ID('dbo.EP_EmploymentContracts', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_EmploymentContracts (
        ContractID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_EmploymentContracts PRIMARY KEY,
        OrganisationID INT NOT NULL,
        LegalEntityID INT NULL,
        IndividualID INT NOT NULL,
        JobID INT NOT NULL,
        ContractNumber NVARCHAR(64) NOT NULL,
        ContractType NVARCHAR(40) NOT NULL,
        EmploymentRegime INT NOT NULL,
        VersionNumber INT NOT NULL CONSTRAINT DF_EP_Ctr_Ver DEFAULT (1),
        SupersedesContractID INT NULL,
        Status INT NOT NULL,
        BaseSalary DECIMAL(18,2) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NULL,
        ProbationDays INT NOT NULL CONSTRAINT DF_EP_Ctr_Prob DEFAULT (90),
        NoticePeriodDays INT NOT NULL CONSTRAINT DF_EP_Ctr_Notice DEFAULT (30),
        EmployeeAccepted BIT NOT NULL CONSTRAINT DF_EP_Ctr_Acc DEFAULT (0),
        AcceptedAtUtc DATETIME2(3) NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_EP_Ctr_Created DEFAULT (SYSUTCDATETIME())
    );
END;

IF OBJECT_ID('dbo.EP_IncentiveSchemes', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_IncentiveSchemes (
        SchemeID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_IncentiveSchemes PRIMARY KEY,
        OrganisationID INT NOT NULL,
        SchemeCode NVARCHAR(64) NOT NULL,
        Name NVARCHAR(200) NOT NULL,
        SchemeType NVARCHAR(64) NOT NULL,
        CalculationFormula NVARCHAR(500) NOT NULL,
        MaxCapAmount DECIMAL(18,2) NULL,
        ManagementApprovalLimit DECIMAL(18,2) NOT NULL,
        RequiresBoardApprovalAboveLimit BIT NOT NULL CONSTRAINT DF_EP_Inc_Board DEFAULT (1),
        IsActive BIT NOT NULL CONSTRAINT DF_EP_Inc_Active DEFAULT (1)
    );
END;

IF OBJECT_ID('dbo.EP_EmployeeIncentiveAllocations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_EmployeeIncentiveAllocations (
        AllocationID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_IncentiveAllocations PRIMARY KEY,
        OrganisationID INT NOT NULL,
        SchemeID INT NOT NULL CONSTRAINT FK_EP_IncAlloc_Scheme REFERENCES dbo.EP_IncentiveSchemes(SchemeID),
        IndividualID INT NOT NULL,
        JobID INT NOT NULL,
        CalculatedAmount DECIMAL(18,2) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        RequiredApprovalLevel INT NOT NULL,
        ApprovalStatus NVARCHAR(40) NOT NULL,
        ApprovedByUserID INT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_EP_IncAlloc_Created DEFAULT (SYSUTCDATETIME())
    );
END;

IF OBJECT_ID('dbo.EP_BenefitPlans', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_BenefitPlans (
        BenefitPlanID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_BenefitPlans PRIMARY KEY,
        OrganisationID INT NOT NULL,
        PlanCode NVARCHAR(64) NOT NULL,
        Name NVARCHAR(200) NOT NULL,
        BenefitType NVARCHAR(64) NOT NULL,
        ProviderName NVARCHAR(150) NULL,
        CoverageLimit DECIMAL(18,2) NOT NULL,
        EmployerContribution DECIMAL(18,2) NOT NULL,
        EmployeeContribution DECIMAL(18,2) NOT NULL,
        IncludesDependants BIT NOT NULL CONSTRAINT DF_EP_Ben_Dep DEFAULT (0),
        EligibleRegime INT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_EP_Ben_Active DEFAULT (1)
    );
END;

IF OBJECT_ID('dbo.EP_WorkforceBudgets', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_WorkforceBudgets (
        BudgetID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_WorkforceBudgets PRIMARY KEY,
        OrganisationID INT NOT NULL,
        FiscalYear INT NOT NULL,
        ApprovedHeadcount INT NOT NULL,
        ActualHeadcount INT NOT NULL,
        ApprovedPayrollBudget DECIMAL(18,2) NOT NULL,
        CommittedPayrollCost DECIMAL(18,2) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        IsApproved BIT NOT NULL CONSTRAINT DF_EP_Bud_App DEFAULT (0),
        CONSTRAINT UQ_EP_WorkforceBudgets_OrgYear UNIQUE (OrganisationID, FiscalYear)
    );
END;

IF OBJECT_ID('dbo.EP_CorporateGroups', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_CorporateGroups (
        GroupID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_CorporateGroups PRIMARY KEY,
        GroupName NVARCHAR(200) NOT NULL,
        HoldingOrganisationID INT NOT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_EP_Grp_Created DEFAULT (SYSUTCDATETIME())
    );
END;

IF OBJECT_ID('dbo.EP_CorporateGroupMemberships', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_CorporateGroupMemberships (
        MembershipID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_CorporateGroupMemberships PRIMARY KEY,
        GroupID INT NOT NULL CONSTRAINT FK_EP_GrpMem_Group REFERENCES dbo.EP_CorporateGroups(GroupID),
        SubsidiaryOrganisationID INT NOT NULL,
        OwnershipPercentage DECIMAL(5,2) NULL,
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL
    );
END;

IF OBJECT_ID('dbo.EP_FinalSettlementCalculations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EP_FinalSettlementCalculations (
        SettlementID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EP_FinalSettlements PRIMARY KEY,
        OrganisationID INT NOT NULL,
        IndividualID INT NOT NULL,
        JobID INT NOT NULL,
        SeparationReason NVARCHAR(64) NOT NULL,
        TotalEarnings DECIMAL(18,2) NOT NULL,
        TotalApprovedDeductions DECIMAL(18,2) NOT NULL,
        NetSettlementAmount DECIMAL(18,2) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        HrApproved BIT NOT NULL CONSTRAINT DF_EP_Set_HR DEFAULT (0),
        FinanceApproved BIT NOT NULL CONSTRAINT DF_EP_Set_Fin DEFAULT (0),
        Status NVARCHAR(40) NOT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_EP_Set_Created DEFAULT (SYSUTCDATETIME())
    );
END;
