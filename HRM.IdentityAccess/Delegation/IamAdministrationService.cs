using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HRM.IdentityAccess.Authorization;
using HRM.IdentityAccess.Contracts;
using HRM.IdentityAccess.Contracts.Interfaces;
using HRM.IdentityAccess.Permissions;

namespace HRM.IdentityAccess.Delegation;

/// <summary>
/// Enterprise Multi-Tenant IAM Administration Service.
/// Enforces tenant isolation, delegation ceilings, privilege-escalation prevention,
/// Separation of Duties (SoD), Maker-Checker approvals, last-owner protection,
/// cryptographic single-use invitations, and immediate permission/session revocation.
/// </summary>
public sealed class IamAdministrationService : IIamAdministrationService
{
    private readonly IamDataStore _store;
    private readonly IPermissionEvaluator _evaluator;

    public IamAdministrationService(IamDataStore store, IPermissionEvaluator evaluator)
    {
        _store = store;
        _evaluator = evaluator;
    }

    // -------------------------------------------------------------------------
    // Platform & Organisation Configuration
    // -------------------------------------------------------------------------
    public IReadOnlyList<IamPermissionDto> GetPermissionCatalogue() => MasterPermissionCatalogue.All;

    public IReadOnlyList<RoleTemplateDto> GetRoleTemplates() => MasterPermissionCatalogue.DefaultTemplates;

    public IReadOnlyList<OrganisationIamConfigDto> ListOrganisations() =>
        _store.Organisations.Values.OrderBy(o => o.OrganisationId).ToList();

    public OrganisationIamConfigDto GetOrEnsureOrganisation(long organisationId, string? name = null) =>
        _store.Organisations.GetOrAdd(organisationId, id => new OrganisationIamConfigDto
        {
            OrganisationId = id,
            OrganisationName = string.IsNullOrWhiteSpace(name) ? $"Organisation #{id}" : name,
            AdministrationMode = AdministrationMode.Delegated,
            SubscriptionActive = true
        });

    public OrganisationIamConfigDto UpsertOrganisationConfig(long actorUserId, OrganisationIamConfigDto config)
    {
        RequirePlatformSuperAdmin(actorUserId, "UpsertOrganisationConfig");
        config.UpdatedAtUtc = DateTime.UtcNow;
        _store.Organisations[config.OrganisationId] = config;
        Audit(actorUserId, config.OrganisationId, "OrganisationConfig.Upsert", "Organisation", config.OrganisationId.ToString(), "Allowed", null, config);
        return config;
    }

    public OrganisationIamConfigDto ChangeAdministrationMode(long actorUserId, long organisationId, AdministrationMode newMode, string reason)
    {
        RequirePlatformSuperAdmin(actorUserId, "ChangeAdministrationMode");
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("A reason is required to change organisation administration mode.");

        var org = GetOrEnsureOrganisation(organisationId);
        if (newMode == AdministrationMode.Delegated)
        {
            var hasActiveOwnerOrAdmin = _store.Memberships.Values.Any(m =>
                m.OrganisationId == organisationId &&
                m.Status == MembershipStatus.Active &&
                (m.IsOrganisationOwner || m.AdminPortalEnabled));

            if (!hasActiveOwnerOrAdmin)
                throw new InvalidOperationException("Cannot switch to DELEGATED mode without at least one active Organisation Owner or Administrator.");
        }

        var before = org.AdministrationMode;
        org.AdministrationMode = newMode;
        org.UpdatedAtUtc = DateTime.UtcNow;
        Audit(actorUserId, organisationId, "Organisation.AdministrationModeChanged", "Organisation", organisationId.ToString(), "Allowed", before, newMode, reason);
        return org;
    }

    public OrganisationIamConfigDto ProvisionDemoOrganisation(long actorUserId, long organisationId, string name, int ttlHours = 72)
    {
        RequirePlatformSuperAdmin(actorUserId, "ProvisionDemoOrganisation");
        var org = new OrganisationIamConfigDto
        {
            OrganisationId = organisationId,
            OrganisationName = name,
            OrganisationType = "Demo",
            AdministrationMode = AdministrationMode.Delegated,
            IsDemoEnvironment = true,
            DemoExpiresAtUtc = DateTime.UtcNow.AddHours(Math.Clamp(ttlHours, 1, 720)),
            SubscriptionPlanCode = "DEMO",
            SubscriptionActive = true,
            MaxActiveUsers = 25,
            EnabledEntitlements = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                HRM.Core.Constants.FeatureKeys.CoreEmployees,
                HRM.Core.Constants.FeatureKeys.TimeAttendance,
                HRM.Core.Constants.FeatureKeys.LeaveManagement,
                HRM.Core.Constants.FeatureKeys.PayrollProcessing
            }
        };
        _store.Organisations[organisationId] = org;

        // Configure commercial demo auth without eFaas requirement
        _store.AuthPolicies[organisationId] = new IamAuthPolicyDto
        {
            OrganisationId = organisationId,
            EnabledProviders = ["local"],
            PreserveEfaas = false,
            RequireMfaForAdmins = false,
            SessionDurationMinutes = 120
        };

        ProvisionDefaultRolesFromTemplates(actorUserId, organisationId);
        Audit(actorUserId, organisationId, "DemoOrganisation.Provisioned", "Organisation", organisationId.ToString(), "Allowed", null, org);
        return org;
    }

    // -------------------------------------------------------------------------
    // Global Identities & Organisation Memberships
    // -------------------------------------------------------------------------
    public GlobalUserIdentityDto UpsertGlobalUser(GlobalUserIdentityDto user)
    {
        if (user.UserId <= 0)
            throw new InvalidOperationException("UserId must be positive.");
        _store.Users[user.UserId] = user;
        return user;
    }

    public GlobalUserIdentityDto? GetGlobalUser(long userId) =>
        _store.Users.TryGetValue(userId, out var u) ? u : null;

    public IReadOnlyList<OrganisationMembershipDto> ListOrganisationMemberships(
        long actorUserId,
        long organisationId,
        string? search = null,
        MembershipStatus? status = null,
        long? roleId = null)
    {
        EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "users.view");

        var query = _store.Memberships.Values.Where(m => m.OrganisationId == organisationId);
        if (status.HasValue)
            query = query.Where(m => m.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(m =>
                m.UserDisplayName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                m.UserEmail.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (roleId.HasValue)
        {
            var memberIdsWithRole = _store.MembershipRoles.Values
                .Where(mr => mr.OrganisationId == organisationId && mr.RoleId == roleId.Value && mr.Status == "Active")
                .Select(mr => mr.MembershipId)
                .ToHashSet();
            query = query.Where(m => memberIdsWithRole.Contains(m.MembershipId));
        }

        return query.OrderBy(m => m.UserDisplayName).ThenBy(m => m.MembershipId).ToList();
    }

    public IReadOnlyList<OrganisationMembershipDto> ListUserMemberships(long userId) =>
        _store.Memberships.Values
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.IsDefaultOrganisation)
            .ThenBy(m => m.OrganisationId)
            .ToList();

    public OrganisationMembershipDto CreateOrUpdateMembership(long actorUserId, OrganisationMembershipDto membership)
    {
        if (membership.OrganisationId <= 0 || membership.UserId <= 0)
            throw new InvalidOperationException("Valid UserId and OrganisationId are required.");

        var org = GetOrEnsureOrganisation(membership.OrganisationId);

        // Allow Platform SuperAdmin during initial onboarding, or authorised Org Admin/Owner in the SAME organisation.
        if (!IsPlatformSuperAdmin(actorUserId))
        {
            EnsureCanAccessOrganisationAdministration(actorUserId, membership.OrganisationId, "users.create");
        }

        // Demo isolation check
        if (_store.Users.TryGetValue(membership.UserId, out var globalUser))
        {
            if (globalUser.IsDemoAccount && !org.IsDemoEnvironment)
                throw new UnauthorizedAccessException("Demo user accounts cannot be granted membership in production organisations.");
        }
        else
        {
            _store.Users[membership.UserId] = new GlobalUserIdentityDto
            {
                UserId = membership.UserId,
                Email = membership.UserEmail,
                DisplayName = string.IsNullOrWhiteSpace(membership.UserDisplayName) ? $"User #{membership.UserId}" : membership.UserDisplayName,
                IsActive = true,
                IsDemoAccount = org.IsDemoEnvironment
            };
        }

        // Prevent duplicate active membership for the same (UserId, OrganisationId)
        var existing = _store.Memberships.Values.FirstOrDefault(m =>
            m.UserId == membership.UserId &&
            m.OrganisationId == membership.OrganisationId &&
            m.MembershipId != membership.MembershipId);

        if (existing is not null)
        {
            membership.MembershipId = existing.MembershipId;
            membership.PermissionVersion = existing.PermissionVersion + 1;
        }
        else if (membership.MembershipId <= 0)
        {
            // Enforce tenant seat limit on new active memberships
            var currentActiveCount = _store.Memberships.Values.Count(m => m.OrganisationId == membership.OrganisationId && m.Status == MembershipStatus.Active);
            if (membership.Status == MembershipStatus.Active && currentActiveCount >= org.MaxActiveUsers)
                throw new InvalidOperationException($"Active membership limit ({org.MaxActiveUsers}) reached for organisation {org.OrganisationId}.");

            membership.MembershipId = _store.NextMembershipId();
            membership.CreatedByUserId = actorUserId;
            membership.CreatedAtUtc = DateTime.UtcNow;
        }

        membership.ModifiedAtUtc = DateTime.UtcNow;
        _store.Memberships[membership.MembershipId] = membership;
        _evaluator.InvalidateUserCacheAsync(membership.UserId, membership.OrganisationId);

        Audit(actorUserId, membership.OrganisationId, "Membership.Upsert", "Membership", membership.MembershipId.ToString(), "Allowed", null, membership, targetUserId: membership.UserId, targetMembershipId: membership.MembershipId);
        return membership;
    }

    public OrganisationMembershipDto ChangeMembershipStatus(long actorUserId, long organisationId, long membershipId, MembershipStatus newStatus, string reason)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, newStatus == MembershipStatus.Active ? "users.activate" : "users.deactivate");

        if (!_store.Memberships.TryGetValue(membershipId, out var membership) || membership.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Target membership does not belong to the specified organisation.");

        // Protect the last active Organisation Owner from accidental deactivation/revocation
        if (membership.IsOrganisationOwner && newStatus is MembershipStatus.Suspended or MembershipStatus.Revoked or MembershipStatus.Expired)
        {
            var otherActiveOwners = _store.Memberships.Values.Count(m =>
                m.OrganisationId == organisationId &&
                m.MembershipId != membershipId &&
                m.IsOrganisationOwner &&
                m.Status == MembershipStatus.Active);

            if (otherActiveOwners == 0)
                throw new InvalidOperationException("Cannot suspend or revoke the last active Organisation Owner. Complete an ownership transfer first.");
        }

        var beforeStatus = membership.Status;
        membership.Status = newStatus;
        membership.PermissionVersion++;
        membership.ModifiedAtUtc = DateTime.UtcNow;

        // Immediately invalidate active sessions ONLY for this organisation membership (never other organisations!)
        if (newStatus != MembershipStatus.Active)
        {
            RevokeSessionsForMembershipInternal(organisationId, membership.MembershipId, $"Membership status changed to {newStatus}: {reason}");
        }

        _evaluator.InvalidateUserCacheAsync(membership.UserId, organisationId);
        Audit(actorUserId, organisationId, "Membership.StatusChanged", "Membership", membershipId.ToString(), "Allowed", beforeStatus, newStatus, reason, targetUserId: membership.UserId, targetMembershipId: membershipId);
        return membership;
    }

    public void TransferOrganisationOwnership(long actorUserId, long organisationId, long fromMembershipId, long toMembershipId, string approvalReference)
    {
        if (string.IsNullOrWhiteSpace(approvalReference))
            throw new InvalidOperationException("Organisation ownership transfer requires an approved reference.");

        if (!_store.Memberships.TryGetValue(fromMembershipId, out var from) || from.OrganisationId != organisationId || !from.IsOrganisationOwner)
            throw new InvalidOperationException("Source membership is not an Organisation Owner in this organisation.");

        if (!_store.Memberships.TryGetValue(toMembershipId, out var to) || to.OrganisationId != organisationId || to.Status != MembershipStatus.Active)
            throw new InvalidOperationException("Target membership must be an active membership in the same organisation.");

        if (!IsPlatformSuperAdmin(actorUserId) && from.UserId != actorUserId)
            throw new UnauthorizedAccessException("Only the current Organisation Owner or Platform Super Administrator may execute ownership transfer.");

        to.IsOrganisationOwner = true;
        to.AdminPortalEnabled = true;
        to.PermissionVersion++;
        to.ModifiedAtUtc = DateTime.UtcNow;

        from.IsOrganisationOwner = false;
        from.PermissionVersion++;
        from.ModifiedAtUtc = DateTime.UtcNow;

        _evaluator.InvalidateUserCacheAsync(from.UserId, organisationId);
        _evaluator.InvalidateUserCacheAsync(to.UserId, organisationId);
        Audit(actorUserId, organisationId, "Organisation.OwnershipTransferred", "Organisation", organisationId.ToString(), "Allowed", fromMembershipId, toMembershipId, approvalReference, targetUserId: to.UserId, targetMembershipId: toMembershipId);
    }

    // -------------------------------------------------------------------------
    // Roles, Templates, Impact Analysis & Comparison
    // -------------------------------------------------------------------------
    public IReadOnlyList<IamRoleDto> ListRoles(long organisationId, bool includePlatformRoles = false) =>
        _store.Roles.Values
            .Where(r => r.OrganisationId == organisationId || (includePlatformRoles && r.Scope == RoleScope.Platform))
            .Select(r =>
            {
                r.AssignedUserCount = _store.MembershipRoles.Values.Count(mr => mr.RoleId == r.RoleId && mr.Status == "Active");
                return r;
            })
            .OrderBy(r => r.Scope)
            .ThenBy(r => r.RoleName)
            .ToList();

    public IamRoleDto CreateCustomRole(long actorUserId, long organisationId, IamRoleDto role)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "roles.create");

        ValidateRolePermissionsForActor(actorUserId, organisationId, role.PermissionCodes, role.DefaultScopes);

        role.RoleId = _store.NextRoleId();
        role.OrganisationId = organisationId;
        role.Scope = RoleScope.Organisation;
        role.IsSystemRole = false;
        role.IsProtected = false;
        role.ModifiedAtUtc = DateTime.UtcNow;

        _store.Roles[role.RoleId] = role;
        Audit(actorUserId, organisationId, "Role.Created", "Role", role.RoleId.ToString(), "Allowed", null, role);
        return role;
    }

    public IamRoleDto CloneRole(long actorUserId, long organisationId, long sourceRoleId, string newRoleCode, string newRoleName)
    {
        if (!_store.Roles.TryGetValue(sourceRoleId, out var source))
            throw new KeyNotFoundException("Source role not found.");

        if (source.OrganisationId.HasValue && source.OrganisationId.Value != organisationId)
            throw new UnauthorizedAccessException("Cannot clone a role belonging to another organisation.");

        var clone = new IamRoleDto
        {
            RoleCode = newRoleCode,
            RoleName = newRoleName,
            Description = $"Cloned from {source.RoleName}",
            PermissionCodes = [.. source.PermissionCodes],
            DefaultScopes = source.DefaultScopes.Select(s => new DataAccessScopeDto
            {
                OrganisationId = organisationId,
                ScopeType = s.ScopeType,
                TargetEntityId = s.TargetEntityId,
                TargetLabel = s.TargetLabel,
                IncludeDescendants = s.IncludeDescendants
            }).ToList()
        };

        return CreateCustomRole(actorUserId, organisationId, clone);
    }

    public IamRoleDto UpdateCustomRole(long actorUserId, long organisationId, IamRoleDto updatedRole)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "roles.update");

        if (!_store.Roles.TryGetValue(updatedRole.RoleId, out var existing) || existing.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Target role does not belong to this organisation.");

        if (existing.IsProtected && !IsPlatformSuperAdmin(actorUserId))
            throw new UnauthorizedAccessException("Protected platform or system roles cannot be modified by organisation administrators.");

        // Prevent indirect self-privilege escalation: editing a role currently assigned to the actor to add permissions they do not hold
        ValidateRolePermissionsForActor(actorUserId, organisationId, updatedRole.PermissionCodes, updatedRole.DefaultScopes);

        // Enforce Separation of Duties on every user currently holding this role
        var affectedAssignments = _store.MembershipRoles.Values
            .Where(mr => mr.RoleId == existing.RoleId && mr.OrganisationId == organisationId && mr.Status == "Active")
            .ToList();

        foreach (var assignment in affectedAssignments)
        {
            ValidateSeparationOfDuties(organisationId, assignment.MembershipId, updatedRole.PermissionCodes, excludeRoleId: existing.RoleId);
        }

        var before = existing.PermissionCodes.ToList();
        existing.RoleName = updatedRole.RoleName;
        existing.Description = updatedRole.Description;
        existing.PermissionCodes = [.. updatedRole.PermissionCodes.Distinct(StringComparer.OrdinalIgnoreCase)];
        existing.DefaultScopes = updatedRole.DefaultScopes;
        existing.IsActive = updatedRole.IsActive;
        existing.ModifiedAtUtc = DateTime.UtcNow;

        // Bump permission version on all affected memberships so existing sessions immediately pick up / revoke permissions
        foreach (var assignment in affectedAssignments)
        {
            if (_store.Memberships.TryGetValue(assignment.MembershipId, out var member))
            {
                member.PermissionVersion++;
                _evaluator.InvalidateUserCacheAsync(member.UserId, organisationId);
            }
        }

        Audit(actorUserId, organisationId, "Role.Updated", "Role", existing.RoleId.ToString(), "Allowed", before, existing.PermissionCodes);
        return existing;
    }

    public void DeactivateRole(long actorUserId, long organisationId, long roleId, string reason)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "roles.deactivate");

        if (!_store.Roles.TryGetValue(roleId, out var role) || role.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Target role does not belong to this organisation.");

        if (role.IsProtected && !IsPlatformSuperAdmin(actorUserId))
            throw new UnauthorizedAccessException("Protected roles cannot be deactivated by organisation administrators.");

        role.IsActive = false;
        role.ModifiedAtUtc = DateTime.UtcNow;

        foreach (var mr in _store.MembershipRoles.Values.Where(x => x.RoleId == roleId && x.OrganisationId == organisationId && x.Status == "Active"))
        {
            if (_store.Memberships.TryGetValue(mr.MembershipId, out var m))
            {
                m.PermissionVersion++;
                _evaluator.InvalidateUserCacheAsync(m.UserId, organisationId);
            }
        }

        Audit(actorUserId, organisationId, "Role.Deactivated", "Role", roleId.ToString(), "Allowed", true, false, reason);
    }

    public RoleImpactAnalysisDto AnalyzeRoleModificationImpact(long organisationId, long roleId, IEnumerable<string> proposedPermissions)
    {
        if (!_store.Roles.TryGetValue(roleId, out var role) || role.OrganisationId != organisationId)
            throw new KeyNotFoundException("Role not found in organisation.");

        var current = new HashSet<string>(role.PermissionCodes, StringComparer.OrdinalIgnoreCase);
        var proposed = new HashSet<string>(proposedPermissions, StringComparer.OrdinalIgnoreCase);

        var added = proposed.Except(current, StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        var removed = current.Except(proposed, StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        var highRisk = added.Where(code =>
            MasterPermissionCatalogue.ByCode.TryGetValue(code, out var meta) &&
            meta.RiskLevel >= PermissionRiskLevel.High).ToList();

        var affectedUsers = _store.MembershipRoles.Values.Count(mr => mr.RoleId == roleId && mr.OrganisationId == organisationId && mr.Status == "Active");
        return new RoleImpactAnalysisDto(roleId, affectedUsers, added, removed, highRisk, highRisk.Count > 0 && affectedUsers > 0);
    }

    public RoleComparisonDto CompareRoles(long organisationId, long leftRoleId, long rightRoleId)
    {
        if (!_store.Roles.TryGetValue(leftRoleId, out var left) || (left.OrganisationId.HasValue && left.OrganisationId != organisationId))
            throw new KeyNotFoundException("Left role not found in organisation.");
        if (!_store.Roles.TryGetValue(rightRoleId, out var right) || (right.OrganisationId.HasValue && right.OrganisationId != organisationId))
            throw new KeyNotFoundException("Right role not found in organisation.");

        var lSet = new HashSet<string>(left.PermissionCodes, StringComparer.OrdinalIgnoreCase);
        var rSet = new HashSet<string>(right.PermissionCodes, StringComparer.OrdinalIgnoreCase);

        return new RoleComparisonDto(
            left.RoleId, left.RoleName,
            right.RoleId, right.RoleName,
            lSet.Intersect(rSet, StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList(),
            lSet.Except(rSet, StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList(),
            rSet.Except(lSet, StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList());
    }

    public IReadOnlyList<IamRoleDto> ProvisionDefaultRolesFromTemplates(long actorUserId, long organisationId)
    {
        var created = new List<IamRoleDto>();
        foreach (var tpl in MasterPermissionCatalogue.DefaultTemplates)
        {
            var exists = _store.Roles.Values.Any(r => r.OrganisationId == organisationId && r.RoleCode.Equals(tpl.TemplateCode, StringComparison.OrdinalIgnoreCase));
            if (exists) continue;

            var role = new IamRoleDto
            {
                RoleId = _store.NextRoleId(),
                OrganisationId = organisationId,
                RoleCode = tpl.TemplateCode,
                RoleName = tpl.TemplateName,
                Description = tpl.Description,
                Scope = RoleScope.Organisation,
                TemplateCode = tpl.TemplateCode,
                TemplateVersion = tpl.Version,
                IsSystemRole = true,
                IsProtected = tpl.TemplateCode == "ORG_ADMIN",
                IsAssignable = true,
                IsDelegatable = tpl.TemplateCode != "ORG_ADMIN",
                IsActive = true,
                PermissionCodes = [.. tpl.PermissionCodes],
                DefaultScopes = [new DataAccessScopeDto { OrganisationId = organisationId, ScopeType = tpl.DefaultScopeType, TargetLabel = tpl.DefaultScopeType.ToString() }]
            };
            _store.Roles[role.RoleId] = role;
            created.Add(role);
        }

        Audit(actorUserId, organisationId, "RoleTemplates.Provisioned", "Organisation", organisationId.ToString(), "Allowed", null, created.Count);
        return created;
    }

    // -------------------------------------------------------------------------
    // Role Assignments, Delegation & Separation of Duties
    // -------------------------------------------------------------------------
    public IReadOnlyList<MembershipRoleAssignmentDto> ListMembershipRoleAssignments(long organisationId, long membershipId) =>
        _store.MembershipRoles.Values
            .Where(mr => mr.OrganisationId == organisationId && mr.MembershipId == membershipId)
            .OrderByDescending(mr => mr.AssignedAtUtc)
            .ToList();

    public MembershipRoleAssignmentDto AssignRoleToMembership(
        long actorUserId,
        long organisationId,
        long targetMembershipId,
        long roleId,
        List<DataAccessScopeDto> scopes,
        DateTime? effectiveToUtc = null,
        string? approvalReference = null)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "users.assign_roles");

        if (!_store.Memberships.TryGetValue(targetMembershipId, out var targetMembership) || targetMembership.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Cannot assign a role to a membership outside the current organisation.");

        if (!_store.Roles.TryGetValue(roleId, out var role) || !role.IsActive)
            throw new KeyNotFoundException("Role not found or inactive.");

        // Prevent cross-tenant role assignment & platform role assignment by org admins
        if (role.Scope == RoleScope.Platform)
            throw new UnauthorizedAccessException("Platform roles cannot be assigned at the organisation level.");

        if (role.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Cannot assign a role belonging to another organisation.");

        // Prevent self-privilege escalation
        if (targetMembership.UserId == actorUserId && !IsPlatformSuperAdmin(actorUserId) && string.IsNullOrWhiteSpace(approvalReference))
            throw new UnauthorizedAccessException("Administrators cannot elevate their own privileges without an approved Maker-Checker reference.");

        // Validate delegation ceiling (permissions + scopes)
        ValidateRolePermissionsForActor(actorUserId, organisationId, role.PermissionCodes, scopes);

        // Enforce Separation of Duties
        ValidateSeparationOfDuties(organisationId, targetMembershipId, role.PermissionCodes);

        // Normalize scope org boundaries
        var normalizedScopes = (scopes is { Count: > 0 } ? scopes : role.DefaultScopes)
            .Select(s =>
            {
                if (s.OrganisationId != 0 && s.OrganisationId != organisationId)
                    throw new UnauthorizedAccessException("Access scope cannot target a different organisation.");
                s.OrganisationId = organisationId;
                return s;
            }).ToList();

        var assignment = new MembershipRoleAssignmentDto
        {
            MembershipRoleId = _store.NextMembershipRoleId(),
            MembershipId = targetMembershipId,
            OrganisationId = organisationId,
            RoleId = role.RoleId,
            RoleCode = role.RoleCode,
            RoleName = role.RoleName,
            Scopes = normalizedScopes,
            EffectiveFromUtc = DateTime.UtcNow,
            EffectiveToUtc = effectiveToUtc,
            AssignedByUserId = actorUserId,
            AssignedAtUtc = DateTime.UtcNow,
            Status = "Active",
            ApprovalReference = approvalReference
        };

        _store.MembershipRoles[assignment.MembershipRoleId] = assignment;
        targetMembership.PermissionVersion++;
        _evaluator.InvalidateUserCacheAsync(targetMembership.UserId, organisationId);

        Audit(actorUserId, organisationId, "MembershipRole.Assigned", "MembershipRole", assignment.MembershipRoleId.ToString(), "Allowed", null, assignment, targetUserId: targetMembership.UserId, targetMembershipId: targetMembershipId);
        return assignment;
    }

    public void RevokeRoleFromMembership(long actorUserId, long organisationId, long membershipRoleId, string reason)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "users.revoke_roles");

        if (!_store.MembershipRoles.TryGetValue(membershipRoleId, out var assignment) || assignment.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Role assignment does not belong to this organisation.");

        assignment.Status = "Revoked";

        if (_store.Memberships.TryGetValue(assignment.MembershipId, out var membership))
        {
            membership.PermissionVersion++;
            _evaluator.InvalidateUserCacheAsync(membership.UserId, organisationId);
            Audit(actorUserId, organisationId, "MembershipRole.Revoked", "MembershipRole", membershipRoleId.ToString(), "Allowed", "Active", "Revoked", reason, targetUserId: membership.UserId, targetMembershipId: membership.MembershipId);
        }
    }

    public IReadOnlyList<MembershipRoleAssignmentDto> BulkAssignRole(
        long actorUserId,
        long organisationId,
        IEnumerable<long> targetMembershipIds,
        long roleId,
        List<DataAccessScopeDto> scopes)
    {
        // Bulk operations enforce the exact same security, tenant, delegation, and SoD checks for every target!
        var results = new List<MembershipRoleAssignmentDto>();
        foreach (var membershipId in targetMembershipIds.Distinct())
        {
            results.Add(AssignRoleToMembership(actorUserId, organisationId, membershipId, roleId, scopes));
        }
        return results;
    }

    public DelegationPolicyDto SaveDelegationPolicy(long actorUserId, long organisationId, DelegationPolicyDto policy)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "permissions.delegate");

        ValidateRolePermissionsForActor(actorUserId, organisationId, policy.AllowedPermissionCodes, policy.AllowedScopes);

        if (policy.PolicyId <= 0)
            policy.PolicyId = _store.NextDelegationId();
        policy.OrganisationId = organisationId;

        _store.DelegationPolicies[policy.PolicyId] = policy;
        Audit(actorUserId, organisationId, "DelegationPolicy.Saved", "DelegationPolicy", policy.PolicyId.ToString(), "Allowed", null, policy);
        return policy;
    }

    public IReadOnlyList<DelegationPolicyDto> ListDelegationPolicies(long organisationId) =>
        _store.DelegationPolicies.Values.Where(p => p.OrganisationId == organisationId).ToList();

    public SeparationOfDutyRuleDto SaveSeparationOfDutyRule(long actorUserId, SeparationOfDutyRuleDto rule)
    {
        if (rule.OrganisationId is null)
            RequirePlatformSuperAdmin(actorUserId, "SavePlatformSodRule");
        else if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, rule.OrganisationId.Value, "security.manage");

        if (rule.RuleId <= 0)
            rule.RuleId = _store.NextSodRuleId();

        _store.SodRules[rule.RuleId] = rule;
        Audit(actorUserId, rule.OrganisationId, "SeparationOfDutyRule.Saved", "SodRule", rule.RuleId.ToString(), "Allowed", null, rule);
        return rule;
    }

    public IReadOnlyList<SeparationOfDutyRuleDto> ListSeparationOfDutyRules(long organisationId) =>
        _store.SodRules.Values.Where(r => r.IsActive && (r.OrganisationId is null || r.OrganisationId == organisationId)).ToList();

    // -------------------------------------------------------------------------
    // Cryptographically Secure Single-Use Invitations
    // -------------------------------------------------------------------------
    public CreateInvitationResult CreateInvitation(
        long actorUserId,
        long organisationId,
        string email,
        string fullName,
        MembershipType membershipType,
        List<long> roleIds,
        List<DataAccessScopeDto> scopes,
        long? individualId = null,
        int expiresInHours = 48)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "users.invite");

        // Validate every invited role belongs to this org and actor is allowed to delegate it
        foreach (var rid in roleIds)
        {
            if (!_store.Roles.TryGetValue(rid, out var role) || role.OrganisationId != organisationId)
                throw new UnauthorizedAccessException("Cannot include cross-organisation or platform roles in an invitation.");
            ValidateRolePermissionsForActor(actorUserId, organisationId, role.PermissionCodes, scopes);
        }

        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

        var invitation = new IamInvitationDto
        {
            InvitationId = _store.NextInvitationId(),
            OrganisationId = organisationId,
            Email = email.Trim(),
            FullName = fullName.Trim(),
            IndividualId = individualId,
            MembershipType = membershipType,
            RoleIds = [.. roleIds],
            Scopes = scopes,
            TokenHash = ComputeSha256Hex(rawToken),
            Status = InvitationStatus.Pending,
            ExpiresAtUtc = DateTime.UtcNow.AddHours(Math.Clamp(expiresInHours, 1, 336)),
            CreatedByUserId = actorUserId,
            CreatedAtUtc = DateTime.UtcNow
        };

        _store.Invitations[invitation.InvitationId] = invitation;
        Audit(actorUserId, organisationId, "Invitation.Created", "Invitation", invitation.InvitationId.ToString(), "Allowed", null, new { invitation.Email, invitation.RoleIds, invitation.ExpiresAtUtc });
        return new CreateInvitationResult(invitation, rawToken);
    }

    public IReadOnlyList<IamInvitationDto> ListInvitations(long organisationId) =>
        _store.Invitations.Values.Where(i => i.OrganisationId == organisationId).OrderByDescending(i => i.CreatedAtUtc).ToList();

    public OrganisationMembershipDto RedeemInvitation(string rawToken, long verifiedUserId, string verifiedEmail)
    {
        var hash = ComputeSha256Hex(rawToken);
        var invitation = _store.Invitations.Values.FirstOrDefault(i => string.Equals(i.TokenHash, hash, StringComparison.OrdinalIgnoreCase));
        if (invitation is null)
            throw new UnauthorizedAccessException("Invalid invitation token.");

        if (invitation.Status != InvitationStatus.Pending)
            throw new InvalidOperationException($"Invitation cannot be redeemed because its status is {invitation.Status}.");

        if (invitation.ExpiresAtUtc <= DateTime.UtcNow)
        {
            invitation.Status = InvitationStatus.Expired;
            throw new InvalidOperationException("Invitation has expired.");
        }

        if (!string.Equals(invitation.Email, verifiedEmail.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Verified identity email does not match the invitation recipient.");

        // Mark single-use redeemed immediately
        invitation.Status = InvitationStatus.Redeemed;
        invitation.RedeemedByUserId = verifiedUserId;
        invitation.RedeemedAtUtc = DateTime.UtcNow;

        var membership = CreateOrUpdateMembership(invitation.CreatedByUserId, new OrganisationMembershipDto
        {
            UserId = verifiedUserId,
            OrganisationId = invitation.OrganisationId,
            IndividualId = invitation.IndividualId,
            UserDisplayName = invitation.FullName,
            UserEmail = invitation.Email,
            MembershipType = invitation.MembershipType,
            Status = MembershipStatus.Active,
            OnlinePortalEnabled = true,
            AdminPortalEnabled = invitation.MembershipType is MembershipType.NonEmployeeAdmin or MembershipType.OrganisationOwner
        });

        foreach (var rid in invitation.RoleIds)
        {
            AssignRoleToMembership(invitation.CreatedByUserId, invitation.OrganisationId, membership.MembershipId, rid, invitation.Scopes);
        }

        Audit(verifiedUserId, invitation.OrganisationId, "Invitation.Redeemed", "Invitation", invitation.InvitationId.ToString(), "Allowed", InvitationStatus.Pending, InvitationStatus.Redeemed, targetUserId: verifiedUserId, targetMembershipId: membership.MembershipId);
        return membership;
    }

    public void RevokeInvitation(long actorUserId, long organisationId, long invitationId, string reason)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "users.invite");

        if (!_store.Invitations.TryGetValue(invitationId, out var inv) || inv.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Invitation does not belong to this organisation.");

        inv.Status = InvitationStatus.Revoked;
        Audit(actorUserId, organisationId, "Invitation.Revoked", "Invitation", invitationId.ToString(), "Allowed", InvitationStatus.Pending, InvitationStatus.Revoked, reason);
    }

    // -------------------------------------------------------------------------
    // Authentication Policy, Sessions & Organisation Switching
    // -------------------------------------------------------------------------
    public IamAuthPolicyDto GetAuthPolicy(long organisationId) =>
        _store.AuthPolicies.GetOrAdd(organisationId, id => new IamAuthPolicyDto { OrganisationId = id });

    public IamAuthPolicyDto SaveAuthPolicy(long actorUserId, long organisationId, IamAuthPolicyDto policy)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "security.manage");

        // Enforce mandatory platform security floor (org admins cannot weaken mandatory minimums)
        if (!IsPlatformSuperAdmin(actorUserId))
        {
            if (policy.MinPasswordLength < 10)
                throw new InvalidOperationException("Organisation policy cannot weaken platform minimum password length below 10 characters.");
            if (policy.MaxFailedLogins > 10 || policy.MaxFailedLogins <= 0)
                throw new InvalidOperationException("Organisation policy must enforce failed login lockout between 1 and 10 attempts.");
            if (policy.SessionDurationMinutes > 720)
                throw new InvalidOperationException("Organisation session duration cannot exceed the platform maximum of 12 hours.");
        }

        policy.OrganisationId = organisationId;
        policy.UpdatedAtUtc = DateTime.UtcNow;
        _store.AuthPolicies[organisationId] = policy;
        Audit(actorUserId, organisationId, "AuthPolicy.Updated", "AuthPolicy", organisationId.ToString(), "Allowed", null, policy);
        return policy;
    }

    public IamUserSessionDto CreateSession(long userId, long organisationId, string authProvider, bool mfaVerified, string? ipAddress = null, string? userAgent = null)
    {
        if (!_store.Users.TryGetValue(userId, out var user) || !user.IsActive)
            throw new UnauthorizedAccessException("User is inactive or not found.");

        var membership = _store.Memberships.Values.FirstOrDefault(m =>
            m.UserId == userId && m.OrganisationId == organisationId && m.Status == MembershipStatus.Active);

        if (membership is null)
            throw new UnauthorizedAccessException("User does not have an active membership in this organisation.");

        var policy = GetAuthPolicy(organisationId);
        var session = new IamUserSessionDto
        {
            SessionId = Guid.NewGuid().ToString("N"),
            UserId = userId,
            OrganisationId = organisationId,
            MembershipId = membership.MembershipId,
            AuthProvider = authProvider,
            MfaVerified = mfaVerified,
            SecurityStampSnapshot = user.SecurityStamp,
            PermissionVersionSnapshot = membership.PermissionVersion,
            CreatedAtUtc = DateTime.UtcNow,
            LastActivityAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(policy.SessionDurationMinutes),
            IpAddress = ipAddress,
            UserAgent = userAgent
        };

        _store.Sessions[session.SessionId] = session;
        return session;
    }

    public bool ValidateSession(string sessionId, long expectedUserId, long expectedOrganisationId, DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        if (!_store.Sessions.TryGetValue(sessionId, out var s))
            return false;

        if (s.IsRevoked || s.ExpiresAtUtc <= now || s.UserId != expectedUserId || s.OrganisationId != expectedOrganisationId)
            return false;

        if (!_store.Users.TryGetValue(expectedUserId, out var user) || !user.IsActive)
            return false;

        if (!string.Equals(s.SecurityStampSnapshot, user.SecurityStamp, StringComparison.Ordinal))
            return false;

        if (!_store.Memberships.TryGetValue(s.MembershipId, out var membership) || membership.Status != MembershipStatus.Active)
            return false;

        if (s.PermissionVersionSnapshot != membership.PermissionVersion)
            return false;

        return true;
    }

    public IReadOnlyList<IamUserSessionDto> ListActiveSessions(long organisationId, long? userId = null) =>
        _store.Sessions.Values
            .Where(s => s.OrganisationId == organisationId && !s.IsRevoked && s.ExpiresAtUtc > DateTime.UtcNow && (!userId.HasValue || s.UserId == userId.Value))
            .OrderByDescending(s => s.LastActivityAtUtc)
            .ToList();

    public void RevokeSession(long actorUserId, long organisationId, string sessionId, string reason)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "users.manage_sessions");

        if (!_store.Sessions.TryGetValue(sessionId, out var s) || s.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Session does not belong to this organisation.");

        s.IsRevoked = true;
        s.RevokedReason = reason;
        _evaluator.InvalidateUserCacheAsync(s.UserId, organisationId);
        Audit(actorUserId, organisationId, "Session.Revoked", "Session", sessionId, "Allowed", null, reason, targetUserId: s.UserId, targetMembershipId: s.MembershipId);
    }

    public void RevokeAllSessionsForMembership(long actorUserId, long organisationId, long membershipId, string reason)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "users.manage_sessions");

        RevokeSessionsForMembershipInternal(organisationId, membershipId, reason);
        Audit(actorUserId, organisationId, "Session.RevokedAllForMembership", "Membership", membershipId.ToString(), "Allowed", null, reason, targetMembershipId: membershipId);
    }

    public OrganisationSwitchResult SwitchOrganisation(long userId, long targetOrganisationId, string currentAuthProvider, bool mfaVerified)
    {
        if (!_store.Users.TryGetValue(userId, out var user) || !user.IsActive)
            return new OrganisationSwitchResult(false, targetOrganisationId, false, null, "Global user inactive.", null);

        if (!_store.Organisations.TryGetValue(targetOrganisationId, out var org) || org.IsSuspended)
            return new OrganisationSwitchResult(false, targetOrganisationId, false, null, "Target organisation is unavailable or suspended.", null);

        if (user.IsDemoAccount && !org.IsDemoEnvironment)
            return new OrganisationSwitchResult(false, targetOrganisationId, false, null, "Demo accounts cannot switch into production organisations.", null);

        var membership = _store.Memberships.Values.FirstOrDefault(m =>
            m.UserId == userId && m.OrganisationId == targetOrganisationId && m.Status == MembershipStatus.Active);

        if (membership is null)
            return new OrganisationSwitchResult(false, targetOrganisationId, false, null, "No active membership in target organisation.", null);

        var authPolicy = GetAuthPolicy(targetOrganisationId);
        if ((authPolicy.RequireMfaForAll || (authPolicy.RequireMfaForAdmins && membership.AdminPortalEnabled)) && !mfaVerified)
        {
            return new OrganisationSwitchResult(false, targetOrganisationId, true, "MFA_STEP_UP", "Target organisation requires MFA verification.", null);
        }

        if (authPolicy.MandatorySso && string.Equals(currentAuthProvider, "local", StringComparison.OrdinalIgnoreCase))
        {
            return new OrganisationSwitchResult(false, targetOrganisationId, true, "SSO_REAUTH", "Target organisation enforces SSO authentication.", null);
        }

        _evaluator.InvalidateUserCacheAsync(userId, targetOrganisationId);
        var effective = _evaluator.GetEffectiveAccessAsync(userId, targetOrganisationId).GetAwaiter().GetResult();
        Audit(userId, targetOrganisationId, "Organisation.Switched", "Organisation", targetOrganisationId.ToString(), "Allowed", null, membership.MembershipId, targetUserId: userId, targetMembershipId: membership.MembershipId);
        return new OrganisationSwitchResult(true, targetOrganisationId, false, null, null, effective);
    }

    // -------------------------------------------------------------------------
    // Temporary / Emergency Access, Maker-Checker & Controlled Support Access
    // -------------------------------------------------------------------------
    public TemporaryAccessGrantDto GrantTemporaryAccess(long actorUserId, long organisationId, TemporaryAccessGrantDto grant)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "users.assign_roles");

        if (string.IsNullOrWhiteSpace(grant.Reason))
            throw new InvalidOperationException("Reason is mandatory for temporary or emergency access.");

        if (grant.ExpiresAtUtc <= grant.StartsAtUtc)
            throw new InvalidOperationException("Expiration must be after start time.");

        if (!_store.Memberships.TryGetValue(grant.TargetMembershipId, out var target) || target.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Target membership does not belong to this organisation.");

        ValidateRolePermissionsForActor(actorUserId, organisationId, grant.PermissionCodes, grant.Scopes);

        grant.GrantId = _store.NextTempGrantId();
        grant.OrganisationId = organisationId;
        grant.ApprovedByUserId = actorUserId;
        grant.Status = "Active";
        if (grant.IsEmergency)
            grant.RequiresMfa = true;

        _store.TemporaryGrants[grant.GrantId] = grant;
        target.PermissionVersion++;
        _evaluator.InvalidateUserCacheAsync(target.UserId, organisationId);

        Audit(actorUserId, organisationId, grant.IsEmergency ? "EmergencyAccess.Granted" : "TemporaryAccess.Granted", "TemporaryAccessGrant", grant.GrantId.ToString(), "Allowed", null, grant, grant.Reason, target.UserId, target.MembershipId);
        return grant;
    }

    public void RevokeTemporaryAccess(long actorUserId, long organisationId, long grantId, string reason)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "users.revoke_roles");

        if (!_store.TemporaryGrants.TryGetValue(grantId, out var grant) || grant.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Temporary access grant does not belong to this organisation.");

        grant.Status = "Revoked";
        grant.RevokedAtUtc = DateTime.UtcNow;

        if (_store.Memberships.TryGetValue(grant.TargetMembershipId, out var target))
        {
            target.PermissionVersion++;
            _evaluator.InvalidateUserCacheAsync(target.UserId, organisationId);
        }

        Audit(actorUserId, organisationId, "TemporaryAccess.Revoked", "TemporaryAccessGrant", grantId.ToString(), "Allowed", "Active", "Revoked", reason);
    }

    public IReadOnlyList<TemporaryAccessGrantDto> ListTemporaryAccessGrants(long organisationId) =>
        _store.TemporaryGrants.Values.Where(g => g.OrganisationId == organisationId).OrderByDescending(g => g.StartsAtUtc).ToList();

    public IamAccessRequestDto SubmitAccessRequest(long requesterUserId, long organisationId, long targetMembershipId, string operationType, string payloadJson, string reason)
    {
        var req = new IamAccessRequestDto
        {
            AccessRequestId = _store.NextAccessRequestId(),
            OrganisationId = organisationId,
            RequesterUserId = requesterUserId,
            TargetMembershipId = targetMembershipId,
            OperationType = operationType,
            PayloadJson = payloadJson,
            Reason = reason,
            Status = AccessRequestStatus.PendingApproval,
            CreatedAtUtc = DateTime.UtcNow
        };
        _store.AccessRequests[req.AccessRequestId] = req;
        Audit(requesterUserId, organisationId, "AccessRequest.Submitted", "AccessRequest", req.AccessRequestId.ToString(), "Allowed", null, req, reason);
        return req;
    }

    public IamAccessRequestDto DecideAccessRequest(long approverUserId, long organisationId, long accessRequestId, bool approve, string notes)
    {
        if (!_store.AccessRequests.TryGetValue(accessRequestId, out var req) || req.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Access request does not belong to this organisation.");

        // Strict Maker-Checker: requester can NEVER approve their own request
        if (req.RequesterUserId == approverUserId)
            throw new UnauthorizedAccessException("Maker-Checker violation: requesters cannot approve their own sensitive access requests.");

        req.ApproverUserId = approverUserId;
        req.ApproverNotes = notes;
        req.DecidedAtUtc = DateTime.UtcNow;
        req.Status = approve ? AccessRequestStatus.Approved : AccessRequestStatus.Rejected;

        Audit(approverUserId, organisationId, approve ? "AccessRequest.Approved" : "AccessRequest.Rejected", "AccessRequest", accessRequestId.ToString(), "Allowed", AccessRequestStatus.PendingApproval, req.Status, notes);
        return req;
    }

    public IReadOnlyList<IamAccessRequestDto> ListAccessRequests(long organisationId) =>
        _store.AccessRequests.Values.Where(r => r.OrganisationId == organisationId).OrderByDescending(r => r.CreatedAtUtc).ToList();

    public SupportAccessRequestDto RequestSupportAccess(
        long supportOfficerUserId,
        long organisationId,
        string ticketReference,
        string reason,
        List<string> permissionCodes,
        List<DataAccessScopeDto> scopes,
        int durationHours = 2)
    {
        RequirePlatformSuperAdmin(supportOfficerUserId, "RequestSupportAccess");
        if (string.IsNullOrWhiteSpace(ticketReference) || string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("Support ticket reference and explicit reason are mandatory.");

        var req = new SupportAccessRequestDto
        {
            RequestId = _store.NextSupportRequestId(),
            OrganisationId = organisationId,
            SupportOfficerUserId = supportOfficerUserId,
            TicketReference = ticketReference.Trim(),
            Reason = reason.Trim(),
            RequestedPermissionCodes = [.. permissionCodes.Distinct(StringComparer.OrdinalIgnoreCase)],
            Scopes = scopes.Select(s => { s.OrganisationId = organisationId; return s; }).ToList(),
            ReadOnlyDefault = true,
            Status = SupportAccessStatus.PendingOwnerApproval,
            ExpiresAtUtc = DateTime.UtcNow.AddHours(Math.Clamp(durationHours, 1, 24))
        };

        _store.SupportAccessRequests[req.RequestId] = req;
        Audit(supportOfficerUserId, organisationId, "SupportAccess.Requested", "SupportAccess", req.RequestId.ToString(), "Allowed", null, req, reason);
        return req;
    }

    public SupportAccessRequestDto ApproveSupportAccess(long orgOwnerUserId, long organisationId, long requestId, bool approve)
    {
        if (!_store.SupportAccessRequests.TryGetValue(requestId, out var req) || req.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Support access request does not belong to this organisation.");

        var isOwner = _store.Memberships.Values.Any(m =>
            m.UserId == orgOwnerUserId && m.OrganisationId == organisationId && m.IsOrganisationOwner && m.Status == MembershipStatus.Active);

        if (!isOwner)
            throw new UnauthorizedAccessException("Only an active Organisation Owner can approve or reject platform support access.");

        req.ApprovedByOwnerUserId = orgOwnerUserId;
        if (approve)
        {
            req.Status = SupportAccessStatus.Active;
            req.StartsAtUtc = DateTime.UtcNow;
            req.MfaVerified = true;
        }
        else
        {
            req.Status = SupportAccessStatus.Rejected;
        }

        _evaluator.InvalidateUserCacheAsync(req.SupportOfficerUserId, organisationId);
        Audit(orgOwnerUserId, organisationId, approve ? "SupportAccess.Approved" : "SupportAccess.Rejected", "SupportAccess", requestId.ToString(), "Allowed", SupportAccessStatus.PendingOwnerApproval, req.Status, targetUserId: req.SupportOfficerUserId);
        return req;
    }

    public void RevokeSupportAccess(long actorUserId, long organisationId, long requestId, string reason)
    {
        if (!_store.SupportAccessRequests.TryGetValue(requestId, out var req) || req.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Support access request does not belong to this organisation.");

        req.Status = SupportAccessStatus.Revoked;
        req.RevokedAtUtc = DateTime.UtcNow;
        _evaluator.InvalidateUserCacheAsync(req.SupportOfficerUserId, organisationId);
        Audit(actorUserId, organisationId, "SupportAccess.Revoked", "SupportAccess", requestId.ToString(), "Allowed", SupportAccessStatus.Active, SupportAccessStatus.Revoked, reason, targetUserId: req.SupportOfficerUserId);
    }

    public IReadOnlyList<SupportAccessRequestDto> ListSupportAccessRequests(long? organisationId = null) =>
        _store.SupportAccessRequests.Values
            .Where(r => !organisationId.HasValue || r.OrganisationId == organisationId.Value)
            .OrderByDescending(r => r.RequestId)
            .ToList();

    // -------------------------------------------------------------------------
    // Service Accounts & Periodic Access Reviews
    // -------------------------------------------------------------------------
    public CreateServiceAccountResult CreateServiceAccount(long actorUserId, long? organisationId, string accountName, string purpose, List<string> permissionCodes, int expiresInDays = 90)
    {
        if (organisationId is null)
            RequirePlatformSuperAdmin(actorUserId, "CreatePlatformServiceAccount");
        else if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId.Value, "security.manage");

        var rawSecret = "pa_svc_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        var account = new ServiceAccountDto
        {
            ServiceAccountId = _store.NextServiceAccountId(),
            OrganisationId = organisationId,
            AccountName = accountName.Trim(),
            Purpose = purpose.Trim(),
            PermissionCodes = [.. permissionCodes.Distinct(StringComparer.OrdinalIgnoreCase)],
            SecretHash = ComputeSha256Hex(rawSecret),
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(Math.Clamp(expiresInDays, 1, 365)),
            AllowInteractiveLogin = false
        };
        _store.ServiceAccounts[account.ServiceAccountId] = account;
        Audit(actorUserId, organisationId, "ServiceAccount.Created", "ServiceAccount", account.ServiceAccountId.ToString(), "Allowed", null, new { account.AccountName, account.Purpose, account.ExpiresAtUtc });
        return new CreateServiceAccountResult(account, rawSecret);
    }

    public IReadOnlyList<ServiceAccountDto> ListServiceAccounts(long? organisationId = null) =>
        _store.ServiceAccounts.Values
            .Where(s => !organisationId.HasValue || s.OrganisationId == organisationId.Value)
            .OrderByDescending(s => s.CreatedAtUtc)
            .ToList();

    public void RevokeServiceAccount(long actorUserId, long? organisationId, long serviceAccountId, string reason)
    {
        if (!_store.ServiceAccounts.TryGetValue(serviceAccountId, out var svc) || svc.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Service account not found in the specified scope.");

        svc.IsRevoked = true;
        Audit(actorUserId, organisationId, "ServiceAccount.Revoked", "ServiceAccount", serviceAccountId.ToString(), "Allowed", false, true, reason);
    }

    public AccessReviewDto StartAccessReview(long actorUserId, long organisationId, string title, string cycle, int dueInDays = 14)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
            EnsureCanAccessOrganisationAdministration(actorUserId, organisationId, "security.review");

        var reviewId = _store.NextAccessReviewId();
        var items = _store.Memberships.Values
            .Where(m => m.OrganisationId == organisationId && m.Status == MembershipStatus.Active)
            .Select(m =>
            {
                var roles = _store.MembershipRoles.Values
                    .Where(mr => mr.MembershipId == m.MembershipId && mr.Status == "Active")
                    .Select(mr => mr.RoleName)
                    .ToList();

                var category = m.IsOrganisationOwner || m.AdminPortalEnabled ? "PrivilegedAdmin"
                    : m.MembershipType is MembershipType.ExternalAuditor or MembershipType.ExternalConsultant ? "ExternalAccount"
                    : !m.IndividualId.HasValue ? "NonEmployeeAccount"
                    : "StandardEmployee";

                return new AccessReviewItemDto
                {
                    ItemId = _store.NextAccessReviewItemId(),
                    ReviewId = reviewId,
                    MembershipId = m.MembershipId,
                    UserId = m.UserId,
                    UserDisplayName = m.UserDisplayName,
                    ReviewCategory = category,
                    CurrentRoles = roles,
                    Outcome = AccessReviewOutcome.Pending
                };
            })
            .ToList();

        var review = new AccessReviewDto
        {
            ReviewId = reviewId,
            OrganisationId = organisationId,
            Title = title,
            Cycle = cycle,
            Status = AccessReviewStatus.Open,
            CreatedAtUtc = DateTime.UtcNow,
            DueAtUtc = DateTime.UtcNow.AddDays(Math.Clamp(dueInDays, 1, 90)),
            Items = items
        };

        _store.AccessReviews[reviewId] = review;
        Audit(actorUserId, organisationId, "AccessReview.Started", "AccessReview", reviewId.ToString(), "Allowed", null, new { review.Title, review.Cycle, ItemCount = items.Count });
        return review;
    }

    public AccessReviewItemDto RecordAccessReviewDecision(long reviewerUserId, long organisationId, long reviewId, long itemId, AccessReviewOutcome outcome, string reason)
    {
        if (!IsPlatformSuperAdmin(reviewerUserId))
            EnsureCanAccessOrganisationAdministration(reviewerUserId, organisationId, "security.review");

        if (!_store.AccessReviews.TryGetValue(reviewId, out var review) || review.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Access review does not belong to this organisation.");

        var item = review.Items.FirstOrDefault(i => i.ItemId == itemId)
                   ?? throw new KeyNotFoundException("Access review item not found.");

        item.Outcome = outcome;
        item.ReviewerUserId = reviewerUserId;
        item.DecisionReason = reason;
        item.ReviewedAtUtc = DateTime.UtcNow;

        if (review.Items.All(i => i.Outcome != AccessReviewOutcome.Pending))
            review.Status = AccessReviewStatus.Completed;

        Audit(reviewerUserId, organisationId, "AccessReview.DecisionRecorded", "AccessReviewItem", itemId.ToString(), "Allowed", AccessReviewOutcome.Pending, outcome, reason, targetUserId: item.UserId, targetMembershipId: item.MembershipId);
        return item;
    }

    public IReadOnlyList<AccessReviewDto> ListAccessReviews(long organisationId) =>
        _store.AccessReviews.Values.Where(r => r.OrganisationId == organisationId).OrderByDescending(r => r.CreatedAtUtc).ToList();

    // -------------------------------------------------------------------------
    // Employee Lifecycle Integration
    // -------------------------------------------------------------------------
    public OrganisationMembershipDto OnboardEmployeeIdentity(long actorUserId, long organisationId, long userId, long individualId, string email, string fullName, long? departmentId = null)
    {
        var membership = CreateOrUpdateMembership(actorUserId, new OrganisationMembershipDto
        {
            UserId = userId,
            OrganisationId = organisationId,
            IndividualId = individualId,
            UserEmail = email,
            UserDisplayName = fullName,
            MembershipType = MembershipType.Employee,
            Status = MembershipStatus.Active,
            OnlinePortalEnabled = true,
            AdminPortalEnabled = false
        });

        var employeeRole = _store.Roles.Values.FirstOrDefault(r => r.OrganisationId == organisationId && r.RoleCode == "EMPLOYEE");
        if (employeeRole is not null)
        {
            var scopes = new List<DataAccessScopeDto>
            {
                new() { OrganisationId = organisationId, ScopeType = DataAccessScopeType.OwnRecords, TargetLabel = "Own Records" }
            };
            if (departmentId.HasValue)
            {
                scopes.Add(new DataAccessScopeDto { OrganisationId = organisationId, ScopeType = DataAccessScopeType.Department, TargetEntityId = departmentId, TargetLabel = $"Department #{departmentId}" });
            }
            AssignRoleToMembership(actorUserId, organisationId, membership.MembershipId, employeeRole.RoleId, scopes);
        }

        return membership;
    }

    public void ProcessInternalTransfer(long actorUserId, long organisationId, long membershipId, long newDepartmentId, string reason)
    {
        if (!_store.Memberships.TryGetValue(membershipId, out var membership) || membership.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Membership not found in organisation.");

        foreach (var assignment in _store.MembershipRoles.Values.Where(mr => mr.MembershipId == membershipId && mr.Status == "Active"))
        {
            foreach (var scope in assignment.Scopes.Where(s => s.ScopeType == DataAccessScopeType.Department))
            {
                scope.TargetEntityId = newDepartmentId;
                scope.TargetLabel = $"Department #{newDepartmentId}";
            }
        }

        membership.PermissionVersion++;
        _evaluator.InvalidateUserCacheAsync(membership.UserId, organisationId);
        Audit(actorUserId, organisationId, "Lifecycle.InternalTransfer", "Membership", membershipId.ToString(), "Allowed", null, newDepartmentId, reason, targetUserId: membership.UserId, targetMembershipId: membershipId);
    }

    public OrganisationMembershipDto ProcessExternalTransfer(long actorUserId, long sourceOrgId, long targetOrgId, long userId, string reason)
    {
        // Revoke source membership cleanly without transferring source roles/permissions
        var sourceMembership = _store.Memberships.Values.FirstOrDefault(m => m.UserId == userId && m.OrganisationId == sourceOrgId && m.Status == MembershipStatus.Active);
        if (sourceMembership is not null)
        {
            ChangeMembershipStatus(actorUserId, sourceOrgId, sourceMembership.MembershipId, MembershipStatus.Revoked, $"External transfer to Org #{targetOrgId}: {reason}");
        }

        var user = GetGlobalUser(userId);
        return CreateOrUpdateMembership(actorUserId, new OrganisationMembershipDto
        {
            UserId = userId,
            OrganisationId = targetOrgId,
            IndividualId = sourceMembership?.IndividualId,
            UserDisplayName = user?.DisplayName ?? $"User #{userId}",
            UserEmail = user?.Email ?? string.Empty,
            MembershipType = MembershipType.Employee,
            Status = MembershipStatus.Active,
            OnlinePortalEnabled = true,
            AdminPortalEnabled = false
        });
    }

    public void OffboardEmployeeIdentity(long actorUserId, long organisationId, long membershipId, string reason)
    {
        // Revoke ONLY the offboarded organisation membership, its sessions, temporary grants, and delegations
        ChangeMembershipStatus(actorUserId, organisationId, membershipId, MembershipStatus.Revoked, $"Employee offboarding: {reason}");

        foreach (var tg in _store.TemporaryGrants.Values.Where(g => g.OrganisationId == organisationId && g.TargetMembershipId == membershipId && g.Status == "Active"))
        {
            tg.Status = "Revoked";
            tg.RevokedAtUtc = DateTime.UtcNow;
        }

        foreach (var dp in _store.DelegationPolicies.Values.Where(d => d.OrganisationId == organisationId && d.DelegateMembershipId == membershipId && d.IsActive))
        {
            dp.IsActive = false;
        }

        Audit(actorUserId, organisationId, "Lifecycle.Offboarded", "Membership", membershipId.ToString(), "Allowed", null, "Revoked", reason, targetMembershipId: membershipId);
    }

    // -------------------------------------------------------------------------
    // Dashboards, Security Events & Legacy Migration Report
    // -------------------------------------------------------------------------
    public IamPlatformDashboardDto GetPlatformDashboard()
    {
        var orgs = _store.Organisations.Values.ToList();
        var activeMemberships = _store.Memberships.Values.Count(m => m.Status == MembershipStatus.Active);
        var pendingSupport = _store.SupportAccessRequests.Values.Count(r => r.Status == SupportAccessStatus.PendingOwnerApproval);
        var alerts24h = _store.SecurityEvents.Count(e => e.TimestampUtc >= DateTime.UtcNow.AddHours(-24) && e.Result != "Allowed");
        var modeDist = orgs.GroupBy(o => o.AdministrationMode.ToString()).ToDictionary(g => g.Key, g => g.Count());

        return new IamPlatformDashboardDto(
            orgs.Count,
            orgs.Count(o => !o.IsSuspended),
            orgs.Count(o => o.IsSuspended),
            orgs.Count(o => o.IsDemoEnvironment),
            activeMemberships,
            pendingSupport,
            alerts24h,
            modeDist);
    }

    public IamOrganisationDashboardDto GetOrganisationDashboard(long organisationId)
    {
        var org = GetOrEnsureOrganisation(organisationId);
        var members = _store.Memberships.Values.Where(m => m.OrganisationId == organisationId).ToList();
        var authPolicy = GetAuthPolicy(organisationId);
        var missingMfa = members.Count(m =>
            m.Status == MembershipStatus.Active &&
            (authPolicy.RequireMfaForAll || (authPolicy.RequireMfaForAdmins && m.AdminPortalEnabled)) &&
            _store.Users.TryGetValue(m.UserId, out var u) && !u.MfaEnrolled);

        return new IamOrganisationDashboardDto(
            organisationId,
            org.AdministrationMode,
            members.Count,
            members.Count(m => m.Status == MembershipStatus.Active),
            members.Count(m => m.Status == MembershipStatus.Suspended),
            _store.Invitations.Values.Count(i => i.OrganisationId == organisationId && i.Status == InvitationStatus.Pending && i.ExpiresAtUtc > DateTime.UtcNow),
            members.Count(m => m.Status == MembershipStatus.Active && (m.IsOrganisationOwner || m.AdminPortalEnabled)),
            _store.Roles.Values.Count(r => r.OrganisationId == organisationId && !r.IsSystemRole && r.IsActive),
            members.Count(m => m.Status == MembershipStatus.Active && (m.IsOrganisationOwner || m.AdminPortalEnabled)),
            missingMfa,
            _store.TemporaryGrants.Values.Count(g => g.OrganisationId == organisationId && g.Status == "Active" && g.ExpiresAtUtc <= DateTime.UtcNow.AddHours(24)),
            _store.AccessRequests.Values.Count(r => r.OrganisationId == organisationId && r.Status == AccessRequestStatus.PendingApproval),
            _store.AccessReviews.Values.Count(r => r.OrganisationId == organisationId && r.Status == AccessReviewStatus.Open),
            _store.SecurityEvents.Count(e => e.OrganisationId == organisationId && e.TimestampUtc >= DateTime.UtcNow.AddDays(-7)),
            org.MaxActiveUsers);
    }

    public IReadOnlyList<IamSecurityEventDto> ListSecurityEvents(long? organisationId = null, int take = 100) =>
        _store.SecurityEvents
            .Where(e => !organisationId.HasValue || e.OrganisationId == organisationId.Value)
            .OrderByDescending(e => e.TimestampUtc)
            .Take(Math.Clamp(take, 1, 500))
            .ToList();

    public LegacyIamMigrationReportDto GenerateLegacyMigrationReport(
        int legacyUserCount,
        int platformAdmins,
        int orgAdmins,
        int employees,
        IEnumerable<string>? ambiguousRecords = null)
    {
        var flagged = ambiguousRecords?.Where(x => !string.IsNullOrWhiteSpace(x)).ToList() ?? [];
        return new LegacyIamMigrationReportDto(
            legacyUserCount,
            platformAdmins,
            orgAdmins,
            employees,
            flagged.Count,
            flagged,
            flagged.Count == 0);
    }

    // -------------------------------------------------------------------------
    // Internal Security Helpers
    // -------------------------------------------------------------------------
    private bool IsPlatformSuperAdmin(long userId) =>
        _store.Users.TryGetValue(userId, out var u) && u.IsActive && u.IsPlatformSuperAdmin;

    private void RequirePlatformSuperAdmin(long actorUserId, string action)
    {
        if (!IsPlatformSuperAdmin(actorUserId))
        {
            Audit(actorUserId, null, action, "Platform", "Global", "Denied", null, null, "Requires Platform Super Administrator authority.");
            throw new UnauthorizedAccessException($"Action '{action}' requires Platform Super Administrator authority.");
        }
    }

    private void EnsureCanAccessOrganisationAdministration(long actorUserId, long organisationId, string requiredPermission)
    {
        if (IsPlatformSuperAdmin(actorUserId))
            return;

        var actorMembership = _store.Memberships.Values.FirstOrDefault(m =>
            m.UserId == actorUserId && m.OrganisationId == organisationId && m.Status == MembershipStatus.Active);

        if (actorMembership is null)
        {
            Audit(actorUserId, organisationId, requiredPermission, "Organisation", organisationId.ToString(), "Denied", null, null, "Cross-tenant administration denied.");
            throw new UnauthorizedAccessException("Administrator does not hold an active membership in the target organisation.");
        }

        if (actorMembership.IsOrganisationOwner)
            return;

        var effective = _evaluator.GetEffectiveAccessAsync(actorUserId, organisationId).GetAwaiter().GetResult();
        if (!effective.EffectivePermissionCodes.Contains(requiredPermission))
        {
            Audit(actorUserId, organisationId, requiredPermission, "Organisation", organisationId.ToString(), "Denied", null, null, $"Missing required permission '{requiredPermission}'.");
            throw new UnauthorizedAccessException($"Missing required permission '{requiredPermission}' in organisation {organisationId}.");
        }
    }

    private void ValidateRolePermissionsForActor(long actorUserId, long organisationId, IEnumerable<string> requestedPermissions, List<DataAccessScopeDto> requestedScopes)
    {
        var isSuper = IsPlatformSuperAdmin(actorUserId);
        var actorMembership = _store.Memberships.Values.FirstOrDefault(m =>
            m.UserId == actorUserId && m.OrganisationId == organisationId && m.Status == MembershipStatus.Active);

        var isOwner = actorMembership?.IsOrganisationOwner == true;
        var actorEffective = isSuper || isOwner
            ? null
            : _evaluator.GetEffectiveAccessAsync(actorUserId, organisationId).GetAwaiter().GetResult();

        var delegationPolicy = actorMembership is null
            ? null
            : _store.DelegationPolicies.Values.FirstOrDefault(p =>
                p.OrganisationId == organisationId &&
                p.DelegateMembershipId == actorMembership.MembershipId &&
                p.IsActive &&
                (!p.ExpiresAtUtc.HasValue || p.ExpiresAtUtc.Value > DateTime.UtcNow));

        foreach (var code in requestedPermissions)
        {
            if (!MasterPermissionCatalogue.ByCode.TryGetValue(code, out var perm))
                throw new InvalidOperationException($"Permission '{code}' does not exist in the approved Master Permission Catalogue.");

            // Organisation admins can NEVER grant platform-scoped or non-delegatable permissions
            if (!isSuper && (perm.Scope == PermissionScope.Platform || !perm.IsDelegatable))
                throw new UnauthorizedAccessException($"Permission '{code}' is a protected platform permission and cannot be granted by organisation administrators.");

            if (!isSuper && !isOwner)
            {
                if (delegationPolicy is not null)
                {
                    if (!delegationPolicy.AllowedPermissionCodes.Contains(code, StringComparer.OrdinalIgnoreCase) || perm.RiskLevel > delegationPolicy.MaxRiskLevel)
                        throw new UnauthorizedAccessException($"Delegation policy does not authorise granting permission '{code}'.");
                }
                else if (actorEffective is null || !actorEffective.EffectivePermissionCodes.Contains(code))
                {
                    throw new UnauthorizedAccessException($"Privilege escalation blocked: administrator cannot grant permission '{code}' that they do not hold.");
                }
            }
        }

        // Validate scope authority for non-owner delegated admins
        if (!isSuper && !isOwner && delegationPolicy is not null && delegationPolicy.AllowedScopes.Count > 0 && requestedScopes.Count > 0)
        {
            foreach (var reqScope in requestedScopes)
            {
                var scopeAllowed = delegationPolicy.AllowedScopes.Any(a =>
                    a.ScopeType == DataAccessScopeType.Organisation ||
                    (a.ScopeType == reqScope.ScopeType && (!a.TargetEntityId.HasValue || a.TargetEntityId == reqScope.TargetEntityId)));

                if (!scopeAllowed)
                    throw new UnauthorizedAccessException($"Delegation scope violation: cannot grant scope '{reqScope.ScopeType}:{reqScope.TargetEntityId}' outside authorised delegation boundary.");
            }
        }
    }

    private void ValidateSeparationOfDuties(long organisationId, long targetMembershipId, IEnumerable<string> additionalPermissions, long? excludeRoleId = null)
    {
        var activePerms = new HashSet<string>(additionalPermissions, StringComparer.OrdinalIgnoreCase);

        foreach (var mr in _store.MembershipRoles.Values.Where(x => x.MembershipId == targetMembershipId && x.OrganisationId == organisationId && x.Status == "Active" && x.RoleId != excludeRoleId))
        {
            if (_store.Roles.TryGetValue(mr.RoleId, out var r) && r.IsActive)
            {
                foreach (var p in r.PermissionCodes)
                    activePerms.Add(p);
            }
        }

        foreach (var rule in ListSeparationOfDutyRules(organisationId))
        {
            if (activePerms.Contains(rule.ConflictingPermissionA) && activePerms.Contains(rule.ConflictingPermissionB))
            {
                throw new InvalidOperationException($"Separation of Duties conflict ({rule.RuleName}): a single user cannot hold both '{rule.ConflictingPermissionA}' and '{rule.ConflictingPermissionB}'.");
            }
        }
    }

    private void RevokeSessionsForMembershipInternal(long organisationId, long membershipId, string reason)
    {
        foreach (var session in _store.Sessions.Values.Where(s => s.OrganisationId == organisationId && s.MembershipId == membershipId && !s.IsRevoked))
        {
            session.IsRevoked = true;
            session.RevokedReason = reason;
        }
    }

    private static string ComputeSha256Hex(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes);
    }

    private void Audit(
        long actorUserId,
        long? organisationId,
        string action,
        string resourceType,
        string resourceId,
        string result,
        object? beforeState,
        object? afterState,
        string? reason = null,
        long? targetUserId = null,
        long? targetMembershipId = null)
    {
        _store.RecordEvent(new IamSecurityEventDto
        {
            OrganisationId = organisationId,
            ActorUserId = actorUserId,
            TargetUserId = targetUserId,
            TargetMembershipId = targetMembershipId,
            Action = action,
            ResourceType = resourceType,
            ResourceId = resourceId,
            BeforeStateJson = beforeState is null ? null : JsonSerializer.Serialize(beforeState),
            AfterStateJson = afterState is null ? null : JsonSerializer.Serialize(afterState),
            Result = result,
            Reason = reason,
            TimestampUtc = DateTime.UtcNow,
            SourceContext = "HRM.IdentityAccess"
        });
    }
}
