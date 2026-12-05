-- =============================================================================
-- PeopleAxis Enterprise Commercial SaaS Platform Schema
-- Prefix: SAAS_ (per HRM.Api/Database/Scripts/TableNaming.md)
-- Additive and idempotent: preserves all existing DHR/HRM tables and data.
-- =============================================================================

IF OBJECT_ID('dbo.SAAS_Tenants', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_Tenants (
        TenantId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_Tenants PRIMARY KEY,
        TenantCode NVARCHAR(64) NOT NULL,
        Name NVARCHAR(200) NOT NULL,
        CountryCode NVARCHAR(8) NOT NULL CONSTRAINT DF_SAAS_Tenants_Country DEFAULT ('MV'),
        JurisdictionProfile NVARCHAR(64) NOT NULL CONSTRAINT DF_SAAS_Tenants_Jurisdiction DEFAULT ('StandardCommercial'),
        TimeZoneId NVARCHAR(100) NOT NULL CONSTRAINT DF_SAAS_Tenants_TimeZone DEFAULT ('Indian/Maldives'),
        CurrencyCode NVARCHAR(8) NOT NULL CONSTRAINT DF_SAAS_Tenants_Currency DEFAULT ('USD'),
        Status NVARCHAR(32) NOT NULL CONSTRAINT DF_SAAS_Tenants_Status DEFAULT ('Active'),
        OwnerEmail NVARCHAR(256) NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_Tenants_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_Tenants_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SAAS_Tenants_TenantCode UNIQUE (TenantCode)
    );
END;

IF OBJECT_ID('dbo.SAAS_TenantOrganisations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_TenantOrganisations (
        TenantOrganisationId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_TenantOrganisations PRIMARY KEY,
        TenantId INT NOT NULL CONSTRAINT FK_SAAS_TenantOrganisations_Tenant REFERENCES dbo.SAAS_Tenants(TenantId),
        OrganisationId INT NOT NULL,
        IsPrimary BIT NOT NULL CONSTRAINT DF_SAAS_TenantOrganisations_IsPrimary DEFAULT (0),
        LinkedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_TenantOrganisations_LinkedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SAAS_TenantOrganisations_Org UNIQUE (OrganisationId)
    );
    CREATE INDEX IX_SAAS_TenantOrganisations_TenantId ON dbo.SAAS_TenantOrganisations(TenantId);
END;

IF OBJECT_ID('dbo.SAAS_TenantBrandings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_TenantBrandings (
        TenantBrandingId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_TenantBrandings PRIMARY KEY,
        TenantId INT NOT NULL CONSTRAINT FK_SAAS_TenantBrandings_Tenant REFERENCES dbo.SAAS_Tenants(TenantId),
        OrganisationId INT NULL,
        DisplayName NVARCHAR(200) NULL,
        Tagline NVARCHAR(250) NULL,
        LogoUrl NVARCHAR(500) NULL,
        DarkLogoUrl NVARCHAR(500) NULL,
        CompactLogoUrl NVARCHAR(500) NULL,
        FaviconUrl NVARCHAR(500) NULL,
        PrimaryColor NVARCHAR(16) NULL,
        SecondaryColor NVARCHAR(16) NULL,
        AccentColor NVARCHAR(16) NULL,
        SupportEmail NVARCHAR(256) NULL,
        SupportUrl NVARCHAR(500) NULL,
        CustomDomain NVARCHAR(256) NULL,
        ShowPoweredByPeopleAxis BIT NOT NULL CONSTRAINT DF_SAAS_TenantBrandings_PoweredBy DEFAULT (1),
        UpdatedByUserId INT NULL,
        UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_TenantBrandings_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SAAS_TenantBrandings_TenantId UNIQUE (TenantId)
    );
END;

IF OBJECT_ID('dbo.SAAS_SubscriptionPlans', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_SubscriptionPlans (
        PlanId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_SubscriptionPlans PRIMARY KEY,
        PlanCode NVARCHAR(64) NOT NULL,
        Name NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_Desc DEFAULT (''),
        PricingModel INT NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_PricingModel DEFAULT (1),
        MonthlyBasePrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_MonthlyBase DEFAULT (0),
        AnnualBasePrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_AnnualBase DEFAULT (0),
        PerEmployeeMonthlyPrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_PerEmpMonth DEFAULT (0),
        PerEmployeeAnnualPrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_PerEmpAnnual DEFAULT (0),
        CurrencyCode NVARCHAR(8) NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_Currency DEFAULT ('USD'),
        MaxEmployees INT NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_MaxEmp DEFAULT (0),
        MaxOrganisations INT NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_MaxOrg DEFAULT (1),
        TrialDays INT NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_TrialDays DEFAULT (14),
        GracePeriodDays INT NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_GraceDays DEFAULT (7),
        IsActive BIT NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_IsActive DEFAULT (1),
        DisplayOrder INT NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_Order DEFAULT (0),
        UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_SubscriptionPlans_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SAAS_SubscriptionPlans_PlanCode UNIQUE (PlanCode)
    );
END;

IF OBJECT_ID('dbo.SAAS_PlanFeatures', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_PlanFeatures (
        PlanFeatureId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_PlanFeatures PRIMARY KEY,
        PlanId INT NOT NULL CONSTRAINT FK_SAAS_PlanFeatures_Plan REFERENCES dbo.SAAS_SubscriptionPlans(PlanId),
        FeatureKey NVARCHAR(128) NOT NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_SAAS_PlanFeatures_IsEnabled DEFAULT (1),
        LimitValue INT NULL,
        IsAddOn BIT NOT NULL CONSTRAINT DF_SAAS_PlanFeatures_IsAddOn DEFAULT (0),
        AddOnMonthlyPrice DECIMAL(18,2) NULL,
        CONSTRAINT UQ_SAAS_PlanFeatures_Plan_Key UNIQUE (PlanId, FeatureKey)
    );
END;

IF OBJECT_ID('dbo.SAAS_TenantSubscriptions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_TenantSubscriptions (
        SubscriptionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_TenantSubscriptions PRIMARY KEY,
        TenantId INT NOT NULL CONSTRAINT FK_SAAS_TenantSubscriptions_Tenant REFERENCES dbo.SAAS_Tenants(TenantId),
        PlanId INT NOT NULL CONSTRAINT FK_SAAS_TenantSubscriptions_Plan REFERENCES dbo.SAAS_SubscriptionPlans(PlanId),
        Status INT NOT NULL CONSTRAINT DF_SAAS_TenantSubscriptions_Status DEFAULT (1),
        BillingCycle INT NOT NULL CONSTRAINT DF_SAAS_TenantSubscriptions_Cycle DEFAULT (1),
        LicensedSeats INT NOT NULL CONSTRAINT DF_SAAS_TenantSubscriptions_Seats DEFAULT (25),
        DiscountPercent DECIMAL(5,2) NOT NULL CONSTRAINT DF_SAAS_TenantSubscriptions_Discount DEFAULT (0),
        PromoCode NVARCHAR(64) NULL,
        MonthlyRecurringAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_SAAS_TenantSubscriptions_MRR DEFAULT (0),
        CurrencyCode NVARCHAR(8) NOT NULL CONSTRAINT DF_SAAS_TenantSubscriptions_Currency DEFAULT ('USD'),
        StartDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_TenantSubscriptions_Start DEFAULT (SYSUTCDATETIME()),
        TrialEndsAtUtc DATETIME2(3) NULL,
        CurrentPeriodEndUtc DATETIME2(3) NULL,
        GracePeriodEndsAtUtc DATETIME2(3) NULL,
        AutoRenew BIT NOT NULL CONSTRAINT DF_SAAS_TenantSubscriptions_AutoRenew DEFAULT (1),
        UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_TenantSubscriptions_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SAAS_TenantSubscriptions_TenantId UNIQUE (TenantId)
    );
END;

IF OBJECT_ID('dbo.SAAS_SubscriptionHistories', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_SubscriptionHistories (
        HistoryId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_SubscriptionHistories PRIMARY KEY,
        TenantId INT NOT NULL CONSTRAINT FK_SAAS_SubscriptionHistories_Tenant REFERENCES dbo.SAAS_Tenants(TenantId),
        SubscriptionId INT NOT NULL,
        PreviousPlanCode NVARCHAR(64) NULL,
        NewPlanCode NVARCHAR(64) NOT NULL,
        PreviousStatus INT NULL,
        NewStatus INT NOT NULL,
        Reason NVARCHAR(500) NULL,
        ActorUserId INT NULL,
        OccurredAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_SubscriptionHistories_OccurredAtUtc DEFAULT (SYSUTCDATETIME())
    );
    CREATE INDEX IX_SAAS_SubscriptionHistories_TenantId ON dbo.SAAS_SubscriptionHistories(TenantId, OccurredAtUtc DESC);
END;

IF OBJECT_ID('dbo.SAAS_TenantFeatureOverrides', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_TenantFeatureOverrides (
        OverrideId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_TenantFeatureOverrides PRIMARY KEY,
        TenantId INT NOT NULL CONSTRAINT FK_SAAS_TenantFeatureOverrides_Tenant REFERENCES dbo.SAAS_Tenants(TenantId),
        FeatureKey NVARCHAR(128) NOT NULL,
        IsEnabled BIT NOT NULL,
        ExpiresAtUtc DATETIME2(3) NULL,
        Reason NVARCHAR(300) NULL,
        UpdatedByUserId INT NULL,
        UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_TenantFeatureOverrides_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SAAS_TenantFeatureOverrides_Tenant_Key UNIQUE (TenantId, FeatureKey)
    );
END;

IF OBJECT_ID('dbo.SAAS_BillingAccounts', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_BillingAccounts (
        BillingAccountId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_BillingAccounts PRIMARY KEY,
        TenantId INT NOT NULL CONSTRAINT FK_SAAS_BillingAccounts_Tenant REFERENCES dbo.SAAS_Tenants(TenantId),
        BillingName NVARCHAR(200) NOT NULL,
        BillingEmail NVARCHAR(256) NOT NULL,
        TaxIdentifier NVARCHAR(64) NULL,
        BillingAddress NVARCHAR(500) NULL,
        PreferredPaymentMethod NVARCHAR(64) NOT NULL CONSTRAINT DF_SAAS_BillingAccounts_Method DEFAULT ('ManualBankTransfer'),
        ExternalCustomerReference NVARCHAR(128) NULL,
        UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_BillingAccounts_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SAAS_BillingAccounts_TenantId UNIQUE (TenantId)
    );
END;

IF OBJECT_ID('dbo.SAAS_Invoices', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_Invoices (
        InvoiceId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_Invoices PRIMARY KEY,
        TenantId INT NOT NULL CONSTRAINT FK_SAAS_Invoices_Tenant REFERENCES dbo.SAAS_Tenants(TenantId),
        InvoiceNumber NVARCHAR(64) NOT NULL,
        Status INT NOT NULL CONSTRAINT DF_SAAS_Invoices_Status DEFAULT (2),
        CurrencyCode NVARCHAR(8) NOT NULL CONSTRAINT DF_SAAS_Invoices_Currency DEFAULT ('USD'),
        SubtotalAmount DECIMAL(18,2) NOT NULL,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_SAAS_Invoices_Discount DEFAULT (0),
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_SAAS_Invoices_Tax DEFAULT (0),
        TotalAmount DECIMAL(18,2) NOT NULL,
        AmountPaid DECIMAL(18,2) NOT NULL CONSTRAINT DF_SAAS_Invoices_Paid DEFAULT (0),
        PaymentMethod NVARCHAR(64) NOT NULL CONSTRAINT DF_SAAS_Invoices_Method DEFAULT ('ManualBankTransfer'),
        IssuedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_Invoices_IssuedAtUtc DEFAULT (SYSUTCDATETIME()),
        DueAtUtc DATETIME2(3) NOT NULL,
        PaidAtUtc DATETIME2(3) NULL,
        CONSTRAINT UQ_SAAS_Invoices_Number UNIQUE (InvoiceNumber)
    );
    CREATE INDEX IX_SAAS_Invoices_TenantId ON dbo.SAAS_Invoices(TenantId, IssuedAtUtc DESC);
END;

IF OBJECT_ID('dbo.SAAS_PaymentTransactions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_PaymentTransactions (
        TransactionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_PaymentTransactions PRIMARY KEY,
        TenantId INT NOT NULL CONSTRAINT FK_SAAS_PaymentTransactions_Tenant REFERENCES dbo.SAAS_Tenants(TenantId),
        InvoiceId INT NOT NULL CONSTRAINT FK_SAAS_PaymentTransactions_Invoice REFERENCES dbo.SAAS_Invoices(InvoiceId),
        ProviderKey NVARCHAR(64) NOT NULL,
        ExternalReference NVARCHAR(128) NULL,
        IdempotencyKey NVARCHAR(128) NOT NULL,
        Amount DECIMAL(18,2) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        Status NVARCHAR(32) NOT NULL,
        RecordedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_PaymentTransactions_RecordedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SAAS_PaymentTransactions_Idempotency UNIQUE (IdempotencyKey)
    );
END;

IF OBJECT_ID('dbo.SAAS_UsageRecords', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_UsageRecords (
        UsageRecordId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_UsageRecords PRIMARY KEY,
        TenantId INT NOT NULL CONSTRAINT FK_SAAS_UsageRecords_Tenant REFERENCES dbo.SAAS_Tenants(TenantId),
        MetricKey NVARCHAR(100) NOT NULL,
        Quantity DECIMAL(18,4) NOT NULL,
        ReferenceKey NVARCHAR(128) NULL,
        RecordedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_UsageRecords_RecordedAtUtc DEFAULT (SYSUTCDATETIME())
    );
    CREATE INDEX IX_SAAS_UsageRecords_Tenant_Metric ON dbo.SAAS_UsageRecords(TenantId, MetricKey, RecordedAtUtc DESC);
END;

IF OBJECT_ID('dbo.SAAS_TenantOnboardingSessions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_TenantOnboardingSessions (
        SessionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SAAS_TenantOnboardingSessions PRIMARY KEY,
        CompanyName NVARCHAR(200) NOT NULL CONSTRAINT DF_SAAS_Onboarding_Company DEFAULT (''),
        AdminEmail NVARCHAR(256) NOT NULL CONSTRAINT DF_SAAS_Onboarding_Email DEFAULT (''),
        CountryCode NVARCHAR(8) NOT NULL CONSTRAINT DF_SAAS_Onboarding_Country DEFAULT ('MV'),
        JurisdictionProfile NVARCHAR(64) NOT NULL CONSTRAINT DF_SAAS_Onboarding_Jurisdiction DEFAULT ('StandardCommercial'),
        SelectedPlanCode NVARCHAR(64) NOT NULL CONSTRAINT DF_SAAS_Onboarding_Plan DEFAULT ('essentials'),
        BillingCycle INT NOT NULL CONSTRAINT DF_SAAS_Onboarding_Cycle DEFAULT (1),
        EstimatedEmployees INT NOT NULL CONSTRAINT DF_SAAS_Onboarding_Emp DEFAULT (25),
        TimeZoneId NVARCHAR(100) NOT NULL CONSTRAINT DF_SAAS_Onboarding_TZ DEFAULT ('Indian/Maldives'),
        CurrencyCode NVARCHAR(8) NOT NULL CONSTRAINT DF_SAAS_Onboarding_Currency DEFAULT ('USD'),
        WorkingWeekPattern NVARCHAR(32) NOT NULL CONSTRAINT DF_SAAS_Onboarding_Week DEFAULT ('Sun-Thu'),
        CurrentStep INT NOT NULL CONSTRAINT DF_SAAS_Onboarding_Step DEFAULT (1),
        Status NVARCHAR(40) NOT NULL CONSTRAINT DF_SAAS_Onboarding_Status DEFAULT ('InProgress'),
        PayloadJson NVARCHAR(MAX) NULL,
        ProvisionedTenantId INT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_Onboarding_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_Onboarding_UpdatedAtUtc DEFAULT (SYSUTCDATETIME())
    );
END;

IF OBJECT_ID('dbo.SAAS_PlatformSupportAccessGrants', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_PlatformSupportAccessGrants (
        GrantId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_PlatformSupportAccessGrants PRIMARY KEY,
        TenantId INT NOT NULL CONSTRAINT FK_SAAS_SupportGrants_Tenant REFERENCES dbo.SAAS_Tenants(TenantId),
        PlatformAdminUserId INT NOT NULL,
        Reason NVARCHAR(500) NOT NULL,
        GrantedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_SupportGrants_GrantedAtUtc DEFAULT (SYSUTCDATETIME()),
        ExpiresAtUtc DATETIME2(3) NOT NULL,
        IsRevoked BIT NOT NULL CONSTRAINT DF_SAAS_SupportGrants_Revoked DEFAULT (0),
        RevokedAtUtc DATETIME2(3) NULL
    );
    CREATE INDEX IX_SAAS_SupportGrants_Tenant_Admin ON dbo.SAAS_PlatformSupportAccessGrants(TenantId, PlatformAdminUserId, ExpiresAtUtc);
END;

IF OBJECT_ID('dbo.SAAS_PlatformAuditLogs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SAAS_PlatformAuditLogs (
        AuditId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAAS_PlatformAuditLogs PRIMARY KEY,
        TenantId INT NULL,
        ActorUserId INT NULL,
        ActionCode NVARCHAR(100) NOT NULL,
        TargetEntity NVARCHAR(128) NOT NULL,
        Details NVARCHAR(1000) NULL,
        OccurredAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_SAAS_PlatformAuditLogs_OccurredAtUtc DEFAULT (SYSUTCDATETIME())
    );
    CREATE INDEX IX_SAAS_PlatformAuditLogs_Occurred ON dbo.SAAS_PlatformAuditLogs(OccurredAtUtc DESC);
END;

-- =============================================================================
-- Seed Configurable Commercial Editions (Editable by Platform Administrators)
-- =============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.SAAS_SubscriptionPlans WHERE PlanCode = 'essentials')
BEGIN
    INSERT INTO dbo.SAAS_SubscriptionPlans (PlanCode, Name, Description, PricingModel, MonthlyBasePrice, AnnualBasePrice, PerEmployeeMonthlyPrice, PerEmployeeAnnualPrice, CurrencyCode, MaxEmployees, MaxOrganisations, TrialDays, GracePeriodDays, IsActive, DisplayOrder)
    VALUES ('essentials', 'PeopleAxis Essentials', 'Core HR, employee self-service, attendance, leave management, and basic reporting for small businesses.', 1, 0, 0, 4.00, 40.00, 'USD', 100, 1, 14, 7, 1, 1);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.SAAS_SubscriptionPlans WHERE PlanCode = 'professional')
BEGIN
    INSERT INTO dbo.SAAS_SubscriptionPlans (PlanCode, Name, Description, PricingModel, MonthlyBasePrice, AnnualBasePrice, PerEmployeeMonthlyPrice, PerEmployeeAnnualPrice, CurrencyCode, MaxEmployees, MaxOrganisations, TrialDays, GracePeriodDays, IsActive, DisplayOrder)
    VALUES ('professional', 'PeopleAxis Professional', 'Everything in Essentials plus payroll, advanced attendance, work scheduling, recruitment, and approval workflows.', 1, 0, 0, 8.00, 80.00, 'USD', 500, 1, 14, 7, 1, 2);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.SAAS_SubscriptionPlans WHERE PlanCode = 'business')
BEGIN
    INSERT INTO dbo.SAAS_SubscriptionPlans (PlanCode, Name, Description, PricingModel, MonthlyBasePrice, AnnualBasePrice, PerEmployeeMonthlyPrice, PerEmployeeAnnualPrice, CurrencyCode, MaxEmployees, MaxOrganisations, TrialDays, GracePeriodDays, IsActive, DisplayOrder)
    VALUES ('business', 'PeopleAxis Business', 'Everything in Professional plus performance management, assets, projects & tasks, advanced reports, and intranet.', 1, 0, 0, 14.00, 140.00, 'USD', 2500, 3, 14, 10, 1, 3);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.SAAS_SubscriptionPlans WHERE PlanCode = 'enterprise')
BEGIN
    INSERT INTO dbo.SAAS_SubscriptionPlans (PlanCode, Name, Description, PricingModel, MonthlyBasePrice, AnnualBasePrice, PerEmployeeMonthlyPrice, PerEmployeeAnnualPrice, CurrencyCode, MaxEmployees, MaxOrganisations, TrialDays, GracePeriodDays, IsActive, DisplayOrder)
    VALUES ('enterprise', 'PeopleAxis Enterprise', 'Full enterprise suite with multi-organisation management, custom branding, SSO, AI assistant, and advanced auditing.', 1, 0, 0, 22.00, 220.00, 'USD', 0, 0, 30, 14, 1, 4);
END;
