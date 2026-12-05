using System.Net.Http.Json;
using HRM.Core.DTOs.EmploymentPolicies;
using HRM.Core.DTOs.MultiIndustry;
using HRM.Core.DTOs.SaaS;
using HRM.Integrations.Contracts;

namespace HRM.UI.Services;

/// <summary>
/// Typed HTTP client bridging independently deployable HRM.UI to HRM.Api endpoints
/// for PeopleAxis SaaS (/api/saas), Enterprise Integration Hub (/api/integrations),
/// SOE Employment Policies (/api/employment-policies), and Multi-Industry HCM (/api/multi-industry).
/// </summary>
public sealed class EnterprisePlatformApiClient(HttpClient http)
{
    // --- PeopleAxis SaaS & Billing ---
    public Task<EffectiveBrandingDto?> GetBrandingAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<EffectiveBrandingDto>("api/saas/branding", ct);

    public async Task<IReadOnlyList<SubscriptionPlanDto>> GetSubscriptionPlansAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<SubscriptionPlanDto>>("api/saas/plans", ct) ?? [];

    public async Task<CheckoutSessionResult?> CreateCheckoutSessionAsync(CheckoutSessionRequest request, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/saas/billing/checkout", request, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<CheckoutSessionResult>(cancellationToken: ct);
    }

    // --- Enterprise Integration Hub & SAP ---
    public async Task<IReadOnlyList<IntegrationProviderDescriptor>> GetIntegrationProvidersAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IntegrationProviderDescriptor>>("api/integrations/providers", ct) ?? [];

    public async Task<IReadOnlyList<IntegrationConnectionDto>> GetIntegrationConnectionsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IntegrationConnectionDto>>("api/integrations/connections", ct) ?? [];

    public async Task<IntegrationConnectionDto?> SaveIntegrationConnectionAsync(IntegrationConnectionDto dto, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/integrations/connections", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<IntegrationConnectionDto>(cancellationToken: ct);
    }

    public async Task<IntegrationConnectionResult?> TestIntegrationConnectionAsync(int id, CancellationToken ct = default)
    {
        var resp = await http.PostAsync($"api/integrations/connections/{id}/test", null, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<IntegrationConnectionResult>(cancellationToken: ct);
    }

    public Task<IntegrationHealthSummaryDto?> GetIntegrationHealthAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<IntegrationHealthSummaryDto>("api/integrations/health", ct);

    // --- Employment Policy Engine ---
    public Task<OrganisationPolicyOverviewDto?> GetPolicyOverviewAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<OrganisationPolicyOverviewDto>("api/employment-policies/overview", ct);

    public async Task<IReadOnlyList<PolicyTemplateDto>> GetPolicyTemplatesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<PolicyTemplateDto>>("api/employment-policies/templates", ct) ?? [];

    public async Task<IReadOnlyList<EmploymentPolicyDto>> ListPoliciesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<EmploymentPolicyDto>>("api/employment-policies", ct) ?? [];

    public async Task<EmploymentPolicyDto?> SavePolicyDraftAsync(EmploymentPolicyDto dto, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/employment-policies", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<EmploymentPolicyDto>(cancellationToken: ct);
    }

    public async Task<EmploymentPolicyDto?> ActivatePolicyAsync(int policyId, CancellationToken ct = default)
    {
        var resp = await http.PostAsync($"api/employment-policies/{policyId}/activate", null, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<EmploymentPolicyDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<CorporateSalaryBandDto>> ListSalaryBandsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<CorporateSalaryBandDto>>("api/employment-policies/salary-bands", ct) ?? [];

    public async Task<CorporateSalaryBandDto?> SaveSalaryBandAsync(CorporateSalaryBandDto band, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/employment-policies/salary-bands", band, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<CorporateSalaryBandDto>(cancellationToken: ct);
    }

    // --- Universal Multi-Industry HCM ---
    public async Task<IReadOnlyList<IndustryProfileDescriptor>> GetIndustryCatalogAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IndustryProfileDescriptor>>("api/multi-industry/profiles/catalog", ct) ?? [];

    public Task<OrganisationIndustryProfileDto?> GetCurrentIndustryProfileAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<OrganisationIndustryProfileDto>("api/multi-industry/profiles/current", ct);

    public async Task<OrganisationIndustryProfileDto?> AssignIndustryProfileAsync(OrganisationIndustryProfileDto dto, CancellationToken ct = default)
    {
        var resp = await http.PutAsJsonAsync("api/multi-industry/profiles/current", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<OrganisationIndustryProfileDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<ApprovedPayrollInputDto>> GetApprovedPayrollInputsAsync(bool unconsumedOnly = false, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<ApprovedPayrollInputDto>>($"api/multi-industry/payroll-inputs?unconsumedOnly={unconsumedOnly.ToString().ToLowerInvariant()}", ct) ?? [];

    public async Task<IReadOnlyList<ApprovedPayrollInputDto>> ConsumePayrollInputsAsync(int payrollRunId, CancellationToken ct = default)
    {
        var resp = await http.PostAsync($"api/multi-industry/payroll-inputs/consume/{payrollRunId}", null, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<List<ApprovedPayrollInputDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<IReadOnlyList<ServiceChargePeriodDto>> ListServiceChargesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<ServiceChargePeriodDto>>("api/multi-industry/hospitality/service-charges", ct) ?? [];

    public async Task<ServiceChargePeriodDto?> CreateServiceChargeAsync(ServiceChargePeriodDto dto, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/multi-industry/hospitality/service-charges", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ServiceChargePeriodDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<AccommodationRoomDto>> ListRoomsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<AccommodationRoomDto>>("api/multi-industry/hospitality/rooms", ct) ?? [];

    public async Task<AccommodationRoomDto?> SaveRoomAsync(AccommodationRoomDto dto, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/multi-industry/hospitality/rooms", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<AccommodationRoomDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<AcademicWorkloadAssignmentDto>> ListAcademicWorkloadsAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<AcademicWorkloadAssignmentDto>>("api/multi-industry/academic/workloads", ct) ?? [];

    public async Task<AcademicWorkloadAssignmentDto?> RecordAcademicWorkloadAsync(AcademicWorkloadAssignmentDto dto, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/multi-industry/academic/workloads", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<AcademicWorkloadAssignmentDto>(cancellationToken: ct);
    }

    public async Task<ApprovedPayrollInputDto?> ApproveAcademicWorkloadAsync(int assignmentId, CancellationToken ct = default)
    {
        var resp = await http.PostAsync($"api/multi-industry/academic/workloads/{assignmentId}/approve", null, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ApprovedPayrollInputDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<ExpatriateRecordDto>> GetExpiringPermitsAsync(int withinDays = 60, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<ExpatriateRecordDto>>($"api/multi-industry/expatriates/expiring?withinDays={withinDays}", ct) ?? [];

    public async Task<ExpatriateRecordDto?> SaveExpatriateAsync(ExpatriateRecordDto dto, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/multi-industry/expatriates", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ExpatriateRecordDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<VolunteerRecordDto>> ListVolunteersAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<VolunteerRecordDto>>("api/multi-industry/ngo/volunteers", ct) ?? [];

    public async Task<VolunteerRecordDto?> RegisterVolunteerAsync(VolunteerRecordDto dto, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("api/multi-industry/ngo/volunteers", dto, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<VolunteerRecordDto>(cancellationToken: ct);
    }
}
