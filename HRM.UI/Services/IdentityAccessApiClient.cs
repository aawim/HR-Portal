using System.Net.Http.Json;
using HRM.IdentityAccess.Contracts;

namespace HRM.UI.Services;

/// <summary>
/// Typed HTTP client bridging HRM.UI to HRM.Api (/api/iam) for Multi-Tenant Identity & Access Management.
/// </summary>
public sealed class IdentityAccessApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<IamPermissionDto>> GetPermissionCatalogueAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IamPermissionDto>>("api/iam/catalogue/permissions", ct) ?? [];

    public async Task<IReadOnlyList<RoleTemplateDto>> GetRoleTemplatesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<RoleTemplateDto>>("api/iam/catalogue/role-templates", ct) ?? [];

    // Platform Administration
    public Task<IamPlatformDashboardDto?> GetPlatformDashboardAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<IamPlatformDashboardDto>("api/iam/platform/dashboard", ct);

    public async Task<IReadOnlyList<OrganisationIamConfigDto>> ListPlatformOrganisationsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<OrganisationIamConfigDto>>("api/iam/platform/organisations", ct) ?? [];

    public async Task<OrganisationIamConfigDto?> ChangeAdministrationModeAsync(long orgId, AdministrationMode mode, string reason, CancellationToken ct = default)
    {
        var resp = await http.PutAsJsonAsync($"api/iam/platform/organisations/{orgId}/mode", new { Mode = mode, Reason = reason }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<OrganisationIamConfigDto>(cancellationToken: ct);
    }

    public async Task<OrganisationIamConfigDto?> ProvisionDemoOrgAsync(long orgId, string name, int ttlHours = 72, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/iam/platform/demo-organisations", new { OrganisationId = orgId, Name = name, TtlHours = ttlHours }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<OrganisationIamConfigDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<SupportAccessRequestDto>> ListPlatformSupportRequestsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<SupportAccessRequestDto>>("api/iam/platform/support-requests", ct) ?? [];

    public async Task<IReadOnlyList<IamSecurityEventDto>> ListPlatformSecurityEventsAsync(int take = 100, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IamSecurityEventDto>>($"api/iam/platform/security-events?take={take}", ct) ?? [];

    // Organisation Administration
    public Task<IamOrganisationDashboardDto?> GetOrgDashboardAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<IamOrganisationDashboardDto>("api/iam/org/dashboard", ct);

    public async Task<IReadOnlyList<OrganisationMembershipDto>> ListOrgMembershipsAsync(string? search = null, CancellationToken ct = default)
    {
        var url = string.IsNullOrWhiteSpace(search) ? "api/iam/org/memberships" : $"api/iam/org/memberships?search={Uri.EscapeDataString(search)}";
        return await http.GetFromJsonAsync<List<OrganisationMembershipDto>>(url, ct) ?? [];
    }

    public async Task<OrganisationMembershipDto?> ChangeMembershipStatusAsync(long membershipId, MembershipStatus status, string reason, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync($"api/iam/org/memberships/{membershipId}/status", new { Status = status, Reason = reason }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<OrganisationMembershipDto>(cancellationToken: ct);
    }

    public Task<EffectiveAccessResult?> GetEffectiveAccessAsync(long userId, CancellationToken ct = default)
        => http.GetFromJsonAsync<EffectiveAccessResult>($"api/iam/org/memberships/{userId}/effective-access", ct);

    public async Task<IReadOnlyList<IamRoleDto>> ListOrgRolesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IamRoleDto>>("api/iam/org/roles", ct) ?? [];

    public async Task<IReadOnlyList<IamRoleDto>> ProvisionDefaultRolesAsync(CancellationToken ct = default)
    {
        var resp = await http.PostAsync("api/iam/org/roles/provision-defaults", null, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<List<IamRoleDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<IamRoleDto?> CreateCustomRoleAsync(IamRoleDto role, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/iam/org/roles", role, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<IamRoleDto>(cancellationToken: ct);
    }

    public async Task<IamRoleDto?> UpdateCustomRoleAsync(long roleId, IamRoleDto role, CancellationToken ct = default)
    {
        var resp = await http.PutAsJsonAsync($"api/iam/org/roles/{roleId}", role, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<IamRoleDto>(cancellationToken: ct);
    }

    public async Task<RoleImpactAnalysisDto?> AnalyzeRoleImpactAsync(long roleId, List<string> proposedPermissions, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync($"api/iam/org/roles/{roleId}/impact", proposedPermissions, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<RoleImpactAnalysisDto>(cancellationToken: ct);
    }

    public async Task<MembershipRoleAssignmentDto?> AssignRoleAsync(long membershipId, long roleId, List<DataAccessScopeDto> scopes, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync($"api/iam/org/memberships/{membershipId}/roles", new { RoleId = roleId, Scopes = scopes }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<MembershipRoleAssignmentDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<IamInvitationDto>> ListInvitationsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IamInvitationDto>>("api/iam/org/invitations", ct) ?? [];

    public async Task<CreateInvitationResult?> CreateInvitationAsync(string email, string fullName, MembershipType type, List<long> roleIds, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/iam/org/invitations", new { Email = email, FullName = fullName, MembershipType = type, RoleIds = roleIds, Scopes = new List<DataAccessScopeDto>(), ExpiresInHours = 48 }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<CreateInvitationResult>(cancellationToken: ct);
    }

    public Task<IamAuthPolicyDto?> GetAuthPolicyAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<IamAuthPolicyDto>("api/iam/org/auth-policy", ct);

    public async Task<IamAuthPolicyDto?> SaveAuthPolicyAsync(IamAuthPolicyDto policy, CancellationToken ct = default)
    {
        var resp = await http.PutAsJsonAsync("api/iam/org/auth-policy", policy, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<IamAuthPolicyDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<IamUserSessionDto>> ListActiveSessionsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IamUserSessionDto>>("api/iam/org/sessions", ct) ?? [];

    public async Task RevokeSessionAsync(string sessionId, string reason, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync($"api/iam/org/sessions/{sessionId}/revoke", new { Reason = reason }, ct);
        resp.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<SupportAccessRequestDto>> ListOrgSupportRequestsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<SupportAccessRequestDto>>("api/iam/org/support-requests", ct) ?? [];

    public async Task<SupportAccessRequestDto?> DecideSupportRequestAsync(long requestId, bool approve, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync($"api/iam/org/support-requests/{requestId}/decision", new { Approve = approve }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SupportAccessRequestDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<ServiceAccountDto>> ListServiceAccountsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<ServiceAccountDto>>("api/iam/org/service-accounts", ct) ?? [];

    public async Task<CreateServiceAccountResult?> CreateServiceAccountAsync(string name, string purpose, List<string> perms, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/iam/org/service-accounts", new { AccountName = name, Purpose = purpose, PermissionCodes = perms, ExpiresInDays = 90 }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<CreateServiceAccountResult>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<AccessReviewDto>> ListAccessReviewsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<AccessReviewDto>>("api/iam/org/access-reviews", ct) ?? [];

    public async Task<AccessReviewDto?> StartAccessReviewAsync(string title, string cycle = "Quarterly", CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/iam/org/access-reviews", new { Title = title, Cycle = cycle, DueInDays = 14 }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<AccessReviewDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<IamSecurityEventDto>> ListOrgSecurityEventsAsync(int take = 100, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IamSecurityEventDto>>($"api/iam/org/security-events?take={take}", ct) ?? [];
}
