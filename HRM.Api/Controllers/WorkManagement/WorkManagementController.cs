using HRM.Services.Interfaces;
using HRM.WorkManagement.Contracts;
using HRM.WorkManagement.Contracts.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers.WorkManagement;

[ApiController]
[Route("api/work-management")]
[Authorize]
public sealed class WorkManagementController : ControllerBase
{
    private readonly IWorkManagementService _wm;
    private readonly IUserAccessService _userAccess;

    public WorkManagementController(IWorkManagementService wm, IUserAccessService userAccess)
    {
        _wm = wm;
        _userAccess = userAccess;
    }

    private async Task<(long UserId, long EmployeeId, string DisplayName, long OrgId, long DeptId, bool IsAdmin)> RequireActorAsync()
    {
        var actor = await _userAccess.RequireContextAsync();
        var userId = actor.UserId > 0 ? actor.UserId : 1;
        var empId = actor.IndividualId > 0 ? actor.IndividualId : userId;
        var orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.BusinessEntityId;
        if (orgId <= 0) orgId = 1;
        var deptId = actor.ActiveJob?.JobId ?? 1;
        var isAdmin = actor.IsSuperAdministrator || await _userAccess.HasPermissionAsync("Admin");
        return (userId, empId, actor.FullName ?? $"Employee #{empId}", orgId, deptId, isAdmin);
    }

    // --- Settings, Templates & Frameworks ---
    [HttpGet("settings")]
    public async Task<ActionResult<WorkOrganisationSettingsDto>> GetSettings()
    {
        var (_, _, _, orgId, _, _) = await RequireActorAsync();
        return Ok(_wm.GetOrganisationSettings(orgId));
    }

    [HttpPut("settings")]
    public async Task<ActionResult<WorkOrganisationSettingsDto>> SaveSettings([FromBody] WorkOrganisationSettingsDto dto)
    {
        var (_, _, _, orgId, _, isAdmin) = await RequireActorAsync();
        if (!isAdmin) return Forbid();
        return Ok(_wm.SaveOrganisationSettings(orgId, dto));
    }

    [HttpGet("templates")]
    public async Task<ActionResult<IReadOnlyList<WorkPlanTemplateDto>>> ListTemplates([FromQuery] string? industryCode = null)
    {
        var (_, _, _, orgId, _, _) = await RequireActorAsync();
        return Ok(_wm.ListWorkPlanTemplates(orgId, industryCode));
    }

    [HttpGet("frameworks")]
    public async Task<ActionResult<IReadOnlyList<EvaluationFrameworkDto>>> ListFrameworks()
    {
        var (_, _, _, orgId, _, _) = await RequireActorAsync();
        return Ok(_wm.ListEvaluationFrameworks(orgId));
    }

    [HttpGet("external-adapters")]
    public ActionResult<IReadOnlyList<ExternalWorkAdapterDescriptor>> ListExternalAdapters() => Ok(_wm.ListExternalAdapters());

    // --- Work Plans ---
    [HttpGet("work-plans")]
    public async Task<ActionResult<IReadOnlyList<WorkPlanDto>>> ListWorkPlans([FromQuery] bool ownOnly = false)
    {
        var (_, empId, _, orgId, _, isAdmin) = await RequireActorAsync();
        return Ok(_wm.ListWorkPlans(orgId, ownOnly || !isAdmin ? empId : null));
    }

    [HttpPost("work-plans/generate")]
    public async Task<ActionResult<WorkPlanDto>> GenerateFromTemplate([FromBody] GeneratePlanRequest req)
    {
        var (_, empId, name, orgId, deptId, _) = await RequireActorAsync();
        return Ok(_wm.GenerateDraftWorkPlanFromTemplate(orgId, empId, name, deptId, "Assigned Department", req.TemplateCode, req.EvaluationPeriod));
    }

    [HttpPost("work-plans/{planId:long}/approve")]
    public async Task<ActionResult<WorkPlanDto>> ApproveWorkPlan(long planId)
    {
        var (userId, _, _, orgId, _, isAdmin) = await RequireActorAsync();
        if (!isAdmin) return Forbid();
        return Ok(_wm.ApproveWorkPlan(orgId, planId, userId));
    }

    // --- Work Register (Planned & Unplanned) ---
    [HttpGet("work-items")]
    public async Task<ActionResult<IReadOnlyList<WorkItemDto>>> ListWorkItems([FromQuery] bool ownOnly = false)
    {
        var (_, empId, _, orgId, deptId, isAdmin) = await RequireActorAsync();
        return Ok(_wm.ListWorkItems(orgId, ownOnly || !isAdmin ? empId : null, deptId, isOrgWide: isAdmin));
    }

    [HttpPost("work-items/planned")]
    public async Task<ActionResult<WorkItemDto>> CreatePlanned([FromBody] WorkItemDto dto)
    {
        var (_, empId, name, orgId, deptId, _) = await RequireActorAsync();
        if (dto.EmployeeId <= 0) dto.EmployeeId = empId;
        if (string.IsNullOrWhiteSpace(dto.EmployeeName)) dto.EmployeeName = name;
        if (dto.HistoricalDepartmentId <= 0) dto.HistoricalDepartmentId = deptId;
        dto.PlanningClassification = PlanningClassification.Planned;
        return Ok(_wm.CreateWorkItem(orgId, dto));
    }

    [HttpPost("work-items/unplanned")]
    public async Task<ActionResult<WorkItemDto>> RecordUnplanned([FromBody] WorkItemDto dto)
    {
        var (_, empId, name, orgId, deptId, _) = await RequireActorAsync();
        dto.EmployeeId = empId;
        dto.EmployeeName = name;
        dto.HistoricalDepartmentId = deptId;
        return Ok(_wm.RecordUnplannedWork(orgId, dto));
    }

    [HttpPost("work-items/{workItemId:long}/dispute")]
    public async Task<ActionResult<WorkItemDto>> DisputeItem(long workItemId, [FromBody] ReasonRequest req)
    {
        var (_, empId, _, orgId, _, _) = await RequireActorAsync();
        return Ok(_wm.DisputeWorkAttribution(orgId, workItemId, empId, req.Reason));
    }

    [HttpPost("approval-batches")]
    public async Task<ActionResult<IReadOnlyList<WorkItemDto>>> BatchApprove([FromBody] List<long> workItemIds)
    {
        var (userId, _, _, orgId, _, isAdmin) = await RequireActorAsync();
        if (!isAdmin) return Forbid();
        return Ok(_wm.BatchApproveWorkItems(orgId, workItemIds, userId));
    }

    // --- Capture Rules & Simulation ---
    [HttpGet("capture-rules")]
    public async Task<ActionResult<IReadOnlyList<WorkCaptureRuleDto>>> ListCaptureRules()
    {
        var (_, _, _, orgId, _, _) = await RequireActorAsync();
        return Ok(_wm.ListCaptureRules(orgId));
    }

    [HttpPost("capture-rules")]
    public async Task<ActionResult<WorkCaptureRuleDto>> SaveCaptureRule([FromBody] WorkCaptureRuleDto rule)
    {
        var (_, _, _, orgId, _, isAdmin) = await RequireActorAsync();
        if (!isAdmin) return Forbid();
        return Ok(_wm.SaveCaptureRule(orgId, rule));
    }

    [HttpPost("capture-rules/simulate")]
    public async Task<ActionResult<CaptureRuleSimulationResultDto>> SimulateRule([FromBody] WorkCaptureEventDto evt)
    {
        var (_, _, _, orgId, _, _) = await RequireActorAsync();
        return Ok(_wm.SimulateCaptureRule(orgId, evt));
    }

    // --- Evaluation Snapshots & Dashboards ---
    [HttpGet("evaluation-snapshots")]
    public async Task<ActionResult<IReadOnlyList<EvaluationSnapshotDto>>> ListSnapshots([FromQuery] bool ownOnly = false)
    {
        var (_, empId, _, orgId, _, isAdmin) = await RequireActorAsync();
        return Ok(_wm.ListEvaluationSnapshots(orgId, ownOnly || !isAdmin ? empId : null));
    }

    [HttpGet("employee-dashboard")]
    public async Task<ActionResult<EmployeeWorkDashboardDto>> GetEmployeeDashboard()
    {
        var (_, empId, _, orgId, _, _) = await RequireActorAsync();
        return Ok(_wm.GetEmployeeDashboard(orgId, empId));
    }

    [HttpGet("team-dashboard")]
    public async Task<ActionResult<TeamWorkDashboardDto>> GetTeamDashboard()
    {
        var (_, _, _, orgId, _, isAdmin) = await RequireActorAsync();
        if (!isAdmin) return Forbid();
        return Ok(_wm.GetTeamDashboard(orgId));
    }

    public sealed record GeneratePlanRequest(string TemplateCode, string EvaluationPeriod = "2026-Annual");
    public sealed record ReasonRequest(string Reason);
}
