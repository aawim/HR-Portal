using HRM.IdentityAccess.Contracts;
using HRM.IdentityAccess.Contracts.Interfaces;
using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers.IdentityAccess;

[ApiController]
[Route("api/iam")]
[Authorize]
public sealed class IdentityAccessController : ControllerBase
{
    private readonly IIamAdministrationService _iam;
    private readonly IPermissionEvaluator _evaluator;
    private readonly IUserAccessService _userAccess;

    public IdentityAccessController(
        IIamAdministrationService iam,
        IPermissionEvaluator evaluator,
        IUserAccessService userAccess)
    {
        _iam = iam;
        _evaluator = evaluator;
        _userAccess = userAccess;
    }

    private async Task<(long UserId, long OrgId, bool IsSuperAdmin)> EnsureActorSyncedAsync()
    {
        var actor = await _userAccess.RequireContextAsync();
        var userId = actor.UserId > 0 ? actor.UserId : 1;
        var orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.BusinessEntityId;
        if (orgId <= 0) orgId = 1;

        var existingUser = _iam.GetGlobalUser(userId);
        if (existingUser is null)
        {
            _iam.UpsertGlobalUser(new GlobalUserIdentityDto
            {
                UserId = userId,
                Email = !string.IsNullOrWhiteSpace(actor.Username) && actor.Username.Contains('@') ? actor.Username : $"user{userId}@peopleaxis.local",
                DisplayName = actor.FullName ?? $"User #{userId}",
                IsActive = true,
                IsPlatformSuperAdmin = actor.IsSuperAdministrator,
                MfaEnrolled = true
            });
        }

        _iam.GetOrEnsureOrganisation(orgId, actor.Organisation?.OrganisationName);

        var isAdmin = actor.IsSuperAdministrator || await _userAccess.HasPermissionAsync("Admin");
        var memberships = _iam.ListUserMemberships(userId);
        if (!memberships.Any(m => m.OrganisationId == orgId))
        {
            _iam.CreateOrUpdateMembership(userId, new OrganisationMembershipDto
            {
                UserId = userId,
                OrganisationId = orgId,
                IndividualId = actor.IndividualId > 0 ? actor.IndividualId : null,
                UserDisplayName = actor.FullName ?? $"User #{userId}",
                UserEmail = !string.IsNullOrWhiteSpace(actor.Username) && actor.Username.Contains('@') ? actor.Username : $"user{userId}@peopleaxis.local",
                MembershipType = isAdmin ? MembershipType.OrganisationOwner : MembershipType.Employee,
                Status = MembershipStatus.Active,
                IsDefaultOrganisation = true,
                IsOrganisationOwner = isAdmin,
                AdminPortalEnabled = isAdmin,
                OnlinePortalEnabled = true
            });
            _iam.ProvisionDefaultRolesFromTemplates(userId, orgId);
        }

        return (userId, orgId, actor.IsSuperAdministrator);
    }

    // --- Catalogue ---
    [HttpGet("catalogue/permissions")]
    public ActionResult<IReadOnlyList<IamPermissionDto>> GetPermissions() => Ok(_iam.GetPermissionCatalogue());

    [HttpGet("catalogue/role-templates")]
    public ActionResult<IReadOnlyList<RoleTemplateDto>> GetRoleTemplates() => Ok(_iam.GetRoleTemplates());

    // --- Platform Administration ---
    [HttpGet("platform/dashboard")]
    public async Task<ActionResult<IamPlatformDashboardDto>> GetPlatformDashboard()
    {
        var (_, _, isSuper) = await EnsureActorSyncedAsync();
        if (!isSuper) return Forbid();
        return Ok(_iam.GetPlatformDashboard());
    }

    [HttpGet("platform/organisations")]
    public async Task<ActionResult<IReadOnlyList<OrganisationIamConfigDto>>> ListPlatformOrganisations()
    {
        var (_, _, isSuper) = await EnsureActorSyncedAsync();
        if (!isSuper) return Forbid();
        return Ok(_iam.ListOrganisations());
    }

    [HttpPut("platform/organisations/{organisationId:long}/mode")]
    public async Task<ActionResult<OrganisationIamConfigDto>> ChangeAdminMode(long organisationId, [FromBody] ChangeAdminModeRequest request)
    {
        var (userId, _, isSuper) = await EnsureActorSyncedAsync();
        if (!isSuper) return Forbid();
        return Ok(_iam.ChangeAdministrationMode(userId, organisationId, request.Mode, request.Reason));
    }

    [HttpPost("platform/demo-organisations")]
    public async Task<ActionResult<OrganisationIamConfigDto>> ProvisionDemoOrg([FromBody] ProvisionDemoOrgRequest request)
    {
        var (userId, _, isSuper) = await EnsureActorSyncedAsync();
        if (!isSuper) return Forbid();
        return Ok(_iam.ProvisionDemoOrganisation(userId, request.OrganisationId, request.Name, request.TtlHours));
    }

    [HttpGet("platform/support-requests")]
    public async Task<ActionResult<IReadOnlyList<SupportAccessRequestDto>>> ListPlatformSupportRequests()
    {
        var (_, _, isSuper) = await EnsureActorSyncedAsync();
        if (!isSuper) return Forbid();
        return Ok(_iam.ListSupportAccessRequests());
    }

    [HttpPost("platform/support-requests")]
    public async Task<ActionResult<SupportAccessRequestDto>> RequestSupportAccess([FromBody] CreateSupportAccessRequest request)
    {
        var (userId, _, isSuper) = await EnsureActorSyncedAsync();
        if (!isSuper) return Forbid();
        return Ok(_iam.RequestSupportAccess(userId, request.OrganisationId, request.TicketReference, request.Reason, request.PermissionCodes, request.Scopes, request.DurationHours));
    }

    [HttpGet("platform/security-events")]
    public async Task<ActionResult<IReadOnlyList<IamSecurityEventDto>>> ListPlatformSecurityEvents([FromQuery] int take = 100)
    {
        var (_, _, isSuper) = await EnsureActorSyncedAsync();
        if (!isSuper) return Forbid();
        return Ok(_iam.ListSecurityEvents(null, take));
    }

    // --- Organisation Administration ---
    [HttpGet("org/dashboard")]
    public async Task<ActionResult<IamOrganisationDashboardDto>> GetOrgDashboard()
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.GetOrganisationDashboard(orgId));
    }

    [HttpGet("org/memberships")]
    public async Task<ActionResult<IReadOnlyList<OrganisationMembershipDto>>> ListOrgMemberships([FromQuery] string? search = null, [FromQuery] MembershipStatus? status = null, [FromQuery] long? roleId = null)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ListOrganisationMemberships(userId, orgId, search, status, roleId));
    }

    [HttpPost("org/memberships")]
    public async Task<ActionResult<OrganisationMembershipDto>> SaveOrgMembership([FromBody] OrganisationMembershipDto dto)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        dto.OrganisationId = orgId;
        return Ok(_iam.CreateOrUpdateMembership(userId, dto));
    }

    [HttpPost("org/memberships/{membershipId:long}/status")]
    public async Task<ActionResult<OrganisationMembershipDto>> ChangeMembershipStatus(long membershipId, [FromBody] ChangeStatusRequest request)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ChangeMembershipStatus(userId, orgId, membershipId, request.Status, request.Reason));
    }

    [HttpGet("org/memberships/{userId:long}/effective-access")]
    public async Task<ActionResult<EffectiveAccessResult>> GetEffectiveAccess(long userId)
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(await _evaluator.GetEffectiveAccessAsync(userId, orgId));
    }

    [HttpGet("org/roles")]
    public async Task<ActionResult<IReadOnlyList<IamRoleDto>>> ListOrgRoles()
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ListRoles(orgId));
    }

    [HttpPost("org/roles/provision-defaults")]
    public async Task<ActionResult<IReadOnlyList<IamRoleDto>>> ProvisionDefaultRoles()
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ProvisionDefaultRolesFromTemplates(userId, orgId));
    }

    [HttpPost("org/roles")]
    public async Task<ActionResult<IamRoleDto>> CreateCustomRole([FromBody] IamRoleDto role)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.CreateCustomRole(userId, orgId, role));
    }

    [HttpPut("org/roles/{roleId:long}")]
    public async Task<ActionResult<IamRoleDto>> UpdateCustomRole(long roleId, [FromBody] IamRoleDto role)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        role.RoleId = roleId;
        return Ok(_iam.UpdateCustomRole(userId, orgId, role));
    }

    [HttpPost("org/roles/{roleId:long}/impact")]
    public async Task<ActionResult<RoleImpactAnalysisDto>> AnalyzeRoleImpact(long roleId, [FromBody] List<string> proposedPermissions)
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.AnalyzeRoleModificationImpact(orgId, roleId, proposedPermissions));
    }

    [HttpPost("org/memberships/{membershipId:long}/roles")]
    public async Task<ActionResult<MembershipRoleAssignmentDto>> AssignRole(long membershipId, [FromBody] AssignRoleRequest request)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.AssignRoleToMembership(userId, orgId, membershipId, request.RoleId, request.Scopes, request.EffectiveToUtc, request.ApprovalReference));
    }

    [HttpGet("org/invitations")]
    public async Task<ActionResult<IReadOnlyList<IamInvitationDto>>> ListInvitations()
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ListInvitations(orgId));
    }

    [HttpPost("org/invitations")]
    public async Task<ActionResult<CreateInvitationResult>> CreateInvitation([FromBody] CreateInvitationRequest request)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.CreateInvitation(userId, orgId, request.Email, request.FullName, request.MembershipType, request.RoleIds, request.Scopes, request.IndividualId, request.ExpiresInHours));
    }

    [HttpPost("org/invitations/{invitationId:long}/revoke")]
    public async Task<IActionResult> RevokeInvitation(long invitationId, [FromBody] ReasonRequest request)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        _iam.RevokeInvitation(userId, orgId, invitationId, request.Reason);
        return Ok();
    }

    [HttpGet("org/auth-policy")]
    public async Task<ActionResult<IamAuthPolicyDto>> GetAuthPolicy()
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.GetAuthPolicy(orgId));
    }

    [HttpPut("org/auth-policy")]
    public async Task<ActionResult<IamAuthPolicyDto>> SaveAuthPolicy([FromBody] IamAuthPolicyDto policy)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.SaveAuthPolicy(userId, orgId, policy));
    }

    [HttpGet("org/sessions")]
    public async Task<ActionResult<IReadOnlyList<IamUserSessionDto>>> ListSessions()
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ListActiveSessions(orgId));
    }

    [HttpPost("org/sessions/{sessionId}/revoke")]
    public async Task<IActionResult> RevokeSession(string sessionId, [FromBody] ReasonRequest request)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        _iam.RevokeSession(userId, orgId, sessionId, request.Reason);
        return Ok();
    }

    [HttpGet("org/temporary-access")]
    public async Task<ActionResult<IReadOnlyList<TemporaryAccessGrantDto>>> ListTempAccess()
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ListTemporaryAccessGrants(orgId));
    }

    [HttpPost("org/temporary-access")]
    public async Task<ActionResult<TemporaryAccessGrantDto>> GrantTempAccess([FromBody] TemporaryAccessGrantDto grant)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.GrantTemporaryAccess(userId, orgId, grant));
    }

    [HttpGet("org/support-requests")]
    public async Task<ActionResult<IReadOnlyList<SupportAccessRequestDto>>> ListOrgSupportRequests()
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ListSupportAccessRequests(orgId));
    }

    [HttpPost("org/support-requests/{requestId:long}/decision")]
    public async Task<ActionResult<SupportAccessRequestDto>> DecideSupportRequest(long requestId, [FromBody] ApproveRequest request)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ApproveSupportAccess(userId, orgId, requestId, request.Approve));
    }

    [HttpGet("org/service-accounts")]
    public async Task<ActionResult<IReadOnlyList<ServiceAccountDto>>> ListServiceAccounts()
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ListServiceAccounts(orgId));
    }

    [HttpPost("org/service-accounts")]
    public async Task<ActionResult<CreateServiceAccountResult>> CreateServiceAccount([FromBody] CreateServiceAccountRequest request)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.CreateServiceAccount(userId, orgId, request.AccountName, request.Purpose, request.PermissionCodes, request.ExpiresInDays));
    }

    [HttpGet("org/access-reviews")]
    public async Task<ActionResult<IReadOnlyList<AccessReviewDto>>> ListAccessReviews()
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ListAccessReviews(orgId));
    }

    [HttpPost("org/access-reviews")]
    public async Task<ActionResult<AccessReviewDto>> StartAccessReview([FromBody] StartAccessReviewRequest request)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.StartAccessReview(userId, orgId, request.Title, request.Cycle, request.DueInDays));
    }

    [HttpPost("org/access-reviews/{reviewId:long}/items/{itemId:long}")]
    public async Task<ActionResult<AccessReviewItemDto>> DecideAccessReviewItem(long reviewId, long itemId, [FromBody] AccessReviewDecisionRequest request)
    {
        var (userId, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.RecordAccessReviewDecision(userId, orgId, reviewId, itemId, request.Outcome, request.Reason));
    }

    [HttpGet("org/security-events")]
    public async Task<ActionResult<IReadOnlyList<IamSecurityEventDto>>> ListOrgSecurityEvents([FromQuery] int take = 100)
    {
        var (_, orgId, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.ListSecurityEvents(orgId, take));
    }

    [HttpPost("switch-organisation")]
    public async Task<ActionResult<OrganisationSwitchResult>> SwitchOrganisation([FromBody] SwitchOrgRequest request)
    {
        var (userId, _, _) = await EnsureActorSyncedAsync();
        return Ok(_iam.SwitchOrganisation(userId, request.TargetOrganisationId, request.AuthProvider, request.MfaVerified));
    }

    public sealed record ChangeAdminModeRequest(AdministrationMode Mode, string Reason);
    public sealed record ProvisionDemoOrgRequest(long OrganisationId, string Name, int TtlHours = 72);
    public sealed record CreateSupportAccessRequest(long OrganisationId, string TicketReference, string Reason, List<string> PermissionCodes, List<DataAccessScopeDto> Scopes, int DurationHours = 2);
    public sealed record ChangeStatusRequest(MembershipStatus Status, string Reason);
    public sealed record AssignRoleRequest(long RoleId, List<DataAccessScopeDto> Scopes, DateTime? EffectiveToUtc = null, string? ApprovalReference = null);
    public sealed record CreateInvitationRequest(string Email, string FullName, MembershipType MembershipType, List<long> RoleIds, List<DataAccessScopeDto> Scopes, long? IndividualId = null, int ExpiresInHours = 48);
    public sealed record ReasonRequest(string Reason);
    public sealed record ApproveRequest(bool Approve);
    public sealed record CreateServiceAccountRequest(string AccountName, string Purpose, List<string> PermissionCodes, int ExpiresInDays = 90);
    public sealed record StartAccessReviewRequest(string Title, string Cycle = "Quarterly", int DueInDays = 14);
    public sealed record AccessReviewDecisionRequest(AccessReviewOutcome Outcome, string Reason);
    public sealed record SwitchOrgRequest(long TargetOrganisationId, string AuthProvider = "local", bool MfaVerified = true);
}
