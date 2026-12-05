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

    [HttpGet("staff-lookup")]
    public async Task<ActionResult<List<PayrollAdjustmentStaffLookupDto>>> SearchStaff(
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        await using var db = await _factory.CreateDbContextAsync(ct);

        var jobs = await db.Jobs
            .AsNoTracking()
            .Include(j => j.Individual)
            .Include(j => j.OrganisationStructure)
            .Where(j => j.OrganisationID == orgId && j.JobStateId == 4)
            .OrderByDescending(j => j.JoinedDate)
            .ThenByDescending(j => j.JobId)
            .ToListAsync(ct);

        var indIds = jobs.Select(j => j.IndividualID).Distinct().ToList();
        var jobIds = jobs.Select(j => j.JobId).Distinct().ToList();

        var empNumbers = await db.Staffs.AsNoTracking()
            .Where(s => indIds.Contains(s.IndividualId))
            .ToDictionaryAsync(s => s.IndividualId, s => s.EmployeeNumber, ct);

        var positions = (await db.JobPositions.AsNoTracking()
                .Include(jp => jp.Position)
                .Where(jp => jobIds.Contains(jp.JobId) && jp.JobPositionStateId == 4)
                .OrderByDescending(jp => jp.FromDate)
                .ToListAsync(ct))
            .GroupBy(jp => jp.JobId)
            .ToDictionary(g => g.Key, g => g.First().Position?.Name ?? "Employee");

        var results = jobs.Select(j =>
        {
            var fullName = j.Individual != null
                ? $"{j.Individual.FirstNameEnglish} {j.Individual.LastNameEnglish}".Trim()
                : $"Staff #{j.IndividualID}";
            if (string.IsNullOrWhiteSpace(fullName)) fullName = $"Staff #{j.IndividualID}";
            return new PayrollAdjustmentStaffLookupDto(
                IndividualId: j.IndividualID,
                JobId: j.JobId,
                EmployeeNumber: empNumbers.GetValueOrDefault(j.IndividualID) ?? $"EMP-{j.IndividualID}",
                EmployeeName: fullName,
                DepartmentName: j.OrganisationStructure?.Name ?? "General",
                PositionTitle: positions.GetValueOrDefault(j.JobId) ?? "Employee");
        }).ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            results = results.Where(r =>
                r.EmployeeName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.EmployeeNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.DepartmentName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.PositionTitle.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.JobId.ToString().Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return Ok(results.OrderBy(r => r.EmployeeName).Take(100).ToList());
    }

    [HttpGet("recent-job-changes")]
    public async Task<ActionResult<List<RecentJobChangeStaffDto>>> GetRecentJobChanges(
        [FromQuery] int days = 90,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var (orgId, _, _, _) = await RequireTenantPermissionAsync("Payroll.View");
        days = Math.Clamp(days, 1, 730);
        var cutoffDt = DateTime.UtcNow.Date.AddDays(-days);
        var cutoffDate = DateOnly.FromDateTime(cutoffDt);

        await using var db = await _factory.CreateDbContextAsync(ct);

        var orgJobs = await db.Jobs
            .AsNoTracking()
            .Include(j => j.Individual)
            .Include(j => j.OrganisationStructure)
            .Where(j => j.OrganisationID == orgId)
            .ToListAsync(ct);

        if (orgJobs.Count == 0)
            return Ok(new List<RecentJobChangeStaffDto>());

        var jobById = orgJobs.ToDictionary(j => j.JobId);
        var jobIds = orgJobs.Select(j => j.JobId).ToList();
        var indIds = orgJobs.Select(j => j.IndividualID).Distinct().ToList();

        var empNumbers = await db.Staffs.AsNoTracking()
            .Where(s => indIds.Contains(s.IndividualId))
            .ToDictionaryAsync(s => s.IndividualId, s => s.EmployeeNumber, ct);

        var allJobPositions = await db.JobPositions.AsNoTracking()
            .Include(jp => jp.Position)
            .Where(jp => jobIds.Contains(jp.JobId) && jp.JobPositionStateId == 4)
            .OrderByDescending(jp => jp.FromDate)
            .ThenByDescending(jp => jp.JobPositionId)
            .ToListAsync(ct);

        var stepHistories = await db.FrameworkJobStepHistories.AsNoTracking()
            .Where(s => jobIds.Contains(s.JobId))
            .OrderByDescending(s => s.EffectiveFrom)
            .ToListAsync(ct);

        var compensations = await db.EmployeeCompensations.AsNoTracking()
            .Where(c => c.OrganisationId == orgId && jobIds.Contains(c.JobId) && c.IsActive)
            .OrderByDescending(c => c.EffectiveFrom)
            .ToListAsync(ct);

        var existingRevisions = await db.RemunerationRevisions.AsNoTracking()
            .Where(r => r.OrganisationId == orgId && r.EffectiveDate >= cutoffDate)
            .Select(r => new { r.IndividualId, r.JobId, r.EffectiveDate })
            .ToListAsync(ct);

        var existingAdjustments = await db.PayrollAdjustments.AsNoTracking()
            .Where(a => a.OrganisationId == orgId &&
                        a.Status != PayrollAdjustmentStatus.Cancelled &&
                        a.Status != PayrollAdjustmentStatus.Rejected &&
                        a.EffectiveFrom.HasValue && a.EffectiveFrom.Value >= cutoffDate)
            .Select(a => new { a.IndividualId, a.JobId, a.EffectiveFrom })
            .ToListAsync(ct);

        var rows = new List<RecentJobChangeStaffDto>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        decimal ResolveSalaryForJob(int jobId, DateOnly asOf, bool prior)
        {
            var comp = prior
                ? compensations.FirstOrDefault(c => c.JobId == jobId && c.EffectiveFrom < asOf)
                : compensations.FirstOrDefault(c => c.JobId == jobId && c.EffectiveFrom <= asOf);
            if (comp != null && comp.BasicSalary > 0) return comp.BasicSalary;

            var asOfDt = asOf.ToDateTime(TimeOnly.MinValue);
            var step = prior
                ? stepHistories.FirstOrDefault(s => s.JobId == jobId && s.EffectiveFrom < asOfDt)
                : stepHistories.FirstOrDefault(s => s.JobId == jobId && s.EffectiveFrom <= asOfDt);
            if (step != null && step.BasicSalarySnapshot > 0) return step.BasicSalarySnapshot;

            return jobById.TryGetValue(jobId, out var j) ? (j.BasicSalary ?? 0m) : 0m;
        }

        string ResolveName(Job job)
        {
            var n = job.Individual != null
                ? $"{job.Individual.FirstNameEnglish} {job.Individual.LastNameEnglish}".Trim()
                : "";
            return string.IsNullOrWhiteSpace(n) ? $"Staff #{job.IndividualID}" : n;
        }

        // 1. Recent Position Changes (JobPositions with FromDate >= cutoffDt)
        foreach (var jp in allJobPositions.Where(p => p.FromDate >= cutoffDt))
        {
            if (!jobById.TryGetValue(jp.JobId, out var job)) continue;
            var effDate = DateOnly.FromDateTime(jp.FromDate);
            string key = $"POS:{job.IndividualID}:{jp.JobId}:{effDate:yyyyMMdd}";
            if (!seenKeys.Add(key)) continue;

            var prevPos = allJobPositions
                .FirstOrDefault(p => p.JobId == jp.JobId && p.JobPositionId != jp.JobPositionId && p.FromDate < jp.FromDate);

            var prevJob = orgJobs
                .Where(j => j.IndividualID == job.IndividualID && j.JobId != job.JobId && j.JoinedDate < job.JoinedDate)
                .OrderByDescending(j => j.JoinedDate)
                .FirstOrDefault();

            decimal prevSal = prevPos != null
                ? ResolveSalaryForJob(job.JobId, effDate, prior: true)
                : (prevJob != null ? ResolveSalaryForJob(prevJob.JobId, effDate, prior: false) : 0m);
            decimal newSal = ResolveSalaryForJob(job.JobId, effDate, prior: false);

            string changeType = prevPos != null ? "Position Change"
                : prevJob != null ? "Job Change / Transfer"
                : "New Position Assignment";

            rows.Add(new RecentJobChangeStaffDto(
                IndividualId: job.IndividualID,
                JobId: job.JobId,
                PreviousJobId: prevJob?.JobId,
                EmployeeNumber: empNumbers.GetValueOrDefault(job.IndividualID) ?? $"EMP-{job.IndividualID}",
                EmployeeName: ResolveName(job),
                DepartmentName: job.OrganisationStructure?.Name ?? "General",
                ChangeType: changeType,
                PreviousPositionTitle: prevPos?.Position?.Name ?? (prevJob != null ? $"Job #{prevJob.JobId}" : null),
                NewPositionTitle: jp.Position?.Name ?? "Position",
                EffectiveDate: effDate,
                PreviousBasicSalary: prevSal,
                NewBasicSalary: newSal,
                SalaryDelta: newSal - prevSal,
                HasExistingRevision: existingRevisions.Any(r => r.IndividualId == job.IndividualID && r.EffectiveDate == effDate),
                HasExistingAdjustment: existingAdjustments.Any(a => a.IndividualId == job.IndividualID && a.EffectiveFrom == effDate),
                SourceReference: $"JP-{jp.JobPositionId}"
            ));
        }

        // 2. Recent Step Progressions (same JobId, new step effective >= cutoffDt)
        foreach (var step in stepHistories.Where(s => s.EffectiveFrom >= cutoffDt))
        {
            if (!jobById.TryGetValue(step.JobId, out var job)) continue;
            var effDate = DateOnly.FromDateTime(step.EffectiveFrom);
            string key = $"STEP:{job.IndividualID}:{step.JobId}:{effDate:yyyyMMdd}";
            if (!seenKeys.Add(key)) continue;

            var prevStep = stepHistories
                .FirstOrDefault(s => s.JobId == step.JobId && s.EffectiveFrom < step.EffectiveFrom);
            decimal prevSal = prevStep != null && prevStep.BasicSalarySnapshot > 0 ? prevStep.BasicSalarySnapshot : ResolveSalaryForJob(step.JobId, effDate, prior: true);
            decimal newSal = step.BasicSalarySnapshot > 0 ? step.BasicSalarySnapshot : ResolveSalaryForJob(step.JobId, effDate, prior: false);
            var curPos = allJobPositions.FirstOrDefault(p => p.JobId == step.JobId);

            rows.Add(new RecentJobChangeStaffDto(
                IndividualId: job.IndividualID,
                JobId: job.JobId,
                PreviousJobId: job.JobId,
                EmployeeNumber: empNumbers.GetValueOrDefault(job.IndividualID) ?? $"EMP-{job.IndividualID}",
                EmployeeName: ResolveName(job),
                DepartmentName: job.OrganisationStructure?.Name ?? "General",
                ChangeType: "Step Progression",
                PreviousPositionTitle: curPos?.Position?.Name ?? "Current Position",
                NewPositionTitle: curPos?.Position?.Name ?? "Current Position",
                EffectiveDate: effDate,
                PreviousBasicSalary: prevSal,
                NewBasicSalary: newSal,
                SalaryDelta: newSal - prevSal,
                HasExistingRevision: existingRevisions.Any(r => r.IndividualId == job.IndividualID && r.EffectiveDate == effDate),
                HasExistingAdjustment: existingAdjustments.Any(a => a.IndividualId == job.IndividualID && a.EffectiveFrom == effDate),
                SourceReference: $"STEP-{step.JobId}-{effDate:yyyyMMdd}"
            ));
        }

        // 3. Recent Job Changes / New Appointments where no JobPosition row matched
        foreach (var job in orgJobs.Where(j => j.JobStateId == 4 && j.JoinedDate >= cutoffDt))
        {
            var effDate = DateOnly.FromDateTime(job.JoinedDate);
            if (rows.Any(r => r.JobId == job.JobId && r.EffectiveDate == effDate)) continue;

            var prevJob = orgJobs
                .Where(j => j.IndividualID == job.IndividualID && j.JobId != job.JobId && j.JoinedDate < job.JoinedDate)
                .OrderByDescending(j => j.JoinedDate)
                .FirstOrDefault();

            decimal prevSal = prevJob != null ? ResolveSalaryForJob(prevJob.JobId, effDate, prior: false) : 0m;
            decimal newSal = ResolveSalaryForJob(job.JobId, effDate, prior: false);
            var curPos = allJobPositions.FirstOrDefault(p => p.JobId == job.JobId);

            rows.Add(new RecentJobChangeStaffDto(
                IndividualId: job.IndividualID,
                JobId: job.JobId,
                PreviousJobId: prevJob?.JobId,
                EmployeeNumber: empNumbers.GetValueOrDefault(job.IndividualID) ?? $"EMP-{job.IndividualID}",
                EmployeeName: ResolveName(job),
                DepartmentName: job.OrganisationStructure?.Name ?? "General",
                ChangeType: prevJob != null ? "Job Change / Transfer" : "New Appointment",
                PreviousPositionTitle: prevJob != null ? $"Job #{prevJob.JobId}" : null,
                NewPositionTitle: curPos?.Position?.Name ?? $"Job #{job.JobId}",
                EffectiveDate: effDate,
                PreviousBasicSalary: prevSal,
                NewBasicSalary: newSal,
                SalaryDelta: newSal - prevSal,
                HasExistingRevision: existingRevisions.Any(r => r.IndividualId == job.IndividualID && r.EffectiveDate == effDate),
                HasExistingAdjustment: existingAdjustments.Any(a => a.IndividualId == job.IndividualID && a.EffectiveFrom == effDate),
                SourceReference: $"JOB-{job.JobId}"
            ));
        }

        // 4. Transferred Staff (ST_StaffTransfers — both internal and external transfers)
        var recentTransfers = await db.StaffTransfers.AsNoTracking()
            .Where(t => (t.FromOrganisationId == orgId || t.ToOrganisationId == orgId) &&
                        t.EffectiveDate >= cutoffDt &&
                        t.Status != "Draft" && t.Status != "Cancelled" && t.Status != "Rejected")
            .OrderByDescending(t => t.EffectiveDate)
            .ToListAsync(ct);

        foreach (var tr in recentTransfers)
        {
            var effDate = DateOnly.FromDateTime(tr.EffectiveDate);
            string key = $"TRF:{tr.IndividualId}:{tr.CurrentJobId}:{effDate:yyyyMMdd}";
            if (!seenKeys.Add(key)) continue;

            decimal currentSal = ResolveSalaryForJob(tr.CurrentJobId, effDate, prior: false);
            bool isOutboundExternal = tr.IsExternalTransfer && tr.FromOrganisationId == orgId && tr.ToOrganisationId != orgId;
            decimal newSal = isOutboundExternal ? 0m : currentSal;
            string changeType = tr.IsExternalTransfer
                ? (isOutboundExternal ? "External Transfer (Outbound)" : "External Transfer (Inbound)")
                : "Internal Transfer";

            var curPos = allJobPositions.FirstOrDefault(p => p.JobId == tr.CurrentJobId);
            var job = jobById.GetValueOrDefault(tr.CurrentJobId);

            rows.Add(new RecentJobChangeStaffDto(
                IndividualId: tr.IndividualId,
                JobId: tr.CurrentJobId,
                PreviousJobId: tr.CurrentJobId,
                EmployeeNumber: !string.IsNullOrWhiteSpace(tr.EmployeeNumberSnapshot)
                    ? tr.EmployeeNumberSnapshot
                    : empNumbers.GetValueOrDefault(tr.IndividualId) ?? $"EMP-{tr.IndividualId}",
                EmployeeName: !string.IsNullOrWhiteSpace(tr.FullNameSnapshot)
                    ? tr.FullNameSnapshot
                    : (job != null ? ResolveName(job) : $"Staff #{tr.IndividualId}"),
                DepartmentName: job?.OrganisationStructure?.Name ?? "Transfer",
                ChangeType: changeType,
                PreviousPositionTitle: curPos?.Position?.Name ?? $"Job #{tr.CurrentJobId}",
                NewPositionTitle: isOutboundExternal ? "Transferred Out" : (curPos?.Position?.Name ?? $"Job #{tr.CurrentJobId}"),
                EffectiveDate: effDate,
                PreviousBasicSalary: currentSal,
                NewBasicSalary: newSal,
                SalaryDelta: newSal - currentSal,
                HasExistingRevision: existingRevisions.Any(r => r.IndividualId == tr.IndividualId && r.EffectiveDate == effDate),
                HasExistingAdjustment: existingAdjustments.Any(a => a.IndividualId == tr.IndividualId && a.EffectiveFrom == effDate),
                SourceReference: $"TRF-{tr.StaffTransferId}"
            ));
        }

        // 5. Offboarded, Resigned & Terminated Staff (SEP_StaffSeparations)
        var recentSeparations = await db.StaffSeparations.AsNoTracking()
            .Include(s => s.SeparationType)
            .Where(s => s.OrganisationId == orgId &&
                        (s.EffectiveSeparationDate >= cutoffDt || s.LastWorkingDate >= cutoffDt) &&
                        s.Status != "Draft" && s.Status != "Cancelled" && s.Status != "Rejected")
            .OrderByDescending(s => s.EffectiveSeparationDate)
            .ToListAsync(ct);

        foreach (var sep in recentSeparations)
        {
            var effDate = DateOnly.FromDateTime(sep.EffectiveSeparationDate);
            string key = $"SEP:{sep.IndividualId}:{sep.JobId}:{effDate:yyyyMMdd}";
            if (!seenKeys.Add(key)) continue;

            decimal prevSal = sep.BasicSalarySnapshot is > 0
                ? sep.BasicSalarySnapshot.Value
                : ResolveSalaryForJob(sep.JobId, effDate, prior: false);

            string rawCat = $"{sep.ReasonCategory} {sep.SeparationType?.Name}".Trim();
            string changeType = rawCat.Contains("Resign", StringComparison.OrdinalIgnoreCase)
                ? "Resignation"
                : rawCat.Contains("Terminat", StringComparison.OrdinalIgnoreCase) || rawCat.Contains("Dismiss", StringComparison.OrdinalIgnoreCase)
                    ? "Termination"
                    : "Offboarding";

            var job = jobById.GetValueOrDefault(sep.JobId);

            rows.Add(new RecentJobChangeStaffDto(
                IndividualId: sep.IndividualId,
                JobId: sep.JobId,
                PreviousJobId: sep.JobId,
                EmployeeNumber: !string.IsNullOrWhiteSpace(sep.EmployeeNumberSnapshot)
                    ? sep.EmployeeNumberSnapshot
                    : empNumbers.GetValueOrDefault(sep.IndividualId) ?? $"EMP-{sep.IndividualId}",
                EmployeeName: !string.IsNullOrWhiteSpace(sep.FullNameSnapshot)
                    ? sep.FullNameSnapshot
                    : (job != null ? ResolveName(job) : $"Staff #{sep.IndividualId}"),
                DepartmentName: !string.IsNullOrWhiteSpace(sep.DepartmentNameSnapshot)
                    ? sep.DepartmentNameSnapshot
                    : (job?.OrganisationStructure?.Name ?? "General"),
                ChangeType: changeType,
                PreviousPositionTitle: !string.IsNullOrWhiteSpace(sep.PositionTitleSnapshot)
                    ? sep.PositionTitleSnapshot
                    : allJobPositions.FirstOrDefault(p => p.JobId == sep.JobId)?.Position?.Name,
                NewPositionTitle: $"{changeType} ({sep.Status})",
                EffectiveDate: effDate,
                PreviousBasicSalary: prevSal,
                NewBasicSalary: 0m,
                SalaryDelta: -prevSal,
                HasExistingRevision: existingRevisions.Any(r => r.IndividualId == sep.IndividualId && r.EffectiveDate == effDate),
                HasExistingAdjustment: existingAdjustments.Any(a => a.IndividualId == sep.IndividualId && a.EffectiveFrom == effDate),
                SourceReference: $"SEP-{sep.StaffSeparationId}"
            ));
        }

        // 6. Direct Job Terminations (Jobs.TerminatedDate >= cutoffDt not already covered by SEP_StaffSeparations)
        foreach (var job in orgJobs.Where(j => j.TerminatedDate.HasValue && j.TerminatedDate.Value >= cutoffDt))
        {
            var effDate = DateOnly.FromDateTime(job.TerminatedDate!.Value);
            string sepKey = $"SEP:{job.IndividualID}:{job.JobId}:{effDate:yyyyMMdd}";
            if (seenKeys.Contains(sepKey)) continue;
            string termKey = $"TERM:{job.IndividualID}:{job.JobId}:{effDate:yyyyMMdd}";
            if (!seenKeys.Add(termKey)) continue;

            decimal prevSal = ResolveSalaryForJob(job.JobId, effDate, prior: false);
            var curPos = allJobPositions.FirstOrDefault(p => p.JobId == job.JobId);

            rows.Add(new RecentJobChangeStaffDto(
                IndividualId: job.IndividualID,
                JobId: job.JobId,
                PreviousJobId: job.JobId,
                EmployeeNumber: empNumbers.GetValueOrDefault(job.IndividualID) ?? $"EMP-{job.IndividualID}",
                EmployeeName: ResolveName(job),
                DepartmentName: job.OrganisationStructure?.Name ?? "General",
                ChangeType: "Termination",
                PreviousPositionTitle: curPos?.Position?.Name ?? $"Job #{job.JobId}",
                NewPositionTitle: "Terminated",
                EffectiveDate: effDate,
                PreviousBasicSalary: prevSal,
                NewBasicSalary: 0m,
                SalaryDelta: -prevSal,
                HasExistingRevision: existingRevisions.Any(r => r.IndividualId == job.IndividualID && r.EffectiveDate == effDate),
                HasExistingAdjustment: existingAdjustments.Any(a => a.IndividualId == job.IndividualID && a.EffectiveFrom == effDate),
                SourceReference: $"TERM-JOB-{job.JobId}"
            ));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            rows = rows.Where(r =>
                r.EmployeeName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.EmployeeNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.DepartmentName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.ChangeType.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.NewPositionTitle.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (r.PreviousPositionTitle?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return Ok(rows.OrderByDescending(r => r.EffectiveDate).ThenBy(r => r.EmployeeName).ToList());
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
