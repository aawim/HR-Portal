namespace HRM.IdentityAccess.Contracts.Interfaces;

public interface IPermissionEvaluator
{
    Task<bool> HasPermissionAsync(
        PermissionEvaluationContext context,
        CancellationToken cancellationToken = default);

    Task<EffectiveAccessResult> GetEffectiveAccessAsync(
        long userId,
        long organisationId,
        CancellationToken cancellationToken = default);

    Task InvalidateUserCacheAsync(long userId, long? organisationId = null, CancellationToken cancellationToken = default);
}

public interface IIamAdministrationService
{
    // Platform & Organisation Config
    IReadOnlyList<IamPermissionDto> GetPermissionCatalogue();
    IReadOnlyList<RoleTemplateDto> GetRoleTemplates();
    IReadOnlyList<OrganisationIamConfigDto> ListOrganisations();
    OrganisationIamConfigDto GetOrEnsureOrganisation(long organisationId, string? name = null);
    OrganisationIamConfigDto UpsertOrganisationConfig(long actorUserId, OrganisationIamConfigDto config);
    OrganisationIamConfigDto ChangeAdministrationMode(long actorUserId, long organisationId, AdministrationMode newMode, string reason);
    OrganisationIamConfigDto ProvisionDemoOrganisation(long actorUserId, long organisationId, string name, int ttlHours = 72);

    // Identities & Memberships
    GlobalUserIdentityDto UpsertGlobalUser(GlobalUserIdentityDto user);
    GlobalUserIdentityDto? GetGlobalUser(long userId);
    IReadOnlyList<OrganisationMembershipDto> ListOrganisationMemberships(long actorUserId, long organisationId, string? search = null, MembershipStatus? status = null, long? roleId = null);
    IReadOnlyList<OrganisationMembershipDto> ListUserMemberships(long userId);
    OrganisationMembershipDto CreateOrUpdateMembership(long actorUserId, OrganisationMembershipDto membership);
    OrganisationMembershipDto ChangeMembershipStatus(long actorUserId, long organisationId, long membershipId, MembershipStatus newStatus, string reason);
    void TransferOrganisationOwnership(long actorUserId, long organisationId, long fromMembershipId, long toMembershipId, string approvalReference);

    // Roles, Templates & Impact Analysis
    IReadOnlyList<IamRoleDto> ListRoles(long organisationId, bool includePlatformRoles = false);
    IamRoleDto CreateCustomRole(long actorUserId, long organisationId, IamRoleDto role);
    IamRoleDto CloneRole(long actorUserId, long organisationId, long sourceRoleId, string newRoleCode, string newRoleName);
    IamRoleDto UpdateCustomRole(long actorUserId, long organisationId, IamRoleDto updatedRole);
    void DeactivateRole(long actorUserId, long organisationId, long roleId, string reason);
    RoleImpactAnalysisDto AnalyzeRoleModificationImpact(long organisationId, long roleId, IEnumerable<string> proposedPermissions);
    RoleComparisonDto CompareRoles(long organisationId, long leftRoleId, long rightRoleId);
    IReadOnlyList<IamRoleDto> ProvisionDefaultRolesFromTemplates(long actorUserId, long organisationId);

    // Role Assignments, Delegation & SoD
    IReadOnlyList<MembershipRoleAssignmentDto> ListMembershipRoleAssignments(long organisationId, long membershipId);
    MembershipRoleAssignmentDto AssignRoleToMembership(long actorUserId, long organisationId, long targetMembershipId, long roleId, List<DataAccessScopeDto> scopes, DateTime? effectiveToUtc = null, string? approvalReference = null);
    void RevokeRoleFromMembership(long actorUserId, long organisationId, long membershipRoleId, string reason);
    IReadOnlyList<MembershipRoleAssignmentDto> BulkAssignRole(long actorUserId, long organisationId, IEnumerable<long> targetMembershipIds, long roleId, List<DataAccessScopeDto> scopes);
    DelegationPolicyDto SaveDelegationPolicy(long actorUserId, long organisationId, DelegationPolicyDto policy);
    IReadOnlyList<DelegationPolicyDto> ListDelegationPolicies(long organisationId);
    SeparationOfDutyRuleDto SaveSeparationOfDutyRule(long actorUserId, SeparationOfDutyRuleDto rule);
    IReadOnlyList<SeparationOfDutyRuleDto> ListSeparationOfDutyRules(long organisationId);

    // Invitations
    CreateInvitationResult CreateInvitation(long actorUserId, long organisationId, string email, string fullName, MembershipType membershipType, List<long> roleIds, List<DataAccessScopeDto> scopes, long? individualId = null, int expiresInHours = 48);
    IReadOnlyList<IamInvitationDto> ListInvitations(long organisationId);
    OrganisationMembershipDto RedeemInvitation(string rawToken, long verifiedUserId, string verifiedEmail);
    void RevokeInvitation(long actorUserId, long organisationId, long invitationId, string reason);

    // Auth Policy, Sessions & Org Switching
    IamAuthPolicyDto GetAuthPolicy(long organisationId);
    IamAuthPolicyDto SaveAuthPolicy(long actorUserId, long organisationId, IamAuthPolicyDto policy);
    IamUserSessionDto CreateSession(long userId, long organisationId, string authProvider, bool mfaVerified, string? ipAddress = null, string? userAgent = null);
    bool ValidateSession(string sessionId, long expectedUserId, long expectedOrganisationId, DateTime? nowUtc = null);
    IReadOnlyList<IamUserSessionDto> ListActiveSessions(long organisationId, long? userId = null);
    void RevokeSession(long actorUserId, long organisationId, string sessionId, string reason);
    void RevokeAllSessionsForMembership(long actorUserId, long organisationId, long membershipId, string reason);
    OrganisationSwitchResult SwitchOrganisation(long userId, long targetOrganisationId, string currentAuthProvider, bool mfaVerified);

    // Temporary / Emergency Access, Maker-Checker & Support Access
    TemporaryAccessGrantDto GrantTemporaryAccess(long actorUserId, long organisationId, TemporaryAccessGrantDto grant);
    void RevokeTemporaryAccess(long actorUserId, long organisationId, long grantId, string reason);
    IReadOnlyList<TemporaryAccessGrantDto> ListTemporaryAccessGrants(long organisationId);

    IamAccessRequestDto SubmitAccessRequest(long requesterUserId, long organisationId, long targetMembershipId, string operationType, string payloadJson, string reason);
    IamAccessRequestDto DecideAccessRequest(long approverUserId, long organisationId, long accessRequestId, bool approve, string notes);
    IReadOnlyList<IamAccessRequestDto> ListAccessRequests(long organisationId);

    SupportAccessRequestDto RequestSupportAccess(long supportOfficerUserId, long organisationId, string ticketReference, string reason, List<string> permissionCodes, List<DataAccessScopeDto> scopes, int durationHours = 2);
    SupportAccessRequestDto ApproveSupportAccess(long orgOwnerUserId, long organisationId, long requestId, bool approve);
    void RevokeSupportAccess(long actorUserId, long organisationId, long requestId, string reason);
    IReadOnlyList<SupportAccessRequestDto> ListSupportAccessRequests(long? organisationId = null);

    // Service Accounts & Access Reviews
    CreateServiceAccountResult CreateServiceAccount(long actorUserId, long? organisationId, string accountName, string purpose, List<string> permissionCodes, int expiresInDays = 90);
    IReadOnlyList<ServiceAccountDto> ListServiceAccounts(long? organisationId = null);
    void RevokeServiceAccount(long actorUserId, long? organisationId, long serviceAccountId, string reason);

    AccessReviewDto StartAccessReview(long actorUserId, long organisationId, string title, string cycle, int dueInDays = 14);
    AccessReviewItemDto RecordAccessReviewDecision(long reviewerUserId, long organisationId, long reviewId, long itemId, AccessReviewOutcome outcome, string reason);
    IReadOnlyList<AccessReviewDto> ListAccessReviews(long organisationId);

    // Employee Lifecycle Hooks
    OrganisationMembershipDto OnboardEmployeeIdentity(long actorUserId, long organisationId, long userId, long individualId, string email, string fullName, long? departmentId = null);
    void ProcessInternalTransfer(long actorUserId, long organisationId, long membershipId, long newDepartmentId, string reason);
    OrganisationMembershipDto ProcessExternalTransfer(long actorUserId, long sourceOrgId, long targetOrgId, long userId, string reason);
    void OffboardEmployeeIdentity(long actorUserId, long organisationId, long membershipId, string reason);

    // Dashboards, Security Events & Legacy Migration
    IamPlatformDashboardDto GetPlatformDashboard();
    IamOrganisationDashboardDto GetOrganisationDashboard(long organisationId);
    IReadOnlyList<IamSecurityEventDto> ListSecurityEvents(long? organisationId = null, int take = 100);
    LegacyIamMigrationReportDto GenerateLegacyMigrationReport(int legacyUserCount, int platformAdmins, int orgAdmins, int employees, IEnumerable<string>? ambiguousRecords = null);
}
