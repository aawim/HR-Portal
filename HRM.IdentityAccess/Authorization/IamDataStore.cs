using System.Collections.Concurrent;
using HRM.Core.Constants;
using HRM.IdentityAccess.Contracts;
using HRM.IdentityAccess.Permissions;

namespace HRM.IdentityAccess.Authorization;

/// <summary>
/// Thread-safe, tenant-partitioned IAM state store designed for write-through SQL persistence
/// and startup hydration while remaining decoupled from EF Core DbContext internals.
/// </summary>
public sealed class IamDataStore
{
    public ConcurrentDictionary<long, GlobalUserIdentityDto> Users { get; } = new();
    public ConcurrentDictionary<long, OrganisationIamConfigDto> Organisations { get; } = new();
    public ConcurrentDictionary<long, OrganisationMembershipDto> Memberships { get; } = new();
    public ConcurrentDictionary<long, IamRoleDto> Roles { get; } = new();
    public ConcurrentDictionary<long, MembershipRoleAssignmentDto> MembershipRoles { get; } = new();
    public ConcurrentDictionary<long, DelegationPolicyDto> DelegationPolicies { get; } = new();
    public ConcurrentDictionary<long, SeparationOfDutyRuleDto> SodRules { get; } = new();
    public ConcurrentDictionary<long, IamInvitationDto> Invitations { get; } = new();
    public ConcurrentDictionary<long, IamAuthPolicyDto> AuthPolicies { get; } = new();
    public ConcurrentDictionary<string, IamUserSessionDto> Sessions { get; } = new(StringComparer.Ordinal);
    public ConcurrentDictionary<long, TemporaryAccessGrantDto> TemporaryGrants { get; } = new();
    public ConcurrentDictionary<long, IamAccessRequestDto> AccessRequests { get; } = new();
    public ConcurrentDictionary<long, SupportAccessRequestDto> SupportAccessRequests { get; } = new();
    public ConcurrentDictionary<long, ServiceAccountDto> ServiceAccounts { get; } = new();
    public ConcurrentDictionary<long, AccessReviewDto> AccessReviews { get; } = new();
    public ConcurrentQueue<IamSecurityEventDto> SecurityEvents { get; } = new();

    private long _nextMembershipId = 1000;
    private long _nextRoleId = 1000;
    private long _nextMembershipRoleId = 1000;
    private long _nextDelegationId = 1000;
    private long _nextSodRuleId = 100;
    private long _nextInvitationId = 1000;
    private long _nextTempGrantId = 1000;
    private long _nextAccessRequestId = 1000;
    private long _nextSupportRequestId = 1000;
    private long _nextServiceAccountId = 1000;
    private long _nextAccessReviewId = 1000;
    private long _nextAccessReviewItemId = 1000;

    public long NextMembershipId() => Interlocked.Increment(ref _nextMembershipId);
    public long NextRoleId() => Interlocked.Increment(ref _nextRoleId);
    public long NextMembershipRoleId() => Interlocked.Increment(ref _nextMembershipRoleId);
    public long NextDelegationId() => Interlocked.Increment(ref _nextDelegationId);
    public long NextSodRuleId() => Interlocked.Increment(ref _nextSodRuleId);
    public long NextInvitationId() => Interlocked.Increment(ref _nextInvitationId);
    public long NextTempGrantId() => Interlocked.Increment(ref _nextTempGrantId);
    public long NextAccessRequestId() => Interlocked.Increment(ref _nextAccessRequestId);
    public long NextSupportRequestId() => Interlocked.Increment(ref _nextSupportRequestId);
    public long NextServiceAccountId() => Interlocked.Increment(ref _nextServiceAccountId);
    public long NextAccessReviewId() => Interlocked.Increment(ref _nextAccessReviewId);
    public long NextAccessReviewItemId() => Interlocked.Increment(ref _nextAccessReviewItemId);

    public IamDataStore()
    {
        foreach (var rule in MasterPermissionCatalogue.MandatoryPlatformSodRules)
            SodRules[rule.RuleId] = rule;

        // Seed default platform protected role
        Roles[1] = new IamRoleDto
        {
            RoleId = 1,
            OrganisationId = null,
            RoleCode = "PLATFORM_SUPER_ADMIN",
            RoleName = "Platform Super Administrator",
            Description = "Platform governance, subscriptions, onboarding, and security oversight.",
            Scope = RoleScope.Platform,
            IsSystemRole = true,
            IsProtected = true,
            IsAssignable = false,
            IsDelegatable = false,
            IsActive = true,
            PermissionCodes = MasterPermissionCatalogue.All
                .Where(p => p.Scope == PermissionScope.Platform)
                .Select(p => p.PermissionCode)
                .ToList()
        };

        // Seed default organisation 1 with standard entitlements for immediate out-of-box usability
        Organisations[1] = new OrganisationIamConfigDto
        {
            OrganisationId = 1,
            OrganisationName = "PeopleAxis Enterprise Tenant",
            OrganisationType = "Enterprise",
            AdministrationMode = AdministrationMode.Delegated,
            SubscriptionPlanCode = "ENTERPRISE",
            SubscriptionActive = true,
            MaxActiveUsers = 1000,
            EnabledEntitlements = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                FeatureKeys.CoreEmployees,
                FeatureKeys.TimeAttendance,
                FeatureKeys.LeaveManagement,
                FeatureKeys.PayrollProcessing,
                FeatureKeys.RecruitmentManagement,
                FeatureKeys.WorkProjects,
                FeatureKeys.AssetsManagement,
                FeatureKeys.ConnectIntranet
            }
        };
    }

    public void RecordEvent(IamSecurityEventDto evt)
    {
        SecurityEvents.Enqueue(evt);
        while (SecurityEvents.Count > 5000 && SecurityEvents.TryDequeue(out _)) { }
    }
}
