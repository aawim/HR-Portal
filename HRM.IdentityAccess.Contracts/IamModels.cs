namespace HRM.IdentityAccess.Contracts;

public sealed class GlobalUserIdentityDto
{
    public long UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsPlatformSuperAdmin { get; set; }
    public bool IsDemoAccount { get; set; }
    public bool MfaEnrolled { get; set; }
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
    public List<ExternalIdentityLinkDto> ExternalIdentities { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ExternalIdentityLinkDto
{
    public string Provider { get; set; } = string.Empty; // efaas | local | entra | google | oidc | saml
    public string Issuer { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public DateTime LinkedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class OrganisationIamConfigDto
{
    public long OrganisationId { get; set; }
    public string OrganisationName { get; set; } = string.Empty;
    public string OrganisationType { get; set; } = "PrivateCompany";
    public AdministrationMode AdministrationMode { get; set; } = AdministrationMode.Delegated;
    public bool IsSuspended { get; set; }
    public bool IsDemoEnvironment { get; set; }
    public DateTime? DemoExpiresAtUtc { get; set; }
    public string SubscriptionPlanCode { get; set; } = "ENTERPRISE";
    public bool SubscriptionActive { get; set; } = true;
    public HashSet<string> EnabledEntitlements { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public int MaxActiveUsers { get; set; } = 500;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class OrganisationMembershipDto
{
    public long MembershipId { get; set; }
    public long UserId { get; set; }
    public long OrganisationId { get; set; }
    public long? IndividualId { get; set; }
    public string UserDisplayName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public MembershipType MembershipType { get; set; } = MembershipType.Employee;
    public MembershipStatus Status { get; set; } = MembershipStatus.Active;
    public bool IsDefaultOrganisation { get; set; }
    public bool IsOrganisationOwner { get; set; }
    public bool AdminPortalEnabled { get; set; }
    public bool OnlinePortalEnabled { get; set; } = true;
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EffectiveToUtc { get; set; }
    public int PermissionVersion { get; set; } = 1;
    public long CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class IamPermissionDto
{
    public string PermissionCode { get; set; } = string.Empty;
    public string PermissionName { get; set; } = string.Empty;
    public string ModuleCode { get; set; } = string.Empty;
    public string ResourceCode { get; set; } = string.Empty;
    public string ActionCode { get; set; } = string.Empty;
    public PermissionScope Scope { get; set; } = PermissionScope.Organisation;
    public PermissionRiskLevel RiskLevel { get; set; } = PermissionRiskLevel.Low;
    public List<string> DependsOnCodes { get; set; } = [];
    public string? RequiredFeatureKey { get; set; }
    public bool IsSystemPermission { get; set; }
    public bool IsDelegatable { get; set; } = true;
    public bool RequiresApproval { get; set; }
    public bool RequiresMfa { get; set; }
    public List<DataAccessScopeType> ApplicableScopes { get; set; } = [DataAccessScopeType.Organisation];
    public bool IsActive { get; set; } = true;
}

public sealed class DataAccessScopeDto
{
    public long ScopeId { get; set; }
    public long OrganisationId { get; set; }
    public DataAccessScopeType ScopeType { get; set; } = DataAccessScopeType.Organisation;
    public long? TargetEntityId { get; set; }
    public string TargetLabel { get; set; } = "Entire Organisation";
    public bool IncludeDescendants { get; set; } = true;
}

public sealed class IamRoleDto
{
    public long RoleId { get; set; }
    public long? OrganisationId { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RoleScope Scope { get; set; } = RoleScope.Organisation;
    public string? TemplateCode { get; set; }
    public int? TemplateVersion { get; set; }
    public bool IsSystemRole { get; set; }
    public bool IsProtected { get; set; }
    public bool IsAssignable { get; set; } = true;
    public bool IsDelegatable { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public List<string> PermissionCodes { get; set; } = [];
    public List<DataAccessScopeDto> DefaultScopes { get; set; } = [];
    public int AssignedUserCount { get; set; }
    public DateTime ModifiedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class RoleTemplateDto
{
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public string Description { get; set; } = string.Empty;
    public List<string> PermissionCodes { get; set; } = [];
    public DataAccessScopeType DefaultScopeType { get; set; } = DataAccessScopeType.Organisation;
    public bool IsProtected { get; set; } = true;
}

public sealed class MembershipRoleAssignmentDto
{
    public long MembershipRoleId { get; set; }
    public long MembershipId { get; set; }
    public long OrganisationId { get; set; }
    public long RoleId { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public List<DataAccessScopeDto> Scopes { get; set; } = [];
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EffectiveToUtc { get; set; }
    public long AssignedByUserId { get; set; }
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Active";
    public string? ApprovalReference { get; set; }
}

public sealed class DelegationPolicyDto
{
    public long PolicyId { get; set; }
    public long OrganisationId { get; set; }
    public long DelegatorMembershipId { get; set; }
    public long DelegateMembershipId { get; set; }
    public List<string> AllowedPermissionCodes { get; set; } = [];
    public List<DataAccessScopeDto> AllowedScopes { get; set; } = [];
    public PermissionRiskLevel MaxRiskLevel { get; set; } = PermissionRiskLevel.Medium;
    public bool CanCreateRoles { get; set; }
    public bool CanAssignRoles { get; set; } = true;
    public bool CanManageUsers { get; set; } = true;
    public DateTime? ExpiresAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class SeparationOfDutyRuleDto
{
    public long RuleId { get; set; }
    public long? OrganisationId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public string ConflictingPermissionA { get; set; } = string.Empty;
    public string ConflictingPermissionB { get; set; } = string.Empty;
    public bool IsMandatoryPlatformRule { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class IamInvitationDto
{
    public long InvitationId { get; set; }
    public long OrganisationId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public long? IndividualId { get; set; }
    public MembershipType MembershipType { get; set; } = MembershipType.Employee;
    public List<long> RoleIds { get; set; } = [];
    public List<DataAccessScopeDto> Scopes { get; set; } = [];
    public string TokenHash { get; set; } = string.Empty;
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    public DateTime ExpiresAtUtc { get; set; }
    public long CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public long? RedeemedByUserId { get; set; }
    public DateTime? RedeemedAtUtc { get; set; }
}

public sealed record CreateInvitationResult(IamInvitationDto Invitation, string OneTimeRawToken);

public sealed class IamAuthPolicyDto
{
    public long OrganisationId { get; set; }
    public List<string> EnabledProviders { get; set; } = ["local", "oidc", "entra", "google", "efaas"];
    public bool MandatorySso { get; set; }
    public List<string> AllowedEmailDomains { get; set; } = [];
    public bool RequireMfaForAll { get; set; }
    public bool RequireMfaForAdmins { get; set; } = true;
    public int SessionDurationMinutes { get; set; } = 480;
    public int InactivityTimeoutMinutes { get; set; } = 60;
    public int MaxFailedLogins { get; set; } = 5;
    public int MinPasswordLength { get; set; } = 12;
    public bool AllowPasskeys { get; set; } = true;
    public bool PreserveEfaas { get; set; } = true;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class IamUserSessionDto
{
    public string SessionId { get; set; } = Guid.NewGuid().ToString("N");
    public long UserId { get; set; }
    public long OrganisationId { get; set; }
    public long MembershipId { get; set; }
    public string AuthProvider { get; set; } = "local";
    public bool MfaVerified { get; set; }
    public string SecurityStampSnapshot { get; set; } = string.Empty;
    public int PermissionVersionSnapshot { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastActivityAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddHours(8);
    public bool IsRevoked { get; set; }
    public string? RevokedReason { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

public sealed class TemporaryAccessGrantDto
{
    public long GrantId { get; set; }
    public long OrganisationId { get; set; }
    public long TargetMembershipId { get; set; }
    public long RequestedByUserId { get; set; }
    public long? ApprovedByUserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool IsEmergency { get; set; }
    public bool RequiresMfa { get; set; } = true;
    public List<string> PermissionCodes { get; set; } = [];
    public List<DataAccessScopeDto> Scopes { get; set; } = [];
    public DateTime StartsAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddHours(4);
    public string Status { get; set; } = "Active"; // PendingApproval | Active | Expired | Revoked
    public DateTime? RevokedAtUtc { get; set; }
}

public sealed class SupportAccessRequestDto
{
    public long RequestId { get; set; }
    public long OrganisationId { get; set; }
    public long SupportOfficerUserId { get; set; }
    public string TicketReference { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public List<string> RequestedPermissionCodes { get; set; } = [];
    public List<DataAccessScopeDto> Scopes { get; set; } = [];
    public bool ReadOnlyDefault { get; set; } = true;
    public SupportAccessStatus Status { get; set; } = SupportAccessStatus.PendingOwnerApproval;
    public long? ApprovedByOwnerUserId { get; set; }
    public bool MfaVerified { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddHours(2);
    public DateTime? RevokedAtUtc { get; set; }
}

public sealed class IamAccessRequestDto
{
    public long AccessRequestId { get; set; }
    public long OrganisationId { get; set; }
    public long RequesterUserId { get; set; }
    public long TargetMembershipId { get; set; }
    public string OperationType { get; set; } = string.Empty; // OwnershipTransfer | PrivilegedRole | HighRiskPermission | MfaPolicyChange | DelegationExpansion
    public string PayloadJson { get; set; } = "{}";
    public string Reason { get; set; } = string.Empty;
    public AccessRequestStatus Status { get; set; } = AccessRequestStatus.PendingApproval;
    public long? ApproverUserId { get; set; }
    public string? ApproverNotes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAtUtc { get; set; }
}

public sealed class ServiceAccountDto
{
    public long ServiceAccountId { get; set; }
    public long? OrganisationId { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public List<string> PermissionCodes { get; set; } = [];
    public string SecretHash { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddDays(90);
    public DateTime? LastUsedAtUtc { get; set; }
    public bool IsRevoked { get; set; }
    public bool AllowInteractiveLogin { get; set; }
}

public sealed record CreateServiceAccountResult(ServiceAccountDto Account, string OneTimeRawSecret);

public sealed class AccessReviewDto
{
    public long ReviewId { get; set; }
    public long OrganisationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Cycle { get; set; } = "Quarterly"; // Monthly | Quarterly | Annual | Custom
    public AccessReviewStatus Status { get; set; } = AccessReviewStatus.Open;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime DueAtUtc { get; set; } = DateTime.UtcNow.AddDays(14);
    public List<AccessReviewItemDto> Items { get; set; } = [];
}

public sealed class AccessReviewItemDto
{
    public long ItemId { get; set; }
    public long ReviewId { get; set; }
    public long MembershipId { get; set; }
    public long UserId { get; set; }
    public string UserDisplayName { get; set; } = string.Empty;
    public string ReviewCategory { get; set; } = "PrivilegedAdmin";
    public List<string> CurrentRoles { get; set; } = [];
    public AccessReviewOutcome Outcome { get; set; } = AccessReviewOutcome.Pending;
    public long? ReviewerUserId { get; set; }
    public string? DecisionReason { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
}

public sealed class IamSecurityEventDto
{
    public string EventId { get; set; } = Guid.NewGuid().ToString("N");
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString("N");
    public long? OrganisationId { get; set; }
    public long ActorUserId { get; set; }
    public long? ActorMembershipId { get; set; }
    public long? TargetUserId { get; set; }
    public long? TargetMembershipId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public string? BeforeStateJson { get; set; }
    public string? AfterStateJson { get; set; }
    public string Result { get; set; } = "Allowed";
    public string? Reason { get; set; }
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public string SourceContext { get; set; } = "HRM.Api";
}

public sealed class PermissionEvaluationContext
{
    public long UserId { get; set; }
    public long OrganisationId { get; set; }
    public string PermissionCode { get; set; } = string.Empty;
    public string? SessionId { get; set; }
    public DataAccessScopeType? RequiredScopeType { get; set; }
    public long? TargetEntityId { get; set; }
    public long? TargetOwnerUserId { get; set; }
    public bool MfaVerified { get; set; }
    public string? AuthProvider { get; set; }
    public DateTime? EvaluationTimeUtc { get; set; }
}

public sealed class PermissionGrantTraceDto
{
    public string PermissionCode { get; set; } = string.Empty;
    public string GrantedThrough { get; set; } = string.Empty;
    public long OrganisationId { get; set; }
    public List<DataAccessScopeDto> Scopes { get; set; } = [];
    public DateTime EffectiveFromUtc { get; set; }
    public DateTime? EffectiveToUtc { get; set; }
    public string Status { get; set; } = "Active";
    public bool IsBlockedByEntitlement { get; set; }
    public string? RestrictionNote { get; set; }
}

public sealed class EffectiveAccessResult
{
    public long UserId { get; set; }
    public long OrganisationId { get; set; }
    public long? MembershipId { get; set; }
    public bool IsAuthorisedInOrganisation { get; set; }
    public string? DenyReason { get; set; }
    public int MembershipPermissionVersion { get; set; }
    public List<PermissionGrantTraceDto> Grants { get; set; } = [];
    public HashSet<string> EffectivePermissionCodes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed record RoleImpactAnalysisDto(
    long RoleId,
    int AffectedUserCount,
    IReadOnlyList<string> AddedPermissions,
    IReadOnlyList<string> RemovedPermissions,
    IReadOnlyList<string> HighRiskAdditions,
    bool RequiresApproval);

public sealed record RoleComparisonDto(
    long LeftRoleId,
    string LeftRoleName,
    long RightRoleId,
    string RightRoleName,
    IReadOnlyList<string> SharedPermissions,
    IReadOnlyList<string> OnlyInLeft,
    IReadOnlyList<string> OnlyInRight);

public sealed record OrganisationSwitchResult(
    bool Succeeded,
    long TargetOrganisationId,
    bool RequiresAdditionalAuth,
    string? RequiredAuthAction,
    string? FailureReason,
    EffectiveAccessResult? EffectiveAccess);

public sealed record IamPlatformDashboardDto(
    int TotalOrganisations,
    int ActiveOrganisations,
    int SuspendedOrganisations,
    int DemoOrganisations,
    int TotalActiveMemberships,
    int PendingSupportRequests,
    int SecurityAlertsLast24h,
    Dictionary<string, int> AdministrationModeDistribution);

public sealed record IamOrganisationDashboardDto(
    long OrganisationId,
    AdministrationMode AdministrationMode,
    int TotalUsers,
    int ActiveMemberships,
    int SuspendedMemberships,
    int PendingInvitations,
    int OrganisationAdministrators,
    int CustomRoles,
    int PrivilegedUsers,
    int UsersMissingRequiredMfa,
    int ExpiringTemporaryAccess,
    int PendingAccessRequests,
    int OpenAccessReviews,
    int RecentSecurityEvents,
    int ActiveSeatLimit);

public sealed record LegacyIamMigrationReportDto(
    int LegacyUsersInventoried,
    int PlatformAdminsMapped,
    int OrganisationAdminsMapped,
    int EmployeesMapped,
    int AmbiguousMappingsFlagged,
    IReadOnlyList<string> FlaggedItems,
    bool SafeToApply);
