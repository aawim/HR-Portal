using System.Collections.Concurrent;
using HRM.Application.Interfaces.SaaS;
using HRM.IdentityAccess.Contracts;
using HRM.IdentityAccess.Contracts.Interfaces;
using HRM.IdentityAccess.Permissions;

namespace HRM.IdentityAccess.Authorization;

/// <summary>
/// Unified RBAC + ABAC + Scoped + Subscription-Entitlement + Conditional Policy Authorisation Engine.
/// Default-deny. Strictly binds each permission grant to its originating role assignment's access scope.
/// </summary>
public sealed class EnterprisePermissionEvaluator : IPermissionEvaluator
{
    private readonly IamDataStore _store;
    private readonly IFeatureEntitlementService? _entitlements;
    private readonly ConcurrentDictionary<string, EffectiveAccessResult> _versionedCache = new(StringComparer.Ordinal);

    public EnterprisePermissionEvaluator(IamDataStore store, IFeatureEntitlementService? entitlements = null)
    {
        _store = store;
        _entitlements = entitlements;
    }

    public async Task<bool> HasPermissionAsync(
        PermissionEvaluationContext context,
        CancellationToken cancellationToken = default)
    {
        if (context is null || context.UserId <= 0 || context.OrganisationId <= 0 || string.IsNullOrWhiteSpace(context.PermissionCode))
            return false;

        var now = context.EvaluationTimeUtc ?? DateTime.UtcNow;

        if (!_store.Users.TryGetValue(context.UserId, out var user) || !user.IsActive)
            return false;

        if (!_store.Organisations.TryGetValue(context.OrganisationId, out var org))
            return false;

        // Strict demo isolation: demo accounts can NEVER access production organisations.
        if (user.IsDemoAccount && !org.IsDemoEnvironment)
            return false;

        if (org.IsDemoEnvironment && org.DemoExpiresAtUtc.HasValue && org.DemoExpiresAtUtc.Value <= now)
            return false;

        if (org.IsSuspended)
            return false;

        // Platform-scoped permissions are only valid for Platform Super Administrators.
        if (!MasterPermissionCatalogue.ByCode.TryGetValue(context.PermissionCode, out var permMeta) || !permMeta.IsActive)
            return false;

        if (permMeta.Scope == PermissionScope.Platform)
            return user.IsPlatformSuperAdmin && (!permMeta.RequiresMfa || context.MfaVerified);

        // Enforce subscription entitlement for module-gated permissions (core IAM & audit remain available).
        if (!string.IsNullOrWhiteSpace(permMeta.RequiredFeatureKey))
        {
            if (!org.SubscriptionActive)
                return false;

            var entitled = org.EnabledEntitlements.Contains(permMeta.RequiredFeatureKey)
                           || (_entitlements is not null && (await _entitlements.EvaluateAsync((int)org.OrganisationId, permMeta.RequiredFeatureKey, true, cancellationToken)).IsSubscriptionEnabled);
            if (!entitled)
                return false;
        }

        // Conditional MFA check
        var authPolicy = _store.AuthPolicies.TryGetValue(context.OrganisationId, out var ap)
            ? ap
            : new IamAuthPolicyDto { OrganisationId = context.OrganisationId };

        if ((permMeta.RequiresMfa || authPolicy.RequireMfaForAll) && !context.MfaVerified)
            return false;

        // Check if active membership exists in this organisation
        var membership = _store.Memberships.Values.FirstOrDefault(m =>
            m.UserId == context.UserId &&
            m.OrganisationId == context.OrganisationId &&
            m.Status == MembershipStatus.Active &&
            m.EffectiveFromUtc <= now &&
            (!m.EffectiveToUtc.HasValue || m.EffectiveToUtc.Value > now));

        // If a session ID is supplied, validate security stamp, org binding, expiration, and permission version.
        if (!string.IsNullOrWhiteSpace(context.SessionId))
        {
            if (!_store.Sessions.TryGetValue(context.SessionId, out var session))
                return false;

            if (session.IsRevoked || session.ExpiresAtUtc <= now)
                return false;

            if (session.UserId != context.UserId || session.OrganisationId != context.OrganisationId)
                return false;

            if (!string.Equals(session.SecurityStampSnapshot, user.SecurityStamp, StringComparison.Ordinal))
                return false;

            if (membership is not null && session.PermissionVersionSnapshot != membership.PermissionVersion)
                return false;
        }

        // Evaluate active grants (strictly keeping each grant paired with its own scopes)
        var effective = await EvaluateInternalAsync(user, org, membership, now, cancellationToken);
        if (!effective.IsAuthorisedInOrganisation)
            return false;

        var matchingGrants = effective.Grants.Where(g =>
            !g.IsBlockedByEntitlement &&
            string.Equals(g.PermissionCode, context.PermissionCode, StringComparison.OrdinalIgnoreCase) &&
            g.EffectiveFromUtc <= now &&
            (!g.EffectiveToUtc.HasValue || g.EffectiveToUtc.Value > now));

        foreach (var grant in matchingGrants)
        {
            if (ScopeSatisfies(grant.Scopes, context))
                return true;
        }

        return false;
    }

    public async Task<EffectiveAccessResult> GetEffectiveAccessAsync(
        long userId,
        long organisationId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        if (!_store.Users.TryGetValue(userId, out var user) || !user.IsActive)
        {
            return new EffectiveAccessResult
            {
                UserId = userId,
                OrganisationId = organisationId,
                IsAuthorisedInOrganisation = false,
                DenyReason = "Global user account is missing or inactive."
            };
        }

        if (!_store.Organisations.TryGetValue(organisationId, out var org))
        {
            return new EffectiveAccessResult
            {
                UserId = userId,
                OrganisationId = organisationId,
                IsAuthorisedInOrganisation = false,
                DenyReason = "Organisation not found."
            };
        }

        if (user.IsDemoAccount && !org.IsDemoEnvironment)
        {
            return new EffectiveAccessResult
            {
                UserId = userId,
                OrganisationId = organisationId,
                IsAuthorisedInOrganisation = false,
                DenyReason = "Demo accounts are strictly isolated from production organisations."
            };
        }

        if (org.IsSuspended)
        {
            return new EffectiveAccessResult
            {
                UserId = userId,
                OrganisationId = organisationId,
                IsAuthorisedInOrganisation = false,
                DenyReason = "Organisation is currently suspended."
            };
        }

        var membership = _store.Memberships.Values.FirstOrDefault(m =>
            m.UserId == userId &&
            m.OrganisationId == organisationId &&
            m.Status == MembershipStatus.Active &&
            m.EffectiveFromUtc <= now &&
            (!m.EffectiveToUtc.HasValue || m.EffectiveToUtc.Value > now));

        var cacheKey = $"iam:eff:{userId}:{organisationId}:{membership?.PermissionVersion ?? 0}:{user.SecurityStamp}:{org.SubscriptionActive}:{org.EnabledEntitlements.Count}";
        if (_versionedCache.TryGetValue(cacheKey, out var cached))
            return cached;

        var computed = await EvaluateInternalAsync(user, org, membership, now, cancellationToken);
        _versionedCache[cacheKey] = computed;
        return computed;
    }

    public Task InvalidateUserCacheAsync(long userId, long? organisationId = null, CancellationToken cancellationToken = default)
    {
        var prefix = organisationId.HasValue ? $"iam:eff:{userId}:{organisationId.Value}:" : $"iam:eff:{userId}:";
        foreach (var key in _versionedCache.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal))
                _versionedCache.TryRemove(key, out _);
        }
        return Task.CompletedTask;
    }

    private async Task<EffectiveAccessResult> EvaluateInternalAsync(
        GlobalUserIdentityDto user,
        OrganisationIamConfigDto org,
        OrganisationMembershipDto? membership,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var result = new EffectiveAccessResult
        {
            UserId = user.UserId,
            OrganisationId = org.OrganisationId,
            MembershipId = membership?.MembershipId,
            MembershipPermissionVersion = membership?.PermissionVersion ?? 0
        };

        var grants = new List<PermissionGrantTraceDto>();

        // 1. Active Organisation Membership role assignments + temporary grants
        if (membership is not null)
        {
            result.IsAuthorisedInOrganisation = true;

            var assignments = _store.MembershipRoles.Values.Where(mr =>
                mr.MembershipId == membership.MembershipId &&
                mr.OrganisationId == org.OrganisationId &&
                string.Equals(mr.Status, "Active", StringComparison.OrdinalIgnoreCase) &&
                mr.EffectiveFromUtc <= now &&
                (!mr.EffectiveToUtc.HasValue || mr.EffectiveToUtc.Value > now));

            foreach (var assignment in assignments)
            {
                if (!_store.Roles.TryGetValue(assignment.RoleId, out var role) || !role.IsActive)
                    continue;

                // Enforce tenant boundary on role ownership
                if (role.OrganisationId.HasValue && role.OrganisationId.Value != org.OrganisationId)
                    continue;

                var effectiveScopes = assignment.Scopes.Count > 0 ? assignment.Scopes : role.DefaultScopes;
                if (effectiveScopes.Count == 0)
                {
                    effectiveScopes = [new DataAccessScopeDto { OrganisationId = org.OrganisationId, ScopeType = DataAccessScopeType.OwnRecords, TargetLabel = "Own Records" }];
                }

                foreach (var permCode in role.PermissionCodes)
                {
                    var blocked = await IsBlockedByEntitlementAsync(org, permCode, cancellationToken);
                    grants.Add(new PermissionGrantTraceDto
                    {
                        PermissionCode = permCode,
                        GrantedThrough = $"Role: {role.RoleName}",
                        OrganisationId = org.OrganisationId,
                        Scopes = effectiveScopes,
                        EffectiveFromUtc = assignment.EffectiveFromUtc,
                        EffectiveToUtc = assignment.EffectiveToUtc,
                        Status = blocked ? "Blocked (Unlicensed Module)" : "Active",
                        IsBlockedByEntitlement = blocked,
                        RestrictionNote = blocked ? "Requires active subscription entitlement." : null
                    });
                }
            }

            // 2. Active Temporary / Emergency Access Grants
            var tempGrants = _store.TemporaryGrants.Values.Where(tg =>
                tg.TargetMembershipId == membership.MembershipId &&
                tg.OrganisationId == org.OrganisationId &&
                string.Equals(tg.Status, "Active", StringComparison.OrdinalIgnoreCase) &&
                tg.StartsAtUtc <= now &&
                tg.ExpiresAtUtc > now);

            foreach (var tg in tempGrants)
            {
                foreach (var permCode in tg.PermissionCodes)
                {
                    var blocked = await IsBlockedByEntitlementAsync(org, permCode, cancellationToken);
                    grants.Add(new PermissionGrantTraceDto
                    {
                        PermissionCode = permCode,
                        GrantedThrough = tg.IsEmergency ? $"Emergency Access #{tg.GrantId}" : $"Temporary Grant #{tg.GrantId}",
                        OrganisationId = org.OrganisationId,
                        Scopes = tg.Scopes,
                        EffectiveFromUtc = tg.StartsAtUtc,
                        EffectiveToUtc = tg.ExpiresAtUtc,
                        Status = blocked ? "Blocked (Unlicensed Module)" : "Active (Temporary)",
                        IsBlockedByEntitlement = blocked,
                        RestrictionNote = tg.Reason
                    });
                }
            }
        }
        else
        {
            // 3. Controlled Platform Support Access (ONLY when approved by Organisation Owner, active, unexpired)
            var activeSupport = _store.SupportAccessRequests.Values.FirstOrDefault(sr =>
                sr.SupportOfficerUserId == user.UserId &&
                sr.OrganisationId == org.OrganisationId &&
                sr.Status == SupportAccessStatus.Active &&
                sr.ApprovedByOwnerUserId.HasValue &&
                sr.StartsAtUtc.HasValue && sr.StartsAtUtc.Value <= now &&
                sr.ExpiresAtUtc > now);

            if (activeSupport is not null)
            {
                result.IsAuthorisedInOrganisation = true;
                foreach (var permCode in activeSupport.RequestedPermissionCodes)
                {
                    // Read-only default blocks non-view actions unless explicitly approved as non-read-only
                    if (activeSupport.ReadOnlyDefault && !permCode.EndsWith(".view", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var blocked = await IsBlockedByEntitlementAsync(org, permCode, cancellationToken);
                    grants.Add(new PermissionGrantTraceDto
                    {
                        PermissionCode = permCode,
                        GrantedThrough = $"Approved Support Access ({activeSupport.TicketReference})",
                        OrganisationId = org.OrganisationId,
                        Scopes = activeSupport.Scopes,
                        EffectiveFromUtc = activeSupport.StartsAtUtc ?? now,
                        EffectiveToUtc = activeSupport.ExpiresAtUtc,
                        Status = "Active (Controlled Support)",
                        IsBlockedByEntitlement = blocked,
                        RestrictionNote = $"Approved by Org Owner #{activeSupport.ApprovedByOwnerUserId}"
                    });
                }
            }
            else
            {
                result.IsAuthorisedInOrganisation = false;
                result.DenyReason = "No active membership or approved support access in the target organisation.";
            }
        }

        result.Grants = grants;
        result.EffectivePermissionCodes = new HashSet<string>(
            grants.Where(g => !g.IsBlockedByEntitlement).Select(g => g.PermissionCode),
            StringComparer.OrdinalIgnoreCase);

        return result;
    }

    private async Task<bool> IsBlockedByEntitlementAsync(OrganisationIamConfigDto org, string permCode, CancellationToken ct)
    {
        if (!MasterPermissionCatalogue.ByCode.TryGetValue(permCode, out var meta))
            return true;

        if (string.IsNullOrWhiteSpace(meta.RequiredFeatureKey))
            return false;

        if (!org.SubscriptionActive)
            return true;

        if (org.EnabledEntitlements.Contains(meta.RequiredFeatureKey))
            return false;

        if (_entitlements is not null && (await _entitlements.EvaluateAsync((int)org.OrganisationId, meta.RequiredFeatureKey, true, ct)).IsSubscriptionEnabled)
            return false;

        return true;
    }

    private static bool ScopeSatisfies(List<DataAccessScopeDto> grantScopes, PermissionEvaluationContext context)
    {
        if (grantScopes.Count == 0)
            return false;

        // If no specific target scope/entity was requested, any valid scope in the org suffices.
        if (!context.RequiredScopeType.HasValue && !context.TargetEntityId.HasValue && !context.TargetOwnerUserId.HasValue)
            return true;

        foreach (var scope in grantScopes)
        {
            if (scope.OrganisationId != context.OrganisationId)
                continue;

            // Organisation-wide scope covers all sub-entities within the same organisation.
            if (scope.ScopeType == DataAccessScopeType.Organisation)
                return true;

            // OwnRecords only matches when TargetOwnerUserId == UserId.
            if (scope.ScopeType == DataAccessScopeType.OwnRecords)
            {
                if (context.TargetOwnerUserId.HasValue && context.TargetOwnerUserId.Value == context.UserId)
                    return true;
                continue;
            }

            // Specific structural scope (Department, Branch, Division, Team, Project, Employee, etc.)
            if (context.RequiredScopeType.HasValue && scope.ScopeType == context.RequiredScopeType.Value)
            {
                if (!context.TargetEntityId.HasValue || !scope.TargetEntityId.HasValue || scope.TargetEntityId.Value == context.TargetEntityId.Value)
                    return true;
            }
        }

        return false;
    }
}
