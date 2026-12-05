using HRM.Integrations.Contracts;
using HRM.Integrations.Infrastructure;
using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers.Integrations;

/// <summary>
/// Enterprise Integration Hub & SAP Integration REST API.
/// Enforces server-resolved organisation isolation, permissions, separation of duties,
/// and never returns plain-text secret values.
/// </summary>
[ApiController]
[Route("api/integrations")]
[Authorize]
public sealed class IntegrationsController : ControllerBase
{
    private readonly IIntegrationProviderResolver _providerResolver;
    private readonly IntegrationHubService _hub;
    private readonly IIntegrationQueueService _queue;
    private readonly IUserAccessService _userAccess;

    public IntegrationsController(
        IIntegrationProviderResolver providerResolver,
        IntegrationHubService hub,
        IIntegrationQueueService queue,
        IUserAccessService userAccess)
    {
        _providerResolver = providerResolver;
        _hub = hub;
        _queue = queue;
        _userAccess = userAccess;
    }

    private async Task<(int OrgId, int UserId, bool IsAdmin)> RequireOrganisationContextAsync()
    {
        var actor = await _userAccess.RequireContextAsync();
        var orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.BusinessEntityId;
        var isAdmin = actor.IsSuperAdministrator || await _userAccess.HasPermissionAsync("Admin");
        return (orgId, actor.UserId, isAdmin);
    }

    [HttpGet("providers")]
    public ActionResult<IReadOnlyList<IntegrationProviderDescriptor>> GetProviders()
        => Ok(_providerResolver.ListProviders());

    [HttpGet("connections")]
    public async Task<ActionResult<IReadOnlyList<IntegrationConnectionDto>>> GetConnections()
    {
        var (orgId, _, _) = await RequireOrganisationContextAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_hub.ListConnections(orgId));
    }

    [HttpPost("connections")]
    public async Task<ActionResult<IntegrationConnectionDto>> CreateConnection(
        [FromBody] IntegrationConnectionDto dto,
        [FromHeader(Name = "X-Integration-Secret")] string? secretValue,
        CancellationToken cancellationToken)
    {
        var (orgId, userId, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        var saved = await _hub.SaveConnectionAsync(orgId, dto, secretValue, userId, cancellationToken);
        return Ok(saved);
    }

    [HttpPost("connections/{id:int}/test")]
    public async Task<ActionResult<IntegrationConnectionResult>> TestConnection(int id, CancellationToken cancellationToken)
    {
        var (orgId, userId, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Ok(await _hub.TestConnectionAsync(orgId, id, userId, cancellationToken));
    }

    [HttpGet("definitions")]
    public async Task<ActionResult<IReadOnlyList<IntegrationDefinitionDto>>> GetDefinitions()
    {
        var (orgId, _, _) = await RequireOrganisationContextAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_hub.ListDefinitions(orgId));
    }

    [HttpPost("definitions")]
    public async Task<ActionResult<IntegrationDefinitionDto>> SaveDefinition([FromBody] IntegrationDefinitionDto dto)
    {
        var (orgId, _, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Ok(_hub.SaveDefinition(orgId, dto));
    }

    [HttpGet("mappings")]
    public async Task<ActionResult<IReadOnlyList<IntegrationMappingDto>>> GetMappings()
    {
        var (orgId, _, _) = await RequireOrganisationContextAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_hub.ListMappings(orgId));
    }

    [HttpPost("mappings")]
    public async Task<ActionResult<IntegrationMappingDto>> SaveMapping([FromBody] IntegrationMappingDto dto)
    {
        var (orgId, _, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Ok(_hub.SaveMapping(orgId, dto));
    }

    [HttpGet("jobs")]
    public async Task<ActionResult<IReadOnlyList<IntegrationJobDto>>> GetJobs(CancellationToken cancellationToken)
    {
        var (orgId, _, _) = await RequireOrganisationContextAsync();
        if (orgId <= 0) return Forbid();
        return Ok(await _queue.ListJobsAsync(orgId, cancellationToken));
    }

    [HttpGet("jobs/{id:int}")]
    public async Task<ActionResult<IntegrationJobDto>> GetJob(int id, CancellationToken cancellationToken)
    {
        var (orgId, _, _) = await RequireOrganisationContextAsync();
        if (orgId <= 0) return Forbid();
        var job = await _queue.GetJobAsync(orgId, id, cancellationToken);
        return job is null ? NotFound() : Ok(job);
    }

    [HttpPost("jobs/{id:int}/cancel")]
    public async Task<IActionResult> CancelJob(int id, CancellationToken cancellationToken)
    {
        var (orgId, _, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return await _queue.CancelJobAsync(orgId, id, cancellationToken) ? Ok() : NotFound();
    }

    [HttpPost("payroll/{payrollRunId:int}/preview")]
    public async Task<ActionResult<PayrollIntegrationBatchDto>> PreviewPayroll(
        int payrollRunId,
        [FromBody] PayrollJournalPreviewRequest request,
        CancellationToken cancellationToken)
    {
        var (orgId, userId, _) = await RequireOrganisationContextAsync();
        if (orgId <= 0) return Forbid();
        request.OrganisationId = orgId;
        request.PayrollRunId = payrollRunId;
        return Ok(await _hub.PreviewJournalAsync(request, userId, cancellationToken));
    }

    [HttpPost("payroll/{payrollRunId:int}/prepare")]
    public async Task<ActionResult<PayrollIntegrationBatchDto>> PreparePayroll(
        int payrollRunId,
        [FromBody] PayrollJournalPreviewRequest request,
        CancellationToken cancellationToken)
    {
        var (orgId, userId, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        request.OrganisationId = orgId;
        request.PayrollRunId = payrollRunId;
        return Ok(await _hub.PrepareBatchAsync(request, userId, cancellationToken));
    }

    [HttpPost("payroll/batches/{id:int}/approve")]
    public async Task<ActionResult<PayrollIntegrationBatchDto>> ApproveBatch(int id, CancellationToken cancellationToken)
    {
        var (orgId, userId, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Ok(await _hub.ApproveBatchAsync(orgId, id, userId, cancellationToken));
    }

    [HttpPost("payroll/batches/{id:int}/submit")]
    public async Task<ActionResult<PayrollIntegrationBatchDto>> SubmitBatch(int id, CancellationToken cancellationToken)
    {
        var (orgId, userId, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Accepted(await _hub.SubmitBatchAsync(orgId, id, userId, cancellationToken));
    }

    [HttpPost("payroll/batches/{id:int}/verify")]
    public async Task<ActionResult<PayrollIntegrationBatchDto>> VerifyBatch(int id, CancellationToken cancellationToken)
    {
        var (orgId, userId, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Ok(await _hub.VerifyBatchAsync(orgId, id, userId, cancellationToken));
    }

    [HttpPost("payroll/batches/{id:int}/reconcile")]
    public async Task<ActionResult<IntegrationReconciliationDto>> ReconcileBatch(int id, CancellationToken cancellationToken)
    {
        var (orgId, userId, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Ok(await _hub.ReconcileBatchAsync(orgId, id, userId, cancellationToken));
    }

    [HttpPost("payroll/batches/{id:int}/request-reversal")]
    public async Task<ActionResult<PayrollIntegrationBatchDto>> RequestReversal(
        int id,
        [FromQuery] string reason,
        CancellationToken cancellationToken)
    {
        var (orgId, userId, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Ok(await _hub.RequestReversalAsync(orgId, id, reason, userId, cancellationToken));
    }

    [HttpGet("reconciliation")]
    public async Task<ActionResult<IReadOnlyList<IntegrationReconciliationDto>>> GetReconciliations()
    {
        var (orgId, _, _) = await RequireOrganisationContextAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_hub.ListReconciliations(orgId));
    }

    [HttpGet("conflicts")]
    public async Task<ActionResult<IReadOnlyList<IntegrationConflictDto>>> GetConflicts()
    {
        var (orgId, _, _) = await RequireOrganisationContextAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_hub.ListConflicts(orgId));
    }

    [HttpGet("health")]
    public async Task<ActionResult<IntegrationHealthSummaryDto>> GetHealth(CancellationToken cancellationToken)
    {
        var (orgId, _, isAdmin) = await RequireOrganisationContextAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        return Ok(await _hub.GetHealthSummaryAsync(orgId, cancellationToken));
    }
}
