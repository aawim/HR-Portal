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

    public Task<IntegrationHealthSummaryDto?> GetIntegrationHealthAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<IntegrationHealthSummaryDto>("api/integrations/health", ct);

    public async Task<PayrollIntegrationBatchDto?> PreviewPayrollSapJournalAsync(int payrollRunId, PayrollJournalPreviewRequest request, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync($"api/integrations/payroll/{payrollRunId}/preview", request, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<PayrollIntegrationBatchDto>(cancellationToken: ct);
    }

    // --- Employment Policy Engine ---
    public Task<OrganisationPolicyOverviewDto?> GetPolicyOverviewAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<OrganisationPolicyOverviewDto>("api/employment-policies/overview", ct);

    public async Task<IReadOnlyList<PolicyTemplateDto>> GetPolicyTemplatesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<PolicyTemplateDto>>("api/employment-policies/templates", ct) ?? [];

    // --- Universal Multi-Industry HCM ---
    public async Task<IReadOnlyList<IndustryProfileDescriptor>> GetIndustryCatalogAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<IndustryProfileDescriptor>>("api/multi-industry/profiles/catalog", ct) ?? [];

    public Task<OrganisationIndustryProfileDto?> GetCurrentIndustryProfileAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<OrganisationIndustryProfileDto>("api/multi-industry/profiles/current", ct);

    public async Task<IReadOnlyList<ApprovedPayrollInputDto>> GetApprovedPayrollInputsAsync(bool unconsumedOnly = false, CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<ApprovedPayrollInputDto>>($"api/multi-industry/payroll-inputs?unconsumedOnly={unconsumedOnly.ToString().ToLowerInvariant()}", ct) ?? [];
}
