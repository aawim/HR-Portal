using HRM.Application.Interfaces.SaaS;
using HRM.Core.DTOs.SaaS;
using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers.SaaS;

/// <summary>
/// PeopleAxis commercial SaaS API endpoints.
/// Resolves tenant context strictly from authenticated server-side claims/user context,
/// never trusting a client-submitted tenant identifier for cross-tenant operations.
/// </summary>
[ApiController]
[Route("api/saas")]
public sealed class PeopleAxisSaaSController : ControllerBase
{
    private readonly IBrandingService _brandingService;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IFeatureEntitlementService _entitlementService;
    private readonly ITenantOnboardingService _onboardingService;
    private readonly IPlatformAdminService _platformAdminService;
    private readonly IPaymentGateway _paymentGateway;
    private readonly ICommercialAuthProviderRegistry _authProviderRegistry;
    private readonly IUserAccessService _userAccessService;
    private readonly HRM.Api.Services.Persistence.EnterprisePlatformSqlStore _sqlStore;

    public PeopleAxisSaaSController(
        IBrandingService brandingService,
        ISubscriptionService subscriptionService,
        IFeatureEntitlementService entitlementService,
        ITenantOnboardingService onboardingService,
        IPlatformAdminService platformAdminService,
        IPaymentGateway paymentGateway,
        ICommercialAuthProviderRegistry authProviderRegistry,
        IUserAccessService userAccessService,
        HRM.Api.Services.Persistence.EnterprisePlatformSqlStore sqlStore)
    {
        _brandingService = brandingService;
        _subscriptionService = subscriptionService;
        _entitlementService = entitlementService;
        _onboardingService = onboardingService;
        _platformAdminService = platformAdminService;
        _paymentGateway = paymentGateway;
        _authProviderRegistry = authProviderRegistry;
        _userAccessService = userAccessService;
        _sqlStore = sqlStore;
    }

    [HttpGet("branding")]
    [AllowAnonymous]
    public async Task<ActionResult<EffectiveBrandingDto>> GetBranding(CancellationToken cancellationToken)
    {
        int? resolvedTenantId = null;
        int? resolvedOrgId = null;

        if (User.Identity?.IsAuthenticated == true)
        {
            var actor = await _userAccessService.GetContextAsync();
            var orgId = actor?.Organisation?.OrganisationBusinessEntityId ?? actor?.BusinessEntityId ?? 0;
            if (orgId > 0)
            {
                resolvedTenantId = orgId;
                resolvedOrgId = orgId;
            }
        }

        var branding = await _brandingService.ResolveForTenantAsync(resolvedTenantId, resolvedOrgId, cancellationToken);
        return Ok(branding);
    }

    [HttpPut("branding")]
    [Authorize]
    public async Task<ActionResult<EffectiveBrandingDto>> SaveTenantBranding(
        [FromBody] TenantBrandingOptions options,
        CancellationToken cancellationToken)
    {
        var actor = await _userAccessService.RequireContextAsync();
        var orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.BusinessEntityId;
        if (orgId <= 0)
            return Forbid();

        var isAdmin = actor.IsSuperAdministrator || await _userAccessService.HasPermissionAsync("Admin");
        if (!isAdmin)
            return Forbid();

        // Always bind to the server-resolved tenant/organisation ID, ignoring any client-supplied TenantId.
        var saved = await _brandingService.SaveTenantBrandingAsync(orgId, options, actor.UserId, cancellationToken);
        return Ok(saved);
    }

    [HttpGet("plans")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<SubscriptionPlanDto>>> GetPlans(CancellationToken cancellationToken)
    {
        return Ok(await _subscriptionService.GetPlansAsync(includeInactive: false, cancellationToken));
    }

    [HttpGet("auth/providers")]
    [AllowAnonymous]
    public ActionResult<IReadOnlyList<AuthProviderDescriptor>> GetAuthProviders()
    {
        return Ok(_authProviderRegistry.GetProviders());
    }

    [HttpGet("entitlements")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyDictionary<string, FeatureEntitlementResult>>> GetMyEntitlements(
        CancellationToken cancellationToken)
    {
        var actor = await _userAccessService.RequireContextAsync();
        var orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.BusinessEntityId;
        if (orgId <= 0)
            return Ok(new Dictionary<string, FeatureEntitlementResult>());

        var results = await _entitlementService.EvaluateAllAsync(
            orgId,
            _ => true,
            cancellationToken);
        return Ok(results);
    }

    [HttpPost("onboarding/start")]
    [AllowAnonymous]
    public async Task<ActionResult<TenantOnboardingSessionDto>> StartOnboarding(
        [FromQuery] Guid? sessionId,
        [FromQuery] string? email,
        CancellationToken cancellationToken)
    {
        var session = await _onboardingService.StartOrResumeAsync(sessionId, email, cancellationToken);
        return Ok(session);
    }

    [HttpPut("onboarding/step")]
    [AllowAnonymous]
    public async Task<ActionResult<TenantOnboardingSessionDto>> SaveOnboardingStep(
        [FromBody] TenantOnboardingSessionDto session,
        CancellationToken cancellationToken)
    {
        var saved = await _onboardingService.SaveStepAsync(session, cancellationToken);
        return Ok(saved);
    }

    [HttpPost("onboarding/{sessionId:guid}/activate")]
    [Authorize]
    public async Task<ActionResult<TenantOnboardingSessionDto>> ActivateOnboarding(
        Guid sessionId,
        [FromQuery] bool manualApproval = false,
        CancellationToken cancellationToken = default)
    {
        var actor = await _userAccessService.RequireContextAsync();
        var allowApproval = manualApproval && actor.IsSuperAdministrator;
        var activated = await _onboardingService.ActivateTenantAsync(sessionId, allowApproval, actor.UserId, cancellationToken);
        return Ok(activated);
    }

    // -------------------------------------------------------------------------
    // Platform Administration Portal Endpoints (SuperAdmin Only)
    // -------------------------------------------------------------------------
    [HttpGet("platform/metrics")]
    [Authorize]
    public async Task<ActionResult<PlatformDashboardMetricsDto>> GetPlatformMetrics(CancellationToken cancellationToken)
    {
        var actor = await _userAccessService.RequireContextAsync();
        if (!actor.IsSuperAdministrator) return Forbid();
        return Ok(await _platformAdminService.GetDashboardMetricsAsync(cancellationToken));
    }

    [HttpGet("platform/tenants")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<TenantDto>>> ListTenants(CancellationToken cancellationToken)
    {
        var actor = await _userAccessService.RequireContextAsync();
        if (!actor.IsSuperAdministrator) return Forbid();
        return Ok(await _platformAdminService.ListTenantsAsync(cancellationToken));
    }

    [HttpPut("platform/plans")]
    [Authorize]
    public async Task<ActionResult<SubscriptionPlanDto>> SavePlan(
        [FromBody] SubscriptionPlanDto plan,
        CancellationToken cancellationToken)
    {
        var actor = await _userAccessService.RequireContextAsync();
        if (!actor.IsSuperAdministrator) return Forbid();
        return Ok(await _subscriptionService.SavePlanAsync(plan, actor.UserId, cancellationToken));
    }

    [HttpGet("platform/invoices")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<InvoiceDto>>> ListInvoices(
        [FromQuery] int? tenantId,
        CancellationToken cancellationToken)
    {
        var actor = await _userAccessService.RequireContextAsync();
        if (!actor.IsSuperAdministrator) return Forbid();
        return Ok(await _platformAdminService.ListInvoicesAsync(tenantId, cancellationToken));
    }

    [HttpPost("platform/invoices")]
    [Authorize]
    public async Task<ActionResult<InvoiceDto>> CreateInvoice(
        [FromQuery] int tenantId,
        [FromQuery] decimal amount,
        [FromQuery] string currencyCode = "USD",
        [FromQuery] int dueDays = 14,
        CancellationToken cancellationToken = default)
    {
        var actor = await _userAccessService.RequireContextAsync();
        if (!actor.IsSuperAdministrator) return Forbid();
        var inv = await _platformAdminService.CreateManualInvoiceAsync(tenantId, amount, currencyCode, dueDays, actor.UserId, cancellationToken);
        await _sqlStore.TryPersistInvoiceAsync(inv, cancellationToken);
        return Ok(inv);
    }

    [HttpPost("platform/invoices/{invoiceId:int}/mark-paid")]
    [Authorize]
    public async Task<ActionResult<InvoiceDto>> MarkInvoicePaid(
        int invoiceId,
        [FromQuery] string bankTransferReference,
        CancellationToken cancellationToken = default)
    {
        var actor = await _userAccessService.RequireContextAsync();
        if (!actor.IsSuperAdministrator) return Forbid();
        return Ok(await _platformAdminService.MarkInvoicePaidAsync(invoiceId, bankTransferReference, actor.UserId, cancellationToken));
    }

    [HttpPost("billing/checkout")]
    [Authorize]
    public async Task<ActionResult<CheckoutSessionResult>> CreateCheckoutSession(
        [FromBody] CheckoutSessionRequest request,
        CancellationToken cancellationToken)
    {
        var actor = await _userAccessService.RequireContextAsync();
        var orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.BusinessEntityId;
        if (orgId <= 0 && !actor.IsSuperAdministrator) return Forbid();
        if (!actor.IsSuperAdministrator) request.TenantId = orgId;
        return Ok(await _paymentGateway.CreateCheckoutSessionAsync(request, cancellationToken));
    }

    [HttpGet("platform/support-grants")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<PlatformSupportAccessGrantDto>>> ListSupportGrants(
        [FromQuery] int? tenantId,
        CancellationToken cancellationToken)
    {
        var actor = await _userAccessService.RequireContextAsync();
        if (!actor.IsSuperAdministrator) return Forbid();
        return Ok(await _platformAdminService.ListSupportAccessGrantsAsync(tenantId, cancellationToken));
    }
}
