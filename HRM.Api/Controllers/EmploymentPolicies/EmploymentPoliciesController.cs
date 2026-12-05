using HRM.Application.Interfaces.EmploymentPolicies;
using HRM.Core.DTOs.EmploymentPolicies;
using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers.EmploymentPolicies;

/// <summary>
/// Enterprise Commercial Employment & SOE Policy Framework API.
/// Enforces server-side organisation isolation; rejects any cross-organisation access attempts.
/// </summary>
[ApiController]
[Route("api/employment-policies")]
[Authorize]
public sealed class EmploymentPoliciesController : ControllerBase
{
    private readonly IEmploymentPolicyService _policyService;
    private readonly IEmploymentPolicyResolver _policyResolver;
    private readonly IEmploymentPolicySimulationService _simulationService;
    private readonly IStatutoryComplianceService _complianceService;
    private readonly ICommercialEmploymentService _commercialService;
    private readonly IUserAccessService _userAccess;
    private readonly HRM.Api.Services.Persistence.EnterprisePlatformSqlStore _sqlStore;

    public EmploymentPoliciesController(
        IEmploymentPolicyService policyService,
        IEmploymentPolicyResolver policyResolver,
        IEmploymentPolicySimulationService simulationService,
        IStatutoryComplianceService complianceService,
        ICommercialEmploymentService commercialService,
        IUserAccessService userAccess,
        HRM.Api.Services.Persistence.EnterprisePlatformSqlStore sqlStore)
    {
        _policyService = policyService;
        _policyResolver = policyResolver;
        _simulationService = simulationService;
        _complianceService = complianceService;
        _commercialService = commercialService;
        _userAccess = userAccess;
        _sqlStore = sqlStore;
    }

    private async Task<(int OrgId, int UserId, bool IsAdmin)> RequireOrgContextAsync()
    {
        var actor = await _userAccess.RequireContextAsync();
        var orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.BusinessEntityId;
        var isAdmin = actor.IsSuperAdministrator || await _userAccess.HasPermissionAsync("Admin");
        return (orgId, actor.UserId, isAdmin);
    }

    [HttpGet("overview")]
    public async Task<ActionResult<OrganisationPolicyOverviewDto>> GetOverview(CancellationToken cancellationToken)
    {
        var (orgId, _, _) = await RequireOrgContextAsync();
        if (orgId <= 0) return Forbid();
        var overview = await _policyService.GetOverviewAsync(orgId, cancellationToken);
        overview.ActiveSalaryBandsCount = _commercialService.ListSalaryBands(orgId).Count;
        overview.ActiveContractsCount = _commercialService.ListContracts(orgId).Count;
        overview.ActiveIncentiveSchemesCount = _commercialService.ListIncentiveSchemes(orgId).Count;
        return Ok(overview);
    }

    [HttpGet("templates")]
    public ActionResult<IReadOnlyList<PolicyTemplateDto>> GetTemplates()
        => Ok(_policyService.GetStarterTemplates());

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmploymentPolicyDto>>> ListPolicies(
        [FromQuery] EmploymentPolicyType? policyType,
        CancellationToken cancellationToken)
    {
        var (orgId, _, _) = await RequireOrgContextAsync();
        if (orgId <= 0) return Forbid();
        return Ok(await _policyService.ListPoliciesAsync(orgId, policyType, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<EmploymentPolicyDto>> SaveDraft(
        [FromBody] EmploymentPolicyDto dto,
        CancellationToken cancellationToken)
    {
        var (orgId, userId, isAdmin) = await RequireOrgContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        var saved = await _policyService.CreateOrUpdateDraftAsync(orgId, dto, userId, cancellationToken);
        await _sqlStore.TryPersistEmploymentPolicyAsync(saved, userId, cancellationToken);
        return Ok(saved);
    }

    [HttpPost("{policyId:int}/activate")]
    public async Task<ActionResult<EmploymentPolicyDto>> ActivatePolicy(int policyId, CancellationToken cancellationToken)
    {
        var (orgId, userId, isAdmin) = await RequireOrgContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Ok(await _policyService.ActivatePolicyAsync(orgId, policyId, userId, cancellationToken));
    }

    [HttpPost("resolve")]
    public async Task<ActionResult<ResolvedEmploymentPolicyDto>> ResolvePolicy(
        [FromBody] EmploymentPolicyContext context,
        CancellationToken cancellationToken)
    {
        var (orgId, _, _) = await RequireOrgContextAsync();
        if (orgId <= 0) return Forbid();
        // Enforce strict organisation boundary; never allow resolving another organisation's policies.
        if (context.OrganisationId > 0 && context.OrganisationId != orgId) return Forbid();
        context.OrganisationId = orgId;
        return Ok(await _policyResolver.ResolveAsync(context, cancellationToken));
    }

    [HttpPost("simulate")]
    public async Task<ActionResult<ResolvedEmploymentPolicyDto>> SimulatePolicy(
        [FromBody] EmploymentPolicyContext context,
        CancellationToken cancellationToken)
    {
        var (orgId, _, _) = await RequireOrgContextAsync();
        if (orgId <= 0) return Forbid();
        context.OrganisationId = orgId;
        return Ok(await _simulationService.SimulateAsync(context, null, cancellationToken));
    }

    [HttpGet("salary-bands")]
    public async Task<ActionResult<IReadOnlyList<CorporateSalaryBandDto>>> ListSalaryBands()
    {
        var (orgId, _, _) = await RequireOrgContextAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_commercialService.ListSalaryBands(orgId));
    }

    [HttpPost("salary-bands")]
    public async Task<ActionResult<CorporateSalaryBandDto>> SaveSalaryBand([FromBody] CorporateSalaryBandDto band, CancellationToken ct)
    {
        var (orgId, _, isAdmin) = await RequireOrgContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        var saved = _commercialService.SaveSalaryBand(orgId, band);
        await _sqlStore.TryPersistSalaryBandAsync(saved, ct);
        return Ok(saved);
    }

    [HttpGet("contracts")]
    public async Task<ActionResult<IReadOnlyList<EmploymentContractDto>>> ListContracts()
    {
        var (orgId, _, _) = await RequireOrgContextAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_commercialService.ListContracts(orgId));
    }

    [HttpGet("incentives/schemes")]
    public async Task<ActionResult<IReadOnlyList<IncentiveSchemeDto>>> ListIncentiveSchemes()
    {
        var (orgId, _, _) = await RequireOrgContextAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_commercialService.ListIncentiveSchemes(orgId));
    }

    [HttpPost("incentives/schemes")]
    public async Task<ActionResult<IncentiveSchemeDto>> SaveIncentiveScheme([FromBody] IncentiveSchemeDto scheme)
    {
        var (orgId, _, isAdmin) = await RequireOrgContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Ok(_commercialService.SaveIncentiveScheme(orgId, scheme));
    }

    [HttpGet("compliance/rules")]
    public async Task<ActionResult<IReadOnlyList<JurisdictionComplianceRuleDto>>> GetComplianceRules(
        [FromQuery] string jurisdictionCode = "MV",
        CancellationToken cancellationToken = default)
        => Ok(await _complianceService.GetRulesAsync(jurisdictionCode, cancellationToken: cancellationToken));
}
