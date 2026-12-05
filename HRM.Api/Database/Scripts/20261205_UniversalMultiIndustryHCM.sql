-- =============================================================================
-- DHR / PeopleAxis Universal Multi-Industry Enterprise HCM Extensions
-- Prefix: MI_ (per HRM.Api/Database/Scripts/TableNaming.md)
-- Additive and idempotent: references existing Individuals/Jobs/Organisations without duplication.
-- =============================================================================

IF OBJECT_ID('dbo.MI_IndustryProfiles', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_IndustryProfiles (
        IndustryProfileID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_IndustryProfiles PRIMARY KEY,
        ProfileCode NVARCHAR(64) NOT NULL,
        ProfileName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NOT NULL CONSTRAINT DF_MI_IP_Desc DEFAULT (''),
        ParentProfileCode NVARCHAR(64) NULL,
        IsSystemDefined BIT NOT NULL CONSTRAINT DF_MI_IP_Sys DEFAULT (1),
        IsActive BIT NOT NULL CONSTRAINT DF_MI_IP_Active DEFAULT (1),
        CONSTRAINT UQ_MI_IndustryProfiles_Code UNIQUE (ProfileCode)
    );
END;

IF OBJECT_ID('dbo.MI_OrganisationIndustryProfiles', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_OrganisationIndustryProfiles (
        OrganisationIndustryProfileID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_OrgIndustryProfiles PRIMARY KEY,
        OrganisationID INT NOT NULL,
        PrimaryProfileCode NVARCHAR(64) NOT NULL,
        OwnershipType NVARCHAR(64) NOT NULL,
        LegalEntityType NVARCHAR(64) NOT NULL,
        OperationalActivity NVARCHAR(100) NOT NULL,
        OrganisationSize NVARCHAR(32) NOT NULL,
        JurisdictionCode NVARCHAR(16) NOT NULL CONSTRAINT DF_MI_OIP_Juris DEFAULT ('MV'),
        ComplexityLevel INT NOT NULL CONSTRAINT DF_MI_OIP_Comp DEFAULT (2),
        EnabledCapabilitiesJson NVARCHAR(MAX) NOT NULL,
        SimplifiedNavigationEnabled BIT NOT NULL CONSTRAINT DF_MI_OIP_Simp DEFAULT (0),
        UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_MI_OIP_Updated DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_MI_OrgIndustryProfiles_Org UNIQUE (OrganisationID)
    );
END;

IF OBJECT_ID('dbo.MI_ApprovedPayrollInputs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_ApprovedPayrollInputs (
        InputID BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_ApprovedPayrollInputs PRIMARY KEY,
        OrganisationID INT NOT NULL,
        SourceModule NVARCHAR(64) NOT NULL,
        SourceRecordID NVARCHAR(128) NOT NULL,
        IndividualID INT NOT NULL,
        JobID INT NOT NULL,
        ComponentCode NVARCHAR(64) NOT NULL,
        CalculationMethodCode NVARCHAR(64) NOT NULL,
        Quantity DECIMAL(18,4) NOT NULL,
        Rate DECIMAL(18,4) NOT NULL,
        Amount DECIMAL(18,2) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        EarningPeriodStart DATE NOT NULL,
        EarningPeriodEnd DATE NOT NULL,
        IdempotencyKey NVARCHAR(200) NOT NULL,
        IsApproved BIT NOT NULL CONSTRAINT DF_MI_API_App DEFAULT (0),
        IsConsumedByPayroll BIT NOT NULL CONSTRAINT DF_MI_API_Cons DEFAULT (0),
        ConsumedPayrollRunID INT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_MI_API_Created DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_MI_ApprovedPayrollInputs_Idempotency UNIQUE (OrganisationID, IdempotencyKey)
    );
END;

IF OBJECT_ID('dbo.MI_ExpatriateRecords', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_ExpatriateRecords (
        ExpatriateRecordID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_ExpatriateRecords PRIMARY KEY,
        OrganisationID INT NOT NULL,
        IndividualID INT NOT NULL,
        JobID INT NOT NULL,
        Nationality NVARCHAR(80) NOT NULL,
        PassportNumber NVARCHAR(64) NOT NULL,
        PassportExpiryDate DATE NOT NULL,
        WorkPermitReference NVARCHAR(100) NOT NULL,
        WorkPermitExpiryDate DATE NOT NULL,
        VisaReference NVARCHAR(100) NULL,
        VisaExpiryDate DATE NULL,
        SponsoringOrganisation NVARCHAR(200) NOT NULL,
        MedicalFitnessVerified BIT NOT NULL CONSTRAINT DF_MI_Expat_Med DEFAULT (0),
        InsuranceActive BIT NOT NULL CONSTRAINT DF_MI_Expat_Ins DEFAULT (0)
    );
END;

IF OBJECT_ID('dbo.MI_ServiceChargePeriods', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_ServiceChargePeriods (
        PeriodID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_ServiceChargePeriods PRIMARY KEY,
        OrganisationID INT NOT NULL,
        OperationalLocation NVARCHAR(150) NOT NULL,
        PeriodStart DATE NOT NULL,
        PeriodEnd DATE NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        TotalCollectedAmount DECIMAL(18,2) NOT NULL,
        EligibleDistributionAmount DECIMAL(18,2) NOT NULL,
        ApprovalStatus NVARCHAR(32) NOT NULL,
        IsConsumedByPayroll BIT NOT NULL CONSTRAINT DF_MI_SC_Cons DEFAULT (0)
    );
END;

IF OBJECT_ID('dbo.MI_AccommodationRooms', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_AccommodationRooms (
        RoomID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_AccommodationRooms PRIMARY KEY,
        OrganisationID INT NOT NULL,
        BuildingName NVARCHAR(100) NOT NULL,
        RoomNumber NVARCHAR(32) NOT NULL,
        BedCapacity INT NOT NULL,
        OccupiedBeds INT NOT NULL CONSTRAINT DF_MI_Acc_Occ DEFAULT (0),
        UnderMaintenance BIT NOT NULL CONSTRAINT DF_MI_Acc_Maint DEFAULT (0),
        CONSTRAINT CK_MI_Acc_Capacity CHECK (OccupiedBeds <= BedCapacity)
    );
END;

IF OBJECT_ID('dbo.MI_AccommodationAssignments', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_AccommodationAssignments (
        AssignmentID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_AccommodationAssignments PRIMARY KEY,
        OrganisationID INT NOT NULL,
        RoomID INT NOT NULL CONSTRAINT FK_MI_AccAssign_Room REFERENCES dbo.MI_AccommodationRooms(RoomID),
        IndividualID INT NOT NULL,
        JobID INT NOT NULL,
        CheckInDate DATE NOT NULL,
        CheckOutDate DATE NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_MI_AccAssign_Act DEFAULT (1)
    );
END;

IF OBJECT_ID('dbo.MI_CrewCertifications', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_CrewCertifications (
        CertificationID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_CrewCertifications PRIMARY KEY,
        OrganisationID INT NOT NULL,
        IndividualID INT NOT NULL,
        CertificateType NVARCHAR(100) NOT NULL,
        IssuingAuthority NVARCHAR(150) NOT NULL,
        CertificateNumber NVARCHAR(100) NOT NULL,
        IssueDate DATE NOT NULL,
        ExpiryDate DATE NOT NULL,
        IsVerified BIT NOT NULL CONSTRAINT DF_MI_CrewCert_Ver DEFAULT (0)
    );
END;

IF OBJECT_ID('dbo.MI_TourismTrips', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_TourismTrips (
        TripID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_TourismTrips PRIMARY KEY,
        OrganisationID INT NOT NULL,
        TripType NVARCHAR(64) NOT NULL,
        VesselReference NVARCHAR(100) NOT NULL,
        ScheduledStartUtc DATETIME2(3) NOT NULL,
        ScheduledEndUtc DATETIME2(3) NOT NULL,
        Status NVARCHAR(32) NOT NULL,
        TripAllowanceRate DECIMAL(18,2) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL
    );
END;

IF OBJECT_ID('dbo.MI_FieldAttendanceEvents', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_FieldAttendanceEvents (
        EventID NVARCHAR(64) NOT NULL CONSTRAINT PK_MI_FieldAttendanceEvents PRIMARY KEY,
        OrganisationID INT NOT NULL,
        IndividualID INT NOT NULL,
        JobID INT NOT NULL,
        DeviceID NVARCHAR(100) NOT NULL,
        EventType NVARCHAR(32) NOT NULL,
        DeviceTimestampUtc DATETIME2(3) NOT NULL,
        ServerReceiptUtc DATETIME2(3) NOT NULL,
        GeofenceVerified BIT NOT NULL CONSTRAINT DF_MI_Field_Geo DEFAULT (0),
        CapturedOffline BIT NOT NULL CONSTRAINT DF_MI_Field_Off DEFAULT (0),
        TripOrAssignmentReference NVARCHAR(128) NULL
    );
END;

IF OBJECT_ID('dbo.MI_AcademicWorkloadAssignments', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_AcademicWorkloadAssignments (
        AssignmentID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_AcademicWorkloadAssignments PRIMARY KEY,
        OrganisationID INT NOT NULL,
        IndividualID INT NOT NULL,
        JobID INT NOT NULL,
        CampusCode NVARCHAR(64) NOT NULL,
        AcademicPeriod NVARCHAR(64) NOT NULL,
        ModuleCode NVARCHAR(64) NOT NULL,
        WorkloadCategory NVARCHAR(64) NOT NULL,
        ApprovedUnits DECIMAL(18,2) NOT NULL,
        RatePerUnit DECIMAL(18,2) NOT NULL,
        CurrencyCode NVARCHAR(8) NOT NULL,
        IsVerifiedBySupervisor BIT NOT NULL CONSTRAINT DF_MI_Acad_Sup DEFAULT (0),
        IsApprovedByAdmin BIT NOT NULL CONSTRAINT DF_MI_Acad_Adm DEFAULT (0),
        PayrollInputIdempotencyKey NVARCHAR(200) NULL
    );
END;

IF OBJECT_ID('dbo.MI_ProjectFundingAllocations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_ProjectFundingAllocations (
        AllocationID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_ProjectFundingAllocations PRIMARY KEY,
        OrganisationID INT NOT NULL,
        JobID INT NOT NULL,
        DonorOrGrantCode NVARCHAR(100) NOT NULL,
        ProjectCode NVARCHAR(100) NOT NULL,
        AllocationPercentage DECIMAL(5,2) NOT NULL,
        EffectiveFrom DATE NOT NULL,
        EffectiveTo DATE NULL
    );
END;

IF OBJECT_ID('dbo.MI_VolunteerRecords', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MI_VolunteerRecords (
        VolunteerID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MI_VolunteerRecords PRIMARY KEY,
        OrganisationID INT NOT NULL,
        IndividualID INT NOT NULL,
        ProgrammeName NVARCHAR(200) NOT NULL,
        LoggedHours DECIMAL(10,2) NOT NULL CONSTRAINT DF_MI_Vol_Hrs DEFAULT (0),
        ApprovedReimbursementAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_MI_Vol_Reimb DEFAULT (0),
        IsExcludedFromEmployeePayroll BIT NOT NULL CONSTRAINT DF_MI_Vol_Excl DEFAULT (1)
    );
END;
