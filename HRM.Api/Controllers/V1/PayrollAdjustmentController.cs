using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HRM.Api.Infrastructure;
using HRM.Application.Contracts.Pages;
using HRM.Application.Features.Payroll;
using HRM.Models;
using HRM.Models.Payroll;
using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRM.Api.Controllers.V1;

[Route("api/v1/payroll-adjustments")]
public sealed class PayrollAdjustmentController : HrmApiController
{
    private readonly IDbContextFactory<HrmTeContext> _factory;
    private readonly IUserAccessService _access;
    private readonly IRemunerationHistoryService _historyService;
    private readonly IRemunerationRevisionService _revisionService;
    private readonly IPayrollAdjustmentService _adjustmentService;
    private readonly IManualPayrollAdjustmentService _manualService;
    private readonly IRetroactivePayrollService _retroactiveService;
    private readonly IPayrollReconciliationService _reconciliationService;

    public PayrollAdjustmentController(
        IDbContextFactory<HrmTeContext> factory,
        IUserAccessService access,
        IRemunerationHistoryService historyService,
        IRemunerationRevisionService revisionService,
        IPayrollAdjustmentService adjustmentService,
        IManualPayrollAdjustmentService manualService,
        IRetroactivePayrollService retroactiveService,
        IPayrollReconciliationService reconciliationService)
    {
        _factory = factory;
        _access = access;
        _historyService = historyService;
        _revisionService = revisionService;
        _adjustmentService = adjustmentService;
        _manualService = manualService;
        _retroactiveService = retroactiveService;
        _reconciliationService = reconciliationService;
    }

    private async Task<(int OrgId, int UserId, bool IsSuper, bool CanOverridePolicy)> RequireTenantPermissionAsync(string permission)
    {
        var actor = await _access.RequireContextAsync();
        bool isPrivileged = actor.IsSuperAdministrator ||
                            await _access.HasPermissionAsync("Admin") ||
                            await _access.HasPermissionAsync("Payroll.Manage");

        if (!isPrivileged && !await _access.HasPermissionAsync(permission))
            throw new UnauthorizedAccessException($"Permission required: {permission}");

        bool canOverride = isPrivileged || await _access.HasPermissionAsync("Payroll.Adjustment.PolicyOverride");

        var rawHeader = HttpContext?.Request.Headers[PayrollOrganisationHeader.Name].FirstOrDefault();
        int orgId;
        if (int.TryParse(rawHeader, out var requestedOrg) && requestedOrg > 0)
        {
            if (!actor.IsSuperAdministrator && !await _access.HasOrganisationAccessAsync(requestedOrg))
                throw new UnauthorizedAccessException("You do not have access to the selected organisation.");
            orgId = requestedOrg;
        }
        else
        {
            try
            {
                orgId = await _access.GetCurrentOrganisationIdAsync();
            }
            catch
            {
                orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.ActiveJob?.OrganisationId ?? 0;
            }
        }

        if (orgId <= 0)
            throw new UnauthorizedAccessException("Select an organisation to manage payroll adjustments.");

        return (orgId, actor.UserId, actor.IsSuperAdministrator, canOverride);
    }

    // --- Adjustments & Workspace ---

    [HttpGet]
    public async Task<ActionResult<List<PayrollAdjustmentDto>>> GetAdjustments(
        [FromQuery] int? payrollPeriodId = null,
        [FromQuery] int? individualId = null,
        [FromQuery] int? divisionStructureId = null,
        [FromQuery] string? componentCode = null,
        [FromQuery] AdjustmentOriginType? originType = null,
        [FromQuery] PayrollAdjustmentStatus? status = null,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        var filter = new PayrollAdjustmentFilter(orgId, divisionStructureId, individualId, payrollPeriodId, componentCode, originType, status, search);
        return Ok(await _adjustmentService.GetAdjustmentsAsync(orgId, filter, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PayrollAdjustmentDto>> GetAdjustment(int id, CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        var item = await _adjustmentService.GetAdjustmentByIdAsync(orgId, id, ct);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpGet("directory")]
    public async Task<ActionResult<List<PayrollAdjustmentDirectoryEmployeeDto>>> GetEmployeeDirectory(
        [FromQuery] int? payrollPeriodId = null,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        return Ok(await _adjustmentService.GetEmployeeDirectoryAsync(orgId, payrollPeriodId, search, ct));
    }

    // --- Manual Adjustments ---

    [HttpPost("manual/preview")]
    public async Task<ActionResult<ManualAdjustmentPreviewResult>> PreviewManualAdjustment(
        [FromBody] CreateManualAdjustmentInput input, CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        return Ok(await _manualService.PreviewAsync(orgId, input, ct));
    }

    [HttpPost("manual")]
    public async Task<ActionResult<PayrollAdjustmentDto>> CreateManualAdjustment(
        [FromBody] CreateManualAdjustmentInput input, CancellationToken ct = default)
    {
        var (orgId, userId, _, canOverride) = await RequireTenantPermissionAsync("Payroll.Adjustment.Create");
        return Ok(await _manualService.CreateManualAdjustmentAsync(orgId, input, userId, canOverride, ct));
    }

    // --- Lifecycle & Approval Transitions ---

    public sealed record TransitionCommentRequest(string? Comment = null, int? NewTargetPeriodId = null);
    public sealed record BatchTransitionRequest(List<int> AdjustmentIds, string? Comment = null);

    [HttpPost("{id:int}/submit")]
    public async Task<ActionResult<PayrollAdjustmentDto>> Submit(int id, [FromBody] TransitionCommentRequest? req = null, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Create");
        return Ok(await _adjustmentService.SubmitAsync(orgId, id, userId, req?.Comment, ct));
    }

    [HttpPost("{id:int}/review")]
    public async Task<ActionResult<PayrollAdjustmentDto>> UnderReview(int id, [FromBody] TransitionCommentRequest? req = null, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Review");
        return Ok(await _adjustmentService.MoveToUnderReviewAsync(orgId, id, userId, req?.Comment, ct));
    }

    [HttpPost("{id:int}/return")]
    public async Task<ActionResult<PayrollAdjustmentDto>> ReturnForCorrection(int id, [FromBody] TransitionCommentRequest req, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Review");
        return Ok(await _adjustmentService.ReturnForCorrectionAsync(orgId, id, userId, req.Comment ?? "", ct));
    }

    [HttpPost("{id:int}/verify")]
    public async Task<ActionResult<PayrollAdjustmentDto>> Verify(int id, [FromBody] TransitionCommentRequest? req = null, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Review");
        return Ok(await _adjustmentService.VerifyAsync(orgId, id, userId, req?.Comment, ct));
    }

    [HttpPost("{id:int}/approve")]
    public async Task<ActionResult<PayrollAdjustmentDto>> Approve(int id, [FromBody] TransitionCommentRequest? req = null, CancellationToken ct = default)
    {
        var (orgId, userId, _, canOverride) = await RequireTenantPermissionAsync("Payroll.Adjustment.Approve");
        return Ok(await _adjustmentService.ApproveAsync(orgId, id, userId, req?.Comment, canOverride, ct));
    }

    [HttpPost("{id:int}/reject")]
    public async Task<ActionResult<PayrollAdjustmentDto>> Reject(int id, [FromBody] TransitionCommentRequest req, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Approve");
        return Ok(await _adjustmentService.RejectAsync(orgId, id, userId, req.Comment ?? "", ct));
    }

    [HttpPost("{id:int}/defer")]
    public async Task<ActionResult<PayrollAdjustmentDto>> Defer(int id, [FromBody] TransitionCommentRequest req, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Approve");
        if (!req.NewTargetPeriodId.HasValue) return BadRequest("NewTargetPeriodId is required.");
        return Ok(await _adjustmentService.DeferAsync(orgId, id, req.NewTargetPeriodId.Value, userId, req.Comment, ct));
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<PayrollAdjustmentDto>> Cancel(int id, [FromBody] TransitionCommentRequest req, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Create");
        return Ok(await _adjustmentService.CancelAsync(orgId, id, userId, req.Comment ?? "", ct));
    }

    [HttpPost("{id:int}/reverse")]
    public async Task<ActionResult<PayrollAdjustmentDto>> Reverse(int id, [FromBody] TransitionCommentRequest req, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Reverse");
        if (!req.NewTargetPeriodId.HasValue) return BadRequest("NewTargetPeriodId is required.");
        return Ok(await _adjustmentService.ReverseFinalisedAsync(orgId, id, req.NewTargetPeriodId.Value, userId, req.Comment ?? "", ct));
    }

    [HttpPost("batch/verify")]
    public async Task<ActionResult<int>> BatchVerify([FromBody] BatchTransitionRequest req, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Review");
        return Ok(await _adjustmentService.BatchVerifyAsync(orgId, req.AdjustmentIds, userId, req.Comment, ct));
    }

    [HttpPost("batch/approve")]
    public async Task<ActionResult<int>> BatchApprove([FromBody] BatchTransitionRequest req, CancellationToken ct = default)
    {
        var (orgId, userId, _, canOverride) = await RequireTenantPermissionAsync("Payroll.Adjustment.Approve");
        return Ok(await _adjustmentService.BatchApproveAsync(orgId, req.AdjustmentIds, userId, req.Comment, canOverride, ct));
    }

    // --- Remuneration History & Revisions ---

    [HttpGet("remuneration-history/{individualId:int}")]
    public async Task<ActionResult<List<EmployeeRemunerationHistoryDto>>> GetRemunerationHistory(
        int individualId, [FromQuery] int? jobId = null, [FromQuery] string? componentCode = null, CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        return Ok(await _historyService.GetEmployeeHistoryAsync(orgId, individualId, jobId, componentCode, ct));
    }

    [HttpPost("remuneration-history")]
    public async Task<ActionResult<EmployeeRemunerationHistoryDto>> RecordRemunerationHistory(
        [FromBody] RecordRemunerationHistoryInput input, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Manage");
        return Ok(await _historyService.RecordRemunerationAsync(orgId, input, userId, ct));
    }

    [HttpGet("revisions")]
    public async Task<ActionResult<List<RemunerationRevisionDto>>> GetRevisions(
        [FromQuery] int? individualId = null, [FromQuery] RemunerationRevisionStatus? status = null, CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        return Ok(await _revisionService.GetRevisionsAsync(orgId, individualId, status, ct));
    }

    [HttpPost("revisions")]
    public async Task<ActionResult<RemunerationRevisionDto>> RegisterRevision(
        [FromBody] RegisterRemunerationRevisionInput input, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Manage");
        return Ok(await _revisionService.RegisterRevisionAsync(orgId, input, userId, ct));
    }

    [HttpPost("revisions/{revisionId:int}/evaluate")]
    public async Task<ActionResult<List<PayrollAdjustmentDto>>> EvaluateRevision(
        int revisionId, [FromQuery] int targetPayrollPeriodId, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Create");
        return Ok(await _revisionService.EvaluateRevisionAndGenerateAdjustmentsAsync(orgId, revisionId, targetPayrollPeriodId, userId, ct));
    }

    [HttpPost("retroactive")]
    public async Task<ActionResult<List<PayrollAdjustmentDto>>> RunRetroactive(
        [FromQuery] int individualId,
        [FromQuery] int jobId,
        [FromQuery] DateOnly effectiveFrom,
        [FromQuery] int targetPayrollPeriodId,
        [FromQuery] SalaryAdjustmentStrategy? strategy = null,
        CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Create");
        return Ok(await _retroactiveService.RecalculateRetroactiveRangeAsync(
            orgId, individualId, jobId, effectiveFrom, targetPayrollPeriodId, userId, strategy, ct));
    }

    // --- Policies & Reasons ---

    [HttpGet("policies/periods")]
    public async Task<ActionResult<List<PayComponentPeriodPolicyDto>>> GetPeriodPolicies(CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        return Ok(await _adjustmentService.GetPeriodPoliciesAsync(orgId, ct));
    }

    [HttpPost("policies/periods")]
    public async Task<ActionResult<PayComponentPeriodPolicyDto>> SavePeriodPolicy(
        [FromBody] SavePayComponentPeriodPolicyInput input, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Manage");
        return Ok(await _adjustmentService.SavePeriodPolicyAsync(orgId, input, userId, ct));
    }

    [HttpGet("policies/components")]
    public async Task<ActionResult<List<PayComponentPolicyDto>>> GetComponentPolicies(CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        return Ok(await _adjustmentService.GetComponentPoliciesAsync(orgId, ct));
    }

    [HttpPost("policies/components")]
    public async Task<ActionResult<PayComponentPolicyDto>> SaveComponentPolicy(
        [FromBody] SavePayComponentPolicyInput input, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Manage");
        return Ok(await _adjustmentService.SaveComponentPolicyAsync(orgId, input, userId, ct));
    }

    [HttpGet("reasons")]
    public async Task<ActionResult<List<AdjustmentReasonDto>>> GetReasons(CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        return Ok(await _adjustmentService.GetReasonsAsync(orgId, ct));
    }

    [HttpPost("reasons")]
    public async Task<ActionResult<AdjustmentReasonDto>> SaveReason(
        [FromBody] SaveAdjustmentReasonInput input, CancellationToken ct = default)
    {
        var (orgId, userId, _, _) = await RequireTenantPermissionAsync("Payroll.Manage");
        return Ok(await _adjustmentService.SaveReasonAsync(orgId, input, userId, ct));
    }

    // --- Reconciliation & Reporting ---

    [HttpGet("reconciliation")]
    public async Task<ActionResult<List<PayrollReconciliationRowDto>>> GetReconciliation(
        [FromQuery] int? payrollPeriodId = null,
        [FromQuery] int? individualId = null,
        [FromQuery] int? divisionStructureId = null,
        CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        return Ok(await _reconciliationService.GetReconciliationAsync(orgId, payrollPeriodId, individualId, divisionStructureId, ct));
    }

    [HttpGet("reports/{reportType}")]
    public async Task<ActionResult<PayrollAdjustmentReportResult>> GetReport(
        string reportType,
        [FromQuery] int? payrollPeriodId = null,
        [FromQuery] int? individualId = null,
        [FromQuery] string? componentCode = null,
        [FromQuery] AdjustmentOriginType? originType = null,
        [FromQuery] PayrollAdjustmentStatus? status = null,
        CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Export");
        var filter = new PayrollAdjustmentFilter(orgId, null, individualId, payrollPeriodId, componentCode, originType, status, null);
        return Ok(await _reconciliationService.GenerateReportAsync(orgId, reportType, filter, ct));
    }

    [HttpGet("reports/{reportType}/csv")]
    public async Task<ActionResult<string>> ExportReportCsv(
        string reportType,
        [FromQuery] int? payrollPeriodId = null,
        [FromQuery] int? individualId = null,
        [FromQuery] string? componentCode = null,
        CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.Adjustment.Export");
        var filter = new PayrollAdjustmentFilter(orgId, null, individualId, payrollPeriodId, componentCode, null, null, null);
        return Ok(await _reconciliationService.ExportReportCsvAsync(orgId, reportType, filter, ct));
    }
}
