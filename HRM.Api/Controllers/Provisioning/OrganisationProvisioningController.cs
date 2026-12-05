using HRM.OrganisationProvisioning.Contracts;
using HRM.OrganisationProvisioning.Contracts.Interfaces;
using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using HRM.Models;
using HRM.OrganisationProvisioning.Provisioning;

namespace HRM.Api.Controllers.Provisioning;

[ApiController]
[Route("api/provisioning")]
[Authorize]
public sealed class OrganisationProvisioningController : ControllerBase, IAsyncActionFilter
{
    private readonly IOrganisationProvisioningService _provisioning;
    private readonly IUserAccessService _userAccess;
    private readonly IDbContextFactory<HrmTeContext>? _onboardingFactory;
    private readonly ProvisioningDataStore? _packStore;
    private long? _snapshotOrganisationId;

    public OrganisationProvisioningController(
        IOrganisationProvisioningService provisioning,
        IUserAccessService userAccess,
        IDbContextFactory<HrmTeContext>? onboardingFactory = null,
        ProvisioningDataStore? packStore = null)
    {
        _provisioning = provisioning;
        _userAccess = userAccess;
        _onboardingFactory = onboardingFactory;
        _packStore = packStore;
    }

    [NonAction]
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var result = await next();
        if (result.Exception is null && _snapshotOrganisationId is long org && _onboardingFactory is not null && _packStore is not null)
            await HRM.Services.TenantOnboardingPackSnapshots.SaveAsync(_onboardingFactory, _packStore, org, context.HttpContext.RequestAborted);
    }

    private async Task<(long UserId, long OrgId, bool IsSuperAdmin)> RequireActorAsync()
    {
        var actor = await _userAccess.RequireContextAsync();
        var userId = actor.UserId > 0 ? actor.UserId : 1;
        var orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.BusinessEntityId;
        if (orgId <= 0) orgId = 1;
        if (!actor.IsSuperAdministrator && !await _userAccess.HasPermissionAsync("Admin") && !await _userAccess.HasPermissionAsync("Organisation.TemplateCentre.Manage"))
            throw new UnauthorizedAccessException("Organisation template administration permission is required.");
        if (_onboardingFactory is not null && _packStore is not null)
        {
            await HRM.Services.TenantOnboardingPackSnapshots.RestoreAsync(_onboardingFactory, _packStore, orgId, HttpContext.RequestAborted);
            _snapshotOrganisationId = orgId;
        }
        return (userId, orgId, actor.IsSuperAdministrator);
    }

    // --- Platform Catalogue & Governance ---
    [HttpGet("platform/dashboard")]
    public async Task<ActionResult<PlatformProvisioningDashboardDto>> GetPlatformDashboard()
    {
        var (_, _, isSuper) = await RequireActorAsync();
        if (!isSuper) return Forbid();
        return Ok(_provisioning.GetPlatformDashboard());
    }

    [HttpGet("industries")]
    public ActionResult<IReadOnlyList<IndustryDto>> ListIndustries() => Ok(_provisioning.ListIndustries());

    [HttpPost("platform/industries")]
    public async Task<ActionResult<IndustryDto>> UpsertIndustry([FromBody] IndustryDto industry)
    {
        var (userId, _, isSuper) = await RequireActorAsync();
        if (!isSuper) return Forbid();
        return Ok(_provisioning.UpsertIndustry(userId, industry));
    }

    [HttpGet("operating-models")]
    public ActionResult<IReadOnlyList<OperatingModelDto>> ListOperatingModels() => Ok(_provisioning.ListOperatingModels());

    [HttpGet("templates/global")]
    public ActionResult<IReadOnlyList<GlobalTemplateDto>> ListGlobalTemplates([FromQuery] TemplateCategory? category = null, [FromQuery] string? industryCode = null, [FromQuery] string? search = null)
        => Ok(_provisioning.ListGlobalTemplates(category, industryCode, search));

    [HttpPost("platform/templates/{globalTemplateId:long}/versions")]
    public async Task<ActionResult<GlobalTemplateVersionDto>> CreateDraftVersion(long globalTemplateId, [FromBody] CreateDraftVersionRequest request)
    {
        var (userId, _, isSuper) = await RequireActorAsync();
        if (!isSuper) return Forbid();
        return Ok(_provisioning.CreateNewGlobalTemplateDraftVersion(userId, globalTemplateId, request.Settings, request.ReleaseNotes));
    }

    [HttpPost("platform/templates/{globalTemplateId:long}/versions/{versionNumber:int}/publish")]
    public async Task<ActionResult<GlobalTemplateVersionDto>> PublishTemplateVersion(long globalTemplateId, int versionNumber)
    {
        var (userId, _, isSuper) = await RequireActorAsync();
        if (!isSuper) return Forbid();
        return Ok(_provisioning.PublishGlobalTemplateVersion(userId, globalTemplateId, versionNumber));
    }

    [HttpGet("solution-packs")]
    public ActionResult<IReadOnlyList<SolutionPackDto>> ListSolutionPacks([FromQuery] string? industryCode = null)
        => Ok(_provisioning.ListSolutionPacks(industryCode));

    [HttpPost("platform/solution-packs/{packId:long}/validate")]
    public async Task<ActionResult<ProvisioningValidationResult>> ValidatePack(long packId)
    {
        var (_, _, isSuper) = await RequireActorAsync();
        if (!isSuper) return Forbid();
        return Ok(_provisioning.ValidateSolutionPack(packId));
    }

    // --- Organisation Provisioning Engine ---
    [HttpPost("organisation/preview")]
    public async Task<ActionResult<ProvisioningPreviewResult>> PreviewProvisioning([FromBody] ProvisioningContext context, CancellationToken ct)
    {
        var (userId, orgId, _) = await RequireActorAsync();
        context.OrganisationId = orgId;
        context.ActorUserId = userId;
        return Ok(await _provisioning.PreviewProvisioningAsync(context, ct));
    }

    [HttpPost("organisation/execute")]
    public async Task<ActionResult<ProvisioningJobDto>> ExecuteProvisioning([FromBody] ProvisioningContext context, CancellationToken ct)
    {
        var (userId, orgId, _) = await RequireActorAsync();
        context.OrganisationId = orgId;
        context.ActorUserId = userId;
        return Ok(await _provisioning.ExecuteProvisioningAsync(context, ct));
    }

    [HttpGet("organisation/jobs")]
    public async Task<ActionResult<IReadOnlyList<ProvisioningJobDto>>> ListOrgJobs()
    {
        var (_, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.ListProvisioningJobs(orgId));
    }

    [HttpPost("organisation/jobs/{jobId:long}/rollback")]
    public async Task<ActionResult<ProvisioningRollbackResult>> RollbackJob(long jobId, CancellationToken ct)
    {
        var (userId, orgId, _) = await RequireActorAsync();
        return Ok(await _provisioning.RollbackProvisioningJobAsync(userId, orgId, jobId, ct));
    }

    // --- Organisation Template Centre ---
    [HttpGet("organisation/dashboard")]
    public async Task<ActionResult<TemplateCentreDashboardDto>> GetTemplateCentreDashboard()
    {
        var (_, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.GetTemplateCentreDashboard(orgId));
    }

    [HttpGet("organisation/templates")]
    public async Task<ActionResult<IReadOnlyList<OrganisationTemplateDto>>> ListOrgTemplates([FromQuery] TemplateCategory? category = null)
    {
        var (_, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.ListOrganisationTemplates(orgId, category));
    }

    [HttpPost("organisation/templates/import")]
    public async Task<ActionResult<OrganisationTemplateDto>> ImportTemplate([FromBody] ImportTemplateRequest request)
    {
        var (userId, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.ImportGlobalTemplate(userId, orgId, request.GlobalTemplateCode, request.CustomLocalName, request.CustomSettings));
    }

    [HttpPut("organisation/templates/{localTemplateId:long}")]
    public async Task<ActionResult<OrganisationTemplateDto>> CustomiseTemplate(long localTemplateId, [FromBody] CustomiseTemplateRequest request)
    {
        var (userId, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.CustomiseOrganisationTemplate(userId, orgId, localTemplateId, request.NewName, request.Settings));
    }

    [HttpGet("organisation/templates/{localTemplateId:long}/compare")]
    public async Task<ActionResult<ThreeWayComparisonDto>> CompareTemplate(long localTemplateId)
    {
        var (_, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.CompareTemplateWithLatestGlobal(orgId, localTemplateId));
    }

    [HttpPost("organisation/templates/{localTemplateId:long}/upgrade")]
    public async Task<ActionResult<OrganisationTemplateDto>> UpgradeTemplate(long localTemplateId, [FromBody] List<string> keysToAdopt)
    {
        var (userId, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.ApplySelectiveUpgrade(userId, orgId, localTemplateId, keysToAdopt));
    }

    // --- Rotations, Default Assignment Policies & Onboarding Drafts ---
    [HttpGet("organisation/rotations")]
    public async Task<ActionResult<IReadOnlyList<RotationTemplateDto>>> ListRotations()
    {
        var (_, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.ListRotationTemplates(orgId));
    }

    [HttpPost("organisation/rotations")]
    public async Task<ActionResult<RotationTemplateDto>> SaveRotation([FromBody] RotationTemplateDto rotation)
    {
        var (userId, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.SaveRotationTemplate(userId, orgId, rotation));
    }

    [HttpGet("organisation/assignment-policies")]
    public async Task<ActionResult<IReadOnlyList<DefaultAssignmentPolicyDto>>> ListAssignmentPolicies()
    {
        var (_, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.ListAssignmentPolicies(orgId));
    }

    [HttpPost("organisation/assignment-policies")]
    public async Task<ActionResult<DefaultAssignmentPolicyDto>> SaveAssignmentPolicy([FromBody] DefaultAssignmentPolicyDto policy)
    {
        var (userId, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.SaveAssignmentPolicy(userId, orgId, policy));
    }

    [HttpPost("organisation/assignment-policies/simulate")]
    public async Task<ActionResult<IReadOnlyList<PolicySimulationResultDto>>> SimulatePolicies([FromBody] List<PolicySimulationEmployeeDto> employees)
    {
        var (_, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.SimulateAssignmentPolicies(orgId, employees));
    }

    [HttpGet("organisation/onboarding-draft")]
    public async Task<ActionResult<OnboardingDraftDto>> GetOnboardingDraft()
    {
        var (_, orgId, _) = await RequireActorAsync();
        return Ok(_provisioning.GetOrCreateOnboardingDraft(orgId));
    }

    [HttpPut("organisation/onboarding-draft")]
    public async Task<ActionResult<OnboardingDraftDto>> SaveOnboardingDraft([FromBody] OnboardingDraftDto draft)
    {
        var (_, orgId, _) = await RequireActorAsync();
        draft.OrganisationId = orgId;
        return Ok(_provisioning.SaveOnboardingDraft(draft));
    }

    public sealed record CreateDraftVersionRequest(Dictionary<string, string> Settings, string ReleaseNotes);
    public sealed record ImportTemplateRequest(string GlobalTemplateCode, string? CustomLocalName = null, Dictionary<string, string>? CustomSettings = null);
    public sealed record CustomiseTemplateRequest(string NewName, Dictionary<string, string> Settings);
}
