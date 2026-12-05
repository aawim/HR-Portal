/* ============================================================================
   PeopleAxis — Enterprise Multi-Tenant Identity & Access Management (IAM)
   Idempotent SQL Server Schema Script (Prefix: IAM_)
   Enforces tenant-aware composite FKs, optimistic concurrency, and UTC dates.
   ============================================================================ */

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.IAM_OrganisationConfigs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_OrganisationConfigs (
        OrganisationID BIGINT NOT NULL PRIMARY KEY,
        OrganisationName NVARCHAR(200) NOT NULL,
        OrganisationType NVARCHAR(80) NOT NULL DEFAULT N'PrivateCompany',
        AdministrationMode NVARCHAR(30) NOT NULL DEFAULT N'Delegated', -- Centralized | Delegated | Hybrid
        IsSuspended BIT NOT NULL DEFAULT 0,
        IsDemoEnvironment BIT NOT NULL DEFAULT 0,
        DemoExpiresAtUtc DATETIME2 NULL,
        SubscriptionPlanCode NVARCHAR(60) NOT NULL DEFAULT N'ENTERPRISE',
        SubscriptionActive BIT NOT NULL DEFAULT 1,
        MaxActiveUsers INT NOT NULL DEFAULT 500,
        UpdatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL
    );
END;

IF OBJECT_ID(N'dbo.IAM_OrganisationMemberships', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_OrganisationMemberships (
        MembershipID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        UserID BIGINT NOT NULL,
        OrganisationID BIGINT NOT NULL,
        IndividualID BIGINT NULL,
        MembershipType NVARCHAR(40) NOT NULL DEFAULT N'Employee',
        MembershipStatus NVARCHAR(30) NOT NULL DEFAULT N'Active',
        IsDefaultOrganisation BIT NOT NULL DEFAULT 0,
        IsOrganisationOwner BIT NOT NULL DEFAULT 0,
        AdminPortalEnabled BIT NOT NULL DEFAULT 0,
        OnlinePortalEnabled BIT NOT NULL DEFAULT 1,
        EffectiveFromUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        EffectiveToUtc DATETIME2 NULL,
        PermissionVersion INT NOT NULL DEFAULT 1,
        CreatedBy BIGINT NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        ModifiedBy BIGINT NULL,
        ModifiedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_IAM_Memberships_Org_Member UNIQUE (OrganisationID, MembershipID),
        CONSTRAINT UQ_IAM_Memberships_User_Org UNIQUE (UserID, OrganisationID)
    );
    CREATE INDEX IX_IAM_Memberships_Org_Status ON dbo.IAM_OrganisationMemberships (OrganisationID, MembershipStatus);
END;

IF OBJECT_ID(N'dbo.IAM_Permissions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_Permissions (
        PermissionID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        PermissionCode NVARCHAR(120) NOT NULL UNIQUE,
        PermissionName NVARCHAR(180) NOT NULL,
        ModuleCode NVARCHAR(80) NOT NULL,
        ResourceCode NVARCHAR(80) NOT NULL,
        ActionCode NVARCHAR(60) NOT NULL,
        PermissionScope NVARCHAR(30) NOT NULL DEFAULT N'Organisation',
        RiskLevel NVARCHAR(20) NOT NULL DEFAULT N'Low',
        RequiredFeatureKey NVARCHAR(100) NULL,
        IsSystemPermission BIT NOT NULL DEFAULT 0,
        IsDelegatable BIT NOT NULL DEFAULT 1,
        RequiresApproval BIT NOT NULL DEFAULT 0,
        RequiresMFA BIT NOT NULL DEFAULT 0,
        IsActive BIT NOT NULL DEFAULT 1
    );
END;

IF OBJECT_ID(N'dbo.IAM_RoleTemplates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_RoleTemplates (
        TemplateCode NVARCHAR(60) NOT NULL PRIMARY KEY,
        TemplateName NVARCHAR(150) NOT NULL,
        Version INT NOT NULL DEFAULT 1,
        Description NVARCHAR(500) NULL,
        DefaultScopeType NVARCHAR(40) NOT NULL DEFAULT N'Organisation',
        IsProtected BIT NOT NULL DEFAULT 1,
        UpdatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END;

IF OBJECT_ID(N'dbo.IAM_RoleTemplatePermissions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_RoleTemplatePermissions (
        TemplateCode NVARCHAR(60) NOT NULL,
        PermissionCode NVARCHAR(120) NOT NULL,
        CONSTRAINT PK_IAM_RoleTemplatePermissions PRIMARY KEY (TemplateCode, PermissionCode),
        CONSTRAINT FK_IAM_RoleTemplatePerms_Template FOREIGN KEY (TemplateCode) REFERENCES dbo.IAM_RoleTemplates (TemplateCode)
    );
END;

IF OBJECT_ID(N'dbo.IAM_Roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_Roles (
        RoleID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NULL,
        RoleCode NVARCHAR(80) NOT NULL,
        RoleName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NULL,
        RoleScope NVARCHAR(30) NOT NULL DEFAULT N'Organisation',
        TemplateCode NVARCHAR(60) NULL,
        TemplateVersion INT NULL,
        IsSystemRole BIT NOT NULL DEFAULT 0,
        IsProtected BIT NOT NULL DEFAULT 0,
        IsAssignable BIT NOT NULL DEFAULT 1,
        IsDelegatable BIT NOT NULL DEFAULT 1,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedBy BIGINT NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        ModifiedBy BIGINT NULL,
        ModifiedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_IAM_Roles_Org_Role UNIQUE (OrganisationID, RoleID)
    );
    CREATE UNIQUE INDEX UX_IAM_Roles_Org_Code ON dbo.IAM_Roles (OrganisationID, RoleCode) WHERE OrganisationID IS NOT NULL;
END;

IF OBJECT_ID(N'dbo.IAM_RolePermissions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_RolePermissions (
        RoleID BIGINT NOT NULL,
        PermissionCode NVARCHAR(120) NOT NULL,
        CONSTRAINT PK_IAM_RolePermissions PRIMARY KEY (RoleID, PermissionCode),
        CONSTRAINT FK_IAM_RolePermissions_Role FOREIGN KEY (RoleID) REFERENCES dbo.IAM_Roles (RoleID)
    );
END;

IF OBJECT_ID(N'dbo.IAM_MembershipRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_MembershipRoles (
        MembershipRoleID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        MembershipID BIGINT NOT NULL,
        OrganisationID BIGINT NOT NULL,
        RoleID BIGINT NOT NULL,
        EffectiveFromUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        EffectiveToUtc DATETIME2 NULL,
        AssignedBy BIGINT NOT NULL,
        AssignedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        AssignmentStatus NVARCHAR(30) NOT NULL DEFAULT N'Active',
        ApprovalReference NVARCHAR(120) NULL,
        RowVersion ROWVERSION NOT NULL,
        -- Tenant-aware composite foreign keys prevent cross-tenant role assignments at the DB layer
        CONSTRAINT FK_IAM_MembershipRoles_Membership FOREIGN KEY (OrganisationID, MembershipID) REFERENCES dbo.IAM_OrganisationMemberships (OrganisationID, MembershipID),
        CONSTRAINT FK_IAM_MembershipRoles_Role FOREIGN KEY (OrganisationID, RoleID) REFERENCES dbo.IAM_Roles (OrganisationID, RoleID)
    );
    CREATE INDEX IX_IAM_MembershipRoles_Org_Member ON dbo.IAM_MembershipRoles (OrganisationID, MembershipID, AssignmentStatus);
END;

IF OBJECT_ID(N'dbo.IAM_AccessScopes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_AccessScopes (
        ScopeID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        ScopeType NVARCHAR(40) NOT NULL,
        TargetEntityID BIGINT NULL,
        TargetLabel NVARCHAR(200) NOT NULL,
        IncludeDescendants BIT NOT NULL DEFAULT 1
    );
    CREATE INDEX IX_IAM_AccessScopes_Org ON dbo.IAM_AccessScopes (OrganisationID, ScopeType);
END;

IF OBJECT_ID(N'dbo.IAM_RoleAssignmentScopes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_RoleAssignmentScopes (
        MembershipRoleID BIGINT NOT NULL,
        ScopeID BIGINT NOT NULL,
        CONSTRAINT PK_IAM_RoleAssignmentScopes PRIMARY KEY (MembershipRoleID, ScopeID),
        CONSTRAINT FK_IAM_RoleAssignScopes_MR FOREIGN KEY (MembershipRoleID) REFERENCES dbo.IAM_MembershipRoles (MembershipRoleID),
        CONSTRAINT FK_IAM_RoleAssignScopes_Scope FOREIGN KEY (ScopeID) REFERENCES dbo.IAM_AccessScopes (ScopeID)
    );
END;

IF OBJECT_ID(N'dbo.IAM_DelegationPolicies', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_DelegationPolicies (
        PolicyID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        DelegatorMembershipID BIGINT NOT NULL,
        DelegateMembershipID BIGINT NOT NULL,
        AllowedPermissionsJson NVARCHAR(MAX) NOT NULL,
        AllowedScopesJson NVARCHAR(MAX) NOT NULL,
        MaxRiskLevel NVARCHAR(20) NOT NULL DEFAULT N'Medium',
        CanCreateRoles BIT NOT NULL DEFAULT 0,
        CanAssignRoles BIT NOT NULL DEFAULT 1,
        CanManageUsers BIT NOT NULL DEFAULT 1,
        ExpiresAtUtc DATETIME2 NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        RowVersion ROWVERSION NOT NULL
    );
END;

IF OBJECT_ID(N'dbo.IAM_DelegatedAdministrators', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_DelegatedAdministrators (
        DelegatedAdminID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        MembershipID BIGINT NOT NULL,
        PolicyID BIGINT NOT NULL,
        AssignedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        IsActive BIT NOT NULL DEFAULT 1,
        CONSTRAINT FK_IAM_DelegatedAdmins_Policy FOREIGN KEY (PolicyID) REFERENCES dbo.IAM_DelegationPolicies (PolicyID)
    );
END;

IF OBJECT_ID(N'dbo.IAM_Invitations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_Invitations (
        InvitationID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        Email NVARCHAR(256) NOT NULL,
        FullName NVARCHAR(200) NOT NULL,
        IndividualID BIGINT NULL,
        MembershipType NVARCHAR(40) NOT NULL DEFAULT N'Employee',
        RoleIdsJson NVARCHAR(500) NOT NULL DEFAULT N'[]',
        ScopesJson NVARCHAR(MAX) NOT NULL DEFAULT N'[]',
        TokenHash NVARCHAR(128) NOT NULL UNIQUE,
        Status NVARCHAR(30) NOT NULL DEFAULT N'Pending',
        ExpiresAtUtc DATETIME2 NOT NULL,
        CreatedBy BIGINT NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RedeemedBy BIGINT NULL,
        RedeemedAtUtc DATETIME2 NULL
    );
    CREATE INDEX IX_IAM_Invitations_Org_Status ON dbo.IAM_Invitations (OrganisationID, Status, ExpiresAtUtc);
END;

IF OBJECT_ID(N'dbo.IAM_AccessRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_AccessRequests (
        AccessRequestID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        RequesterUserID BIGINT NOT NULL,
        TargetMembershipID BIGINT NOT NULL,
        OperationType NVARCHAR(60) NOT NULL,
        PayloadJson NVARCHAR(MAX) NOT NULL,
        Reason NVARCHAR(500) NOT NULL,
        Status NVARCHAR(30) NOT NULL DEFAULT N'PendingApproval',
        ApproverUserID BIGINT NULL,
        ApproverNotes NVARCHAR(500) NULL,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        DecidedAtUtc DATETIME2 NULL
    );
END;

IF OBJECT_ID(N'dbo.IAM_TemporaryAccessGrants', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_TemporaryAccessGrants (
        GrantID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        TargetMembershipID BIGINT NOT NULL,
        RequestedByUserID BIGINT NOT NULL,
        ApprovedByUserID BIGINT NULL,
        Reason NVARCHAR(500) NOT NULL,
        IsEmergency BIT NOT NULL DEFAULT 0,
        RequiresMFA BIT NOT NULL DEFAULT 1,
        PermissionCodesJson NVARCHAR(MAX) NOT NULL,
        ScopesJson NVARCHAR(MAX) NOT NULL,
        StartsAtUtc DATETIME2 NOT NULL,
        ExpiresAtUtc DATETIME2 NOT NULL,
        Status NVARCHAR(30) NOT NULL DEFAULT N'Active',
        RevokedAtUtc DATETIME2 NULL
    );
    CREATE INDEX IX_IAM_TempGrants_Org_Expiry ON dbo.IAM_TemporaryAccessGrants (OrganisationID, Status, ExpiresAtUtc);
END;

IF OBJECT_ID(N'dbo.IAM_AccessReviews', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_AccessReviews (
        ReviewID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        Title NVARCHAR(200) NOT NULL,
        Cycle NVARCHAR(40) NOT NULL DEFAULT N'Quarterly',
        Status NVARCHAR(30) NOT NULL DEFAULT N'Open',
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        DueAtUtc DATETIME2 NOT NULL
    );
END;

IF OBJECT_ID(N'dbo.IAM_AccessReviewItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_AccessReviewItems (
        ItemID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        ReviewID BIGINT NOT NULL,
        MembershipID BIGINT NOT NULL,
        UserID BIGINT NOT NULL,
        ReviewCategory NVARCHAR(60) NOT NULL,
        Outcome NVARCHAR(40) NOT NULL DEFAULT N'Pending',
        ReviewerUserID BIGINT NULL,
        DecisionReason NVARCHAR(500) NULL,
        ReviewedAtUtc DATETIME2 NULL,
        CONSTRAINT FK_IAM_ReviewItems_Review FOREIGN KEY (ReviewID) REFERENCES dbo.IAM_AccessReviews (ReviewID)
    );
END;

IF OBJECT_ID(N'dbo.IAM_AuthenticationPolicies', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_AuthenticationPolicies (
        OrganisationID BIGINT NOT NULL PRIMARY KEY,
        EnabledProvidersJson NVARCHAR(400) NOT NULL DEFAULT N'["local","oidc","entra","google","efaas"]',
        MandatorySso BIT NOT NULL DEFAULT 0,
        AllowedEmailDomainsJson NVARCHAR(1000) NOT NULL DEFAULT N'[]',
        RequireMfaForAll BIT NOT NULL DEFAULT 0,
        RequireMfaForAdmins BIT NOT NULL DEFAULT 1,
        SessionDurationMinutes INT NOT NULL DEFAULT 480,
        InactivityTimeoutMinutes INT NOT NULL DEFAULT 60,
        MaxFailedLogins INT NOT NULL DEFAULT 5,
        MinPasswordLength INT NOT NULL DEFAULT 12,
        AllowPasskeys BIT NOT NULL DEFAULT 1,
        PreserveEfaas BIT NOT NULL DEFAULT 1,
        UpdatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END;

IF OBJECT_ID(N'dbo.IAM_ExternalIdentities', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_ExternalIdentities (
        ExternalIdentityID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserID BIGINT NOT NULL,
        Provider NVARCHAR(50) NOT NULL,
        Issuer NVARCHAR(300) NOT NULL,
        Subject NVARCHAR(300) NOT NULL,
        IsVerified BIT NOT NULL DEFAULT 0,
        LinkedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_IAM_ExternalIdentities_Provider_Sub UNIQUE (Provider, Issuer, Subject)
    );
END;

IF OBJECT_ID(N'dbo.IAM_UserSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_UserSessions (
        SessionID NVARCHAR(64) NOT NULL PRIMARY KEY,
        UserID BIGINT NOT NULL,
        OrganisationID BIGINT NOT NULL,
        MembershipID BIGINT NOT NULL,
        AuthProvider NVARCHAR(50) NOT NULL,
        MfaVerified BIT NOT NULL DEFAULT 0,
        SecurityStampSnapshot NVARCHAR(64) NOT NULL,
        PermissionVersionSnapshot INT NOT NULL DEFAULT 1,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        LastActivityAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        ExpiresAtUtc DATETIME2 NOT NULL,
        IsRevoked BIT NOT NULL DEFAULT 0,
        RevokedReason NVARCHAR(300) NULL,
        IpAddress NVARCHAR(64) NULL,
        UserAgent NVARCHAR(400) NULL
    );
    CREATE INDEX IX_IAM_Sessions_Org_User ON dbo.IAM_UserSessions (OrganisationID, UserID, IsRevoked);
END;

IF OBJECT_ID(N'dbo.IAM_SupportAccessRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_SupportAccessRequests (
        RequestID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        SupportOfficerUserID BIGINT NOT NULL,
        TicketReference NVARCHAR(100) NOT NULL,
        Reason NVARCHAR(500) NOT NULL,
        RequestedPermissionCodesJson NVARCHAR(MAX) NOT NULL,
        ScopesJson NVARCHAR(MAX) NOT NULL,
        ReadOnlyDefault BIT NOT NULL DEFAULT 1,
        Status NVARCHAR(40) NOT NULL DEFAULT N'PendingOwnerApproval',
        ApprovedByOwnerUserID BIGINT NULL,
        MfaVerified BIT NOT NULL DEFAULT 0,
        StartsAtUtc DATETIME2 NULL,
        ExpiresAtUtc DATETIME2 NOT NULL,
        RevokedAtUtc DATETIME2 NULL
    );
END;

IF OBJECT_ID(N'dbo.IAM_ServiceAccounts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_ServiceAccounts (
        ServiceAccountID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NULL,
        AccountName NVARCHAR(150) NOT NULL,
        Purpose NVARCHAR(400) NOT NULL,
        PermissionCodesJson NVARCHAR(MAX) NOT NULL,
        SecretHash NVARCHAR(128) NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        ExpiresAtUtc DATETIME2 NOT NULL,
        LastUsedAtUtc DATETIME2 NULL,
        IsRevoked BIT NOT NULL DEFAULT 0,
        AllowInteractiveLogin BIT NOT NULL DEFAULT 0
    );
END;

IF OBJECT_ID(N'dbo.IAM_SecurityEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IAM_SecurityEvents (
        EventID NVARCHAR(64) NOT NULL PRIMARY KEY,
        CorrelationID NVARCHAR(64) NOT NULL,
        OrganisationID BIGINT NULL,
        ActorUserID BIGINT NOT NULL,
        ActorMembershipID BIGINT NULL,
        TargetUserID BIGINT NULL,
        TargetMembershipID BIGINT NULL,
        Action NVARCHAR(120) NOT NULL,
        ResourceType NVARCHAR(80) NOT NULL,
        ResourceID NVARCHAR(120) NOT NULL,
        BeforeStateJson NVARCHAR(MAX) NULL,
        AfterStateJson NVARCHAR(MAX) NULL,
        Result NVARCHAR(30) NOT NULL,
        Reason NVARCHAR(500) NULL,
        TimestampUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        SourceContext NVARCHAR(100) NOT NULL DEFAULT N'HRM.IdentityAccess'
    );
    CREATE INDEX IX_IAM_SecurityEvents_Org_Time ON dbo.IAM_SecurityEvents (OrganisationID, TimestampUtc DESC);
END;
