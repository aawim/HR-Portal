/* ============================================================================
   PeopleAxis — Multi-Tenant Settings, Theme Studio & Personalisation Schema
   Idempotent SQL Server DDL (Prefix: SET_)
   ============================================================================ */

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.SET_SettingDefinitions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SET_SettingDefinitions (
        SettingKey NVARCHAR(120) NOT NULL PRIMARY KEY,
        DisplayName NVARCHAR(180) NOT NULL,
        Description NVARCHAR(500) NULL,
        Category NVARCHAR(80) NOT NULL,
        ValueType NVARCHAR(30) NOT NULL DEFAULT N'String',
        DefaultValue NVARCHAR(500) NOT NULL,
        AllowedValuesJson NVARCHAR(1000) NULL,
        RequiredFeatureKey NVARCHAR(100) NULL,
        AllowUserOverride BIT NOT NULL DEFAULT 1,
        IsAccessibilitySetting BIT NOT NULL DEFAULT 0,
        IsSecuritySensitive BIT NOT NULL DEFAULT 0,
        RequiresAudit BIT NOT NULL DEFAULT 1
    );
END;

IF OBJECT_ID(N'dbo.SET_PlatformSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SET_PlatformSettings (
        SettingKey NVARCHAR(120) NOT NULL PRIMARY KEY,
        SettingValue NVARCHAR(MAX) NOT NULL,
        OverridePolicy NVARCHAR(40) NOT NULL DEFAULT N'UserOverridable',
        ModifiedBy BIGINT NOT NULL,
        ModifiedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL
    );
END;

IF OBJECT_ID(N'dbo.SET_OrganisationSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SET_OrganisationSettings (
        OrganisationID BIGINT NOT NULL,
        SettingKey NVARCHAR(120) NOT NULL,
        SettingValue NVARCHAR(MAX) NOT NULL,
        OverridePolicy NVARCHAR(40) NOT NULL DEFAULT N'UserOverridable',
        ModifiedBy BIGINT NOT NULL,
        ModifiedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_SET_OrganisationSettings PRIMARY KEY (OrganisationID, SettingKey)
    );
END;

IF OBJECT_ID(N'dbo.SET_UserGlobalPreferences', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SET_UserGlobalPreferences (
        UserID BIGINT NOT NULL,
        SettingKey NVARCHAR(120) NOT NULL,
        SettingValue NVARCHAR(MAX) NOT NULL,
        ModifiedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SET_UserGlobalPreferences PRIMARY KEY (UserID, SettingKey)
    );
END;

IF OBJECT_ID(N'dbo.SET_UserOrganisationPreferences', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SET_UserOrganisationPreferences (
        OrganisationID BIGINT NOT NULL,
        UserID BIGINT NOT NULL,
        SettingKey NVARCHAR(120) NOT NULL,
        SettingValue NVARCHAR(MAX) NOT NULL,
        ModifiedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SET_UserOrgPreferences PRIMARY KEY (OrganisationID, UserID, SettingKey)
    );
END;

IF OBJECT_ID(N'dbo.SET_ThemeVersions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SET_ThemeVersions (
        ThemeVersionID BIGINT IDENTITY(1000,1) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NOT NULL,
        VersionNumber INT NOT NULL,
        PresetCode NVARCHAR(60) NOT NULL,
        PrimaryColor NVARCHAR(16) NOT NULL,
        PrimaryHoverColor NVARCHAR(16) NOT NULL,
        SecondaryColor NVARCHAR(16) NOT NULL,
        AccentColor NVARCHAR(16) NOT NULL,
        SidebarBackground NVARCHAR(16) NOT NULL,
        AppBackground NVARCHAR(16) NOT NULL,
        SurfaceBackground NVARCHAR(16) NOT NULL,
        FontFamily NVARCHAR(100) NOT NULL DEFAULT N'Inter',
        DefaultDensity NVARCHAR(30) NOT NULL DEFAULT N'Comfortable',
        DefaultAppearanceMode NVARCHAR(30) NOT NULL DEFAULT N'Light',
        CustomAppName NVARCHAR(150) NULL,
        LogoUrl NVARCHAR(500) NULL,
        CompactLogoUrl NVARCHAR(500) NULL,
        FaviconUrl NVARCHAR(500) NULL,
        WhiteLabelEnabled BIT NOT NULL DEFAULT 0,
        Status NVARCHAR(30) NOT NULL DEFAULT N'Draft',
        PrimaryContrastRatio FLOAT NOT NULL DEFAULT 7.0,
        PublishedByUserID BIGINT NULL,
        PublishedAtUtc DATETIME2 NULL,
        UpdatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_SET_ThemeVersions_Org_Ver UNIQUE (OrganisationID, VersionNumber)
    );
END;

IF OBJECT_ID(N'dbo.SET_DashboardLayouts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SET_DashboardLayouts (
        OrganisationID BIGINT NOT NULL,
        UserID BIGINT NOT NULL,
        WorkspaceKey NVARCHAR(60) NOT NULL,
        OrderedWidgetIdsJson NVARCHAR(MAX) NOT NULL,
        HiddenWidgetIdsJson NVARCHAR(MAX) NOT NULL,
        UpdatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SET_DashboardLayouts PRIMARY KEY (OrganisationID, UserID, WorkspaceKey)
    );
END;

IF OBJECT_ID(N'dbo.SET_UserFavourites', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SET_UserFavourites (
        OrganisationID BIGINT NOT NULL,
        UserID BIGINT NOT NULL,
        RoutePath NVARCHAR(250) NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SET_UserFavourites PRIMARY KEY (OrganisationID, UserID, RoutePath)
    );
END;

IF OBJECT_ID(N'dbo.SET_SettingsChangeHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SET_SettingsChangeHistory (
        ChangeID NVARCHAR(64) NOT NULL PRIMARY KEY,
        OrganisationID BIGINT NULL,
        ActorUserID BIGINT NOT NULL,
        Scope NVARCHAR(40) NOT NULL,
        SettingKey NVARCHAR(120) NOT NULL,
        PreviousValue NVARCHAR(MAX) NULL,
        NewValue NVARCHAR(MAX) NULL,
        Reason NVARCHAR(500) NULL,
        TimestampUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
    CREATE INDEX IX_SET_ChangeHistory_Org_Time ON dbo.SET_SettingsChangeHistory (OrganisationID, TimestampUtc DESC);
END;
