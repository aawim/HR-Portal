using System.Net.Http.Json;
using HRM.OrganisationProvisioning.Contracts;

namespace HRM.UI.Services;

/// <summary>
/// Typed HTTP client bridging HRM.UI to HRM.Api (/api/provisioning) for Industry Solution Packs,
/// Global Template Library, Onboarding Wizard, Rotation Designer, and Default Assignment Policies.
/// </summary>
public sealed class OrganisationProvisioningApiClient(HttpClient http)
{
    public async Task<List<HRM.DTOs.Organisation.TenantOnboardingFlowDto>> ListTenantDraftsAsync() => await http.GetFromJsonAsync<List<HRM.DTOs.Organisation.TenantOnboardingFlowDto>>("api/v1/tenant-onboarding") ?? [];
    public async Task<HRM.DTOs.Organisation.TenantOnboardingOptionsDto> GetTenantOptionsAsync() => await http.GetFromJsonAsync<HRM.DTOs.Organisation.TenantOnboardingOptionsDto>("api/v1/tenant-onboarding/options") ?? new();
    public async Task<HRM.DTOs.Organisation.TenantOnboardingFlowDto> SaveTenantDraftAsync(HRM.DTOs.Organisation.TenantOnboardingFlowDto input)
    {
        using var response = await http.PutAsJsonAsync("api/v1/tenant-onboarding", input);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<HRM.DTOs.Organisation.TenantOnboardingFlowDto>())!;
    }
    public async Task<HRM.DTOs.Organisation.TenantOnboardingFlowDto> ActivateTenantAsync(Guid id)
    {
        using var response = await http.PostAsync($"api/v1/tenant-onboarding/{id}/activate", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<HRM.DTOs.Organisation.TenantOnboardingFlowDto>())!;
    }
    public async Task<HRM.DTOs.Organisation.TenantSetupStatusDto> GetTenantSetupAsync() => (await http.GetFromJsonAsync<HRM.DTOs.Organisation.TenantSetupStatusDto>("api/v1/tenant-onboarding/my-setup"))!;
    public async Task ReviewTenantSetupAsync(string step)
    {
        using var response = await http.PostAsync($"api/v1/tenant-onboarding/my-setup/{step}", null);
        response.EnsureSuccessStatusCode();
    }
    public Task<PlatformProvisioningDashboardDto?> GetPlatformDashboardAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<PlatformProvisioningDashboardDto>("api/provisioning/platform/dashboard", ct);

    public async Task<IReadOnlyList<IndustryDto>> ListIndustriesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IndustryDto>>("api/provisioning/industries", ct) ?? [];

    public async Task<IReadOnlyList<OperatingModelDto>> ListOperatingModelsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<OperatingModelDto>>("api/provisioning/operating-models", ct) ?? [];

    public async Task<IReadOnlyList<GlobalTemplateDto>> ListGlobalTemplatesAsync(TemplateCategory? category = null, string? industryCode = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (category.HasValue) qs.Add($"category={category.Value}");
        if (!string.IsNullOrWhiteSpace(industryCode)) qs.Add($"industryCode={Uri.EscapeDataString(industryCode)}");
        var url = qs.Count == 0 ? "api/provisioning/templates/global" : $"api/provisioning/templates/global?{string.Join('&', qs)}";
        return await http.GetFromJsonAsync<List<GlobalTemplateDto>>(url, ct) ?? [];
    }

    public async Task<IReadOnlyList<SolutionPackDto>> ListSolutionPacksAsync(string? industryCode = null, CancellationToken ct = default)
    {
        var url = string.IsNullOrWhiteSpace(industryCode) ? "api/provisioning/solution-packs" : $"api/provisioning/solution-packs?industryCode={Uri.EscapeDataString(industryCode)}";
        return await http.GetFromJsonAsync<List<SolutionPackDto>>(url, ct) ?? [];
    }

    public Task<TemplateCentreDashboardDto?> GetTemplateCentreDashboardAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<TemplateCentreDashboardDto>("api/provisioning/organisation/dashboard", ct);

    public async Task<IReadOnlyList<OrganisationTemplateDto>> ListOrgTemplatesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<OrganisationTemplateDto>>("api/provisioning/organisation/templates", ct) ?? [];

    public async Task<OrganisationTemplateDto?> ImportTemplateAsync(string globalTemplateCode, string? customName = null, Dictionary<string, string>? settings = null, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/provisioning/organisation/templates/import", new { GlobalTemplateCode = globalTemplateCode, CustomLocalName = customName, CustomSettings = settings }, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<OrganisationTemplateDto>(cancellationToken: ct);
    }

    public Task<ThreeWayComparisonDto?> CompareTemplateAsync(long localTemplateId, CancellationToken ct = default)
        => http.GetFromJsonAsync<ThreeWayComparisonDto>($"api/provisioning/organisation/templates/{localTemplateId}/compare", ct);

    public async Task<OrganisationTemplateDto?> ApplySelectiveUpgradeAsync(long localTemplateId, List<string> keysToAdopt, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync($"api/provisioning/organisation/templates/{localTemplateId}/upgrade", keysToAdopt, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<OrganisationTemplateDto>(cancellationToken: ct);
    }

    public async Task<ProvisioningPreviewResult?> PreviewProvisioningAsync(ProvisioningContext context, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/provisioning/organisation/preview", context, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ProvisioningPreviewResult>(cancellationToken: ct);
    }

    public async Task<ProvisioningJobDto?> ExecuteProvisioningAsync(ProvisioningContext context, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/provisioning/organisation/execute", context, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ProvisioningJobDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<ProvisioningJobDto>> ListOrgJobsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<ProvisioningJobDto>>("api/provisioning/organisation/jobs", ct) ?? [];

    public async Task<IReadOnlyList<RotationTemplateDto>> ListRotationsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<RotationTemplateDto>>("api/provisioning/organisation/rotations", ct) ?? [];

    public async Task<RotationTemplateDto?> SaveRotationAsync(RotationTemplateDto rotation, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/provisioning/organisation/rotations", rotation, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<RotationTemplateDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<DefaultAssignmentPolicyDto>> ListAssignmentPoliciesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<DefaultAssignmentPolicyDto>>("api/provisioning/organisation/assignment-policies", ct) ?? [];

    public async Task<DefaultAssignmentPolicyDto?> SaveAssignmentPolicyAsync(DefaultAssignmentPolicyDto policy, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/provisioning/organisation/assignment-policies", policy, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<DefaultAssignmentPolicyDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<PolicySimulationResultDto>> SimulatePoliciesAsync(List<PolicySimulationEmployeeDto> employees, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/provisioning/organisation/assignment-policies/simulate", employees, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<List<PolicySimulationResultDto>>(cancellationToken: ct) ?? [];
    }

    public Task<OnboardingDraftDto?> GetOnboardingDraftAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<OnboardingDraftDto>("api/provisioning/organisation/onboarding-draft", ct);

    public async Task<OnboardingDraftDto?> SaveOnboardingDraftAsync(OnboardingDraftDto draft, CancellationToken ct = default)
    {
        var resp = await http.PutAsJsonAsync("api/provisioning/organisation/onboarding-draft", draft, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<OnboardingDraftDto>(cancellationToken: ct);
    }
}
