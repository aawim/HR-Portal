namespace HRM.IdentityAccess.Contracts;

public enum AdministrationMode
{
    Centralized = 1,
    Delegated = 2,
    Hybrid = 3
}

public enum MembershipType
{
    Employee = 1,
    NonEmployeeAdmin = 2,
    OrganisationOwner = 3,
    ExternalAuditor = 4,
    ExternalConsultant = 5,
    TemporaryUser = 6,
    CrossOrgAuthorised = 7,
    ServiceIdentity = 8,
    IntegrationIdentity = 9,
    DemoUser = 10
}

public enum MembershipStatus
{
    Pending = 1,
    Active = 2,
    Suspended = 3,
    Revoked = 4,
    Expired = 5
}

public enum RoleScope
{
    Platform = 1,
    Organisation = 2
}

public enum PermissionScope
{
    Platform = 1,
    Organisation = 2
}

public enum PermissionRiskLevel
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum DataAccessScopeType
{
    Organisation = 1,
    Subsidiary = 2,
    Division = 3,
    Region = 4,
    Branch = 5,
    Location = 6,
    Department = 7,
    Section = 8,
    Team = 9,
    SubTeam = 10,
    Project = 11,
    Employee = 12,
    OwnRecords = 13,
    DirectReports = 14,
    ReportingHierarchy = 15
}

public enum InvitationStatus
{
    Pending = 1,
    Redeemed = 2,
    Expired = 3,
    Revoked = 4
}

public enum AccessRequestStatus
{
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Executed = 4,
    Cancelled = 5,
    Expired = 6
}

public enum SupportAccessStatus
{
    PendingOwnerApproval = 1,
    Active = 2,
    Expired = 3,
    Revoked = 4,
    Rejected = 5
}

public enum AccessReviewStatus
{
    Open = 1,
    Completed = 2,
    Cancelled = 3
}

public enum AccessReviewOutcome
{
    Pending = 1,
    Confirmed = 2,
    ModificationRequired = 3,
    RevocationRequested = 4,
    Revoked = 5,
    Expired = 6
}
