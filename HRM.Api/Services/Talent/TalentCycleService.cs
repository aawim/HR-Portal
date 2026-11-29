using HRM.ActivityLogs.Abstractions;
using HRM.AuditLogs.Abstractions;
using HRM.AuditLogs.Models;
using HRM.Models;
using HRM.Services.Interfaces;
using HRM.TalentManagement.Application.Abstractions;
using HRM.TalentManagement.Application.Contracts;
using HRM.TalentManagement.Domain.Constants;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using HRM.Components.Shared;

namespace HRM.Services.Talent;

public sealed class TalentCycleService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IAuditLogService audit, IActivityLogService activity, ITalentFrameworkService frameworks)
    : TalentServiceBase(factory, access, audit, activity), ITalentCycleService
{
    private static readonly string[] Order = [TalentCycleStatuses.Draft, TalentCycleStatuses.Published, TalentCycleStatuses.InProgress, TalentCycleStatuses.Submitted,
        TalentCycleStatuses.Calibration, TalentCycleStatuses.PendingApproval, TalentCycleStatuses.Approved, TalentCycleStatuses.Finalised, TalentCycleStatuses.Archived];

    public async Task<IReadOnlyList<TalentCycleDto>> ListAsync(CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageCycles, TalentPermissions.ViewOrganisation, TalentPermissions.ViewDepartment, TalentPermissions.ViewTeam, TalentPermissions.View,
            TalentPermissions.SubmitAssessment, TalentPermissions.ViewOwn);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var cycles = await db.TalentCycles.AsNoTracking().Where(c => c.OrganisationId == actor.OrganisationId && c.IsValid).OrderByDescending(c => c.PeriodEnd).ToListAsync(ct);
        var ids = cycles.Select(c => c.AssessmentCycleId).ToArray();
        var counts = await db.TalentAssessments.AsNoTracking().Where(a => ids.Contains(a.AssessmentCycleId) && a.IsValid)
            .GroupBy(a => a.AssessmentCycleId).Select(g => new { Id = g.Key, Total = g.Count(), Submitted = g.Count(x => x.Status != TalentAssessmentStatuses.PendingAssessment && x.Status != TalentAssessmentStatuses.Draft && x.Status != TalentAssessmentStatuses.InProgress),
                Final = g.Count(x => x.Status == TalentAssessmentStatuses.Finalised || x.Status == TalentAssessmentStatuses.Acknowledged) }).ToListAsync(ct);
        return cycles.Select(c =>
        {
            var k = counts.FirstOrDefault(x => x.Id == c.AssessmentCycleId);
            return new TalentCycleDto(c.AssessmentCycleId, c.Name, c.AssessmentType, c.PeriodStart, c.PeriodEnd, c.SubmissionDeadline, c.CalibrationDeadline, c.ApprovalDeadline, c.Status,
                k?.Total ?? 0, k?.Submitted ?? 0, k?.Final ?? 0, c.DefaultAssessmentFrameworkId, c.PublishedAtUtc);
        }).ToList();
    }

    public async Task<TalentActionResult> SaveAsync(SaveTalentCycleRequest r, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageCycles);
        if (string.IsNullOrWhiteSpace(r.Name)) return TalentActionResult.Fail("Cycle name is required.");
        if (!TalentCycleTypes.All.Contains(r.AssessmentType)) return TalentActionResult.Fail("Unknown assessment type.");
        if (r.PeriodEnd.Date < r.PeriodStart.Date) return TalentActionResult.Fail("Assessment period end must be on or after the start.");
        if (r.SubmissionDeadline.Date < r.PeriodStart.Date) return TalentActionResult.Fail("Submission deadline must follow the assessment period start.");
        if (r.CalibrationDeadline < r.SubmissionDeadline || r.ApprovalDeadline < (r.CalibrationDeadline ?? r.SubmissionDeadline)) return TalentActionResult.Fail("Deadlines must be in order: submission, calibration, approval.");

        await frameworks.EnsureDefaultFrameworkAsync(ct);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var fwId = r.DefaultFrameworkId ?? await db.TalentFrameworks.Where(f => f.OrganisationId == actor.OrganisationId && f.IsDefaultForOrganisation && f.IsValid).Select(f => (int?)f.AssessmentFrameworkId).FirstOrDefaultAsync(ct);
        if (fwId is null || !await db.TalentFrameworks.AnyAsync(f => f.AssessmentFrameworkId == fwId && f.OrganisationId == actor.OrganisationId, ct)) return TalentActionResult.Fail("Choose a valid assessment framework.");

        TalentAssessmentCycle c;
        var filter = System.Text.Json.JsonSerializer.Serialize(new { r.OrganisationStructureId, r.JobTypeId });
        if (r.CycleId is int id)
        {
            c = await db.TalentCycles.SingleOrDefaultAsync(x => x.AssessmentCycleId == id && x.OrganisationId == actor.OrganisationId && x.IsValid, ct) ?? throw new InvalidOperationException("Cycle not found.");
            if (c.Status != TalentCycleStatuses.Draft) return TalentActionResult.Fail("Only draft cycles can be edited. Published cycles keep their configuration snapshot.");
            if (c.ConcurrencyVersion != r.ConcurrencyVersion) return TalentActionResult.Fail("This cycle was changed by someone else. Reload and try again.");
            c.ConcurrencyVersion++; c.UpdatedAtUtc = DateTime.UtcNow; c.UpdatedByUserId = actor.UserId;
        }
        else
        {
            if (await db.TalentCycles.AnyAsync(x => x.OrganisationId == actor.OrganisationId && x.Name == r.Name && x.IsValid, ct)) return TalentActionResult.Fail("A cycle with this name already exists.");
            c = new TalentAssessmentCycle { OrganisationId = actor.OrganisationId, CreatedByUserId = actor.UserId };
            db.TalentCycles.Add(c);
        }
        c.Name = r.Name.Trim(); c.AssessmentType = r.AssessmentType; c.PeriodStart = r.PeriodStart.Date; c.PeriodEnd = r.PeriodEnd.Date; c.SubmissionDeadline = r.SubmissionDeadline.Date;
        c.CalibrationDeadline = r.CalibrationDeadline?.Date; c.ApprovalDeadline = r.ApprovalDeadline?.Date; c.DefaultAssessmentFrameworkId = fwId; c.EligibilityFilterJson = filter;
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, r.CycleId is null ? "CycleCreated" : "CycleUpdated", "TalentCycle", c.AssessmentCycleId, $"Talent assessment cycle '{c.Name}' saved.");
        return TalentActionResult.Ok("Cycle saved.", c.AssessmentCycleId);
    }

    public async Task<TalentActionResult> PublishAsync(int cycleId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageCycles);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var c = await db.TalentCycles.SingleOrDefaultAsync(x => x.AssessmentCycleId == cycleId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (c is null) return TalentActionResult.Fail("Cycle not found.");
        if (c.Status != TalentCycleStatuses.Draft) return TalentActionResult.Fail("Only draft cycles can be published.");

        var fws = await db.TalentFrameworks.Where(f => f.OrganisationId == actor.OrganisationId && f.IsValid && f.IsActive && f.EffectiveFrom <= c.PeriodEnd && (f.EffectiveTo == null || f.EffectiveTo >= c.PeriodStart)).ToListAsync(ct);
        var versions = await db.TalentFrameworkVersions.Where(v => v.OrganisationId == actor.OrganisationId && v.Status == "Active").ToListAsync(ct);
        var defaultFw = fws.FirstOrDefault(f => f.AssessmentFrameworkId == c.DefaultAssessmentFrameworkId) ?? fws.FirstOrDefault(f => f.IsDefaultForOrganisation);
        if (defaultFw is null) return TalentActionResult.Fail("No active assessment framework is available for this period.");
        var matrix = await db.TalentMatrixConfigurations.Where(m => m.OrganisationId == actor.OrganisationId && m.IsActive).OrderByDescending(m => m.VersionNumber).FirstOrDefaultAsync(ct);
        System.Text.Json.JsonElement? filter = string.IsNullOrWhiteSpace(c.EligibilityFilterJson) ? null : System.Text.Json.JsonDocument.Parse(c.EligibilityFilterJson).RootElement;
        int? fStructure = filter is { } f1 && f1.TryGetProperty("OrganisationStructureId", out var s1) && s1.ValueKind == System.Text.Json.JsonValueKind.Number ? s1.GetInt32() : null;
        int? fType = filter is { } f2 && f2.TryGetProperty("JobTypeId", out var s2) && s2.ValueKind == System.Text.Json.JsonValueKind.Number ? s2.GetInt32() : null;

        var today = DateTime.UtcNow.AddHours(5).Date;
        var jobsQuery = db.Jobs.AsNoTracking().Where(j => j.OrganisationID == actor.OrganisationId && j.JobStateId == SharedConfig.JobStates.APPROVED &&
            j.JoinedDate <= c.PeriodEnd && (j.TerminatedDate == null || j.TerminatedDate > c.PeriodStart));
        if (fStructure is int st) jobsQuery = jobsQuery.Where(j => j.OrganisationStructureId == st);
        if (fType is int jt) jobsQuery = jobsQuery.Where(j => j.JobTypeId == jt);
        var jobs = await jobsQuery.Select(j => new { j.JobId, j.IndividualID, j.OrganisationStructureId, j.JobTypeId }).ToListAsync(ct);
        if (jobs.Count == 0) return TalentActionResult.Fail("No eligible employees were found for this cycle.");

        var structureIds = jobs.Select(j => j.OrganisationStructureId).Distinct().ToArray();
        var supervisors = await db.OrganisationStructureSupervisors.AsNoTracking().Where(s => s.IsValid && s.IsActive && structureIds.Contains(s.OrganisationStructureId)).Select(s => new { s.OrganisationStructureId, s.SupervisorStaffId }).ToListAsync(ct);
        var heads = await db.OrganisationStructureHeadIncharges.AsNoTracking().Where(h => h.IsValid && structureIds.Contains(h.OrganisationStructureId)).Select(h => new { h.OrganisationStructureId, h.IndividualId }).ToListAsync(ct);
        var indIds = jobs.Select(j => j.IndividualID).Distinct().ToArray();
        var teamSup = await (from m in db.TeamStaffs.AsNoTracking().Where(m => m.IsValid && indIds.Contains(m.StaffId) && (m.EndDate == null || m.EndDate >= today))
                             join s in db.TeamStaffs.AsNoTracking().Where(s => s.IsValid && s.IsSuperVisor && (s.EndDate == null || s.EndDate >= today)) on m.TeamId equals s.TeamId
                             select new { Member = m.StaffId, Supervisor = s.StaffId }).Distinct().ToListAsync(ct);

        var snapshot = new List<object>();
        var notified = new HashSet<int>();
        var count = 0;
        foreach (var j in jobs)
        {
            var fw = fws.Where(f => (f.ApplicableOrganisationStructureId == null || f.ApplicableOrganisationStructureId == j.OrganisationStructureId) && (f.ApplicableJobTypeId == null || f.ApplicableJobTypeId == j.JobTypeId))
                .OrderByDescending(f => (f.ApplicableOrganisationStructureId != null ? 2 : 0) + (f.ApplicableJobTypeId != null ? 1 : 0) + (f.ApplicableJobFamilyName != null ? 0 : 0)).ThenBy(f => f.IsDefaultForOrganisation ? 1 : 0).FirstOrDefault() ?? defaultFw;
            var ver = versions.Where(v => v.AssessmentFrameworkId == fw.AssessmentFrameworkId).OrderByDescending(v => v.VersionNumber).FirstOrDefault();
            if (ver is null) continue;
            var ce = new TalentAssessmentCycleEmployee { Cycle = c, OrganisationId = actor.OrganisationId, IndividualId = j.IndividualID, JobId = j.JobId, OrganisationStructureId = j.OrganisationStructureId, AssessmentFrameworkVersionId = ver.AssessmentFrameworkVersionId, CreatedByUserId = actor.UserId };
            db.TalentCycleEmployees.Add(ce);
            var a = new TalentAssessment { AssessmentCycleId = c.AssessmentCycleId, OrganisationId = actor.OrganisationId, IndividualId = j.IndividualID, JobId = j.JobId, OrganisationStructureId = j.OrganisationStructureId,
                AssessmentFrameworkVersionId = ver.AssessmentFrameworkVersionId, Status = TalentAssessmentStatuses.PendingAssessment, CreatedByUserId = actor.UserId };
            db.TalentAssessments.Add(a);
            void Assign(int who, string source, bool perf, bool pot)
            {
                if (who <= 0 || a.Evaluators.Any(e => e.EvaluatorIndividualId == who && e.SourceType == source)) return;
                a.Evaluators.Add(new TalentAssessmentEvaluator { OrganisationId = actor.OrganisationId, EvaluatorIndividualId = who, SourceType = source, CompletesPerformance = perf, CompletesPotential = pot, CreatedByUserId = actor.UserId });
                notified.Add(who);
            }
            var direct = teamSup.Where(t => t.Member == j.IndividualID && t.Supervisor != j.IndividualID).Select(t => t.Supervisor)
                .Concat(supervisors.Where(s => s.OrganisationStructureId == j.OrganisationStructureId && s.SupervisorStaffId != j.IndividualID).Select(s => s.SupervisorStaffId)).Distinct().Take(1).ToList();
            foreach (var d in direct) Assign(d, TalentEvaluatorSources.DirectSupervisor, true, true);
            foreach (var h in heads.Where(h => h.OrganisationStructureId == j.OrganisationStructureId && h.IndividualId != j.IndividualID).Take(1)) Assign(h.IndividualId, TalentEvaluatorSources.HeadOfDepartment, true, true);
            Assign(j.IndividualID, TalentEvaluatorSources.SelfAssessment, true, true);
            notified.Add(j.IndividualID);
            snapshot.Add(new { j.JobId, j.IndividualID, ver.AssessmentFrameworkVersionId, ver.VersionNumber, ver.LowUpperThreshold, ver.HighLowerThreshold, ver.MaxRatingValue });
            count++;
        }
        if (count == 0) return TalentActionResult.Fail("No eligible employee has an applicable assessment framework.");

        c.Status = TalentCycleStatuses.Published; c.PublishedAtUtc = DateTime.UtcNow; c.MatrixConfigurationId = matrix?.MatrixConfigurationId; c.DefaultAssessmentFrameworkVersionId = versions.FirstOrDefault(v => v.AssessmentFrameworkId == defaultFw.AssessmentFrameworkId)?.AssessmentFrameworkVersionId;
        c.SnapshotJson = System.Text.Json.JsonSerializer.Serialize(new { PublishedAtUtc = c.PublishedAtUtc, MatrixConfigurationId = matrix?.MatrixConfigurationId, Employees = snapshot }, Json);
        c.UpdatedAtUtc = DateTime.UtcNow; c.UpdatedByUserId = actor.UserId; c.ConcurrencyVersion++;
        foreach (var who in notified) await NotifyAsync(db, actor.OrganisationId, who, $"Talent assessment cycle '{c.Name}' has been published. Open the application to see your assigned tasks.", "/admin/talent/assessments");
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "CycleSnapshotPublished", "TalentCycle", c.AssessmentCycleId, $"Cycle '{c.Name}' published for {count} employees; framework configuration snapshotted.", null, new AuditPropertyChange("Status", TalentCycleStatuses.Draft, TalentCycleStatuses.Published));
        return TalentActionResult.Ok($"Cycle published with {count} employee assessments. Evaluators and employees were notified.", c.AssessmentCycleId);
    }

    public async Task<TalentActionResult> AdvanceAsync(int cycleId, string targetStatus, string? reason, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        var needed = targetStatus switch { TalentCycleStatuses.Calibration => TalentPermissions.Calibrate, TalentCycleStatuses.Approved => TalentPermissions.Approve, TalentCycleStatuses.Finalised => TalentPermissions.Finalise, _ => TalentPermissions.ManageCycles };
        await RequireAsync(actor, needed, TalentPermissions.ManageCycles);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var c = await db.TalentCycles.SingleOrDefaultAsync(x => x.AssessmentCycleId == cycleId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (c is null) return TalentActionResult.Fail("Cycle not found.");
        var from = Array.IndexOf(Order, c.Status); var to = Array.IndexOf(Order, targetStatus);
        if (to < 0 || from < 0 || to != from + 1) return TalentActionResult.Fail($"A cycle in '{c.Status}' cannot move to '{targetStatus}'.");
        if (targetStatus == TalentCycleStatuses.Finalised && await db.TalentAssessments.AnyAsync(a => a.AssessmentCycleId == cycleId && a.IsValid && a.Status != TalentAssessmentStatuses.Finalised && a.Status != TalentAssessmentStatuses.Acknowledged && a.Status != TalentAssessmentStatuses.Cancelled, ct))
            return TalentActionResult.Fail("All assessments must be finalised or cancelled before the cycle can be finalised.");
        var old = c.Status; c.Status = targetStatus; c.UpdatedAtUtc = DateTime.UtcNow; c.UpdatedByUserId = actor.UserId; c.ConcurrencyVersion++;
        if (targetStatus == TalentCycleStatuses.Finalised) c.FinalisedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "CycleStatusChanged", "TalentCycle", cycleId, $"Cycle '{c.Name}' moved to {targetStatus}.", reason, new AuditPropertyChange("Status", old, targetStatus));
        return TalentActionResult.Ok($"Cycle moved to {targetStatus}.", cycleId);
    }

    public async Task<TalentActionResult> CancelAsync(int cycleId, string reason, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageCycles);
        if (string.IsNullOrWhiteSpace(reason)) return TalentActionResult.Fail("A cancellation reason is required.");
        await using var db = await Factory.CreateDbContextAsync(ct);
        var c = await db.TalentCycles.SingleOrDefaultAsync(x => x.AssessmentCycleId == cycleId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (c is null) return TalentActionResult.Fail("Cycle not found.");
        if (c.Status is TalentCycleStatuses.Finalised or TalentCycleStatuses.Archived or TalentCycleStatuses.Cancelled) return TalentActionResult.Fail("This cycle can no longer be cancelled.");
        var old = c.Status; c.Status = TalentCycleStatuses.Cancelled; c.CancellationReason = reason.Trim(); c.UpdatedAtUtc = DateTime.UtcNow; c.UpdatedByUserId = actor.UserId; c.ConcurrencyVersion++;
        foreach (var a in await db.TalentAssessments.Where(a => a.AssessmentCycleId == cycleId && a.IsValid && a.Status != TalentAssessmentStatuses.Finalised && a.Status != TalentAssessmentStatuses.Acknowledged).ToListAsync(ct))
        { a.Status = TalentAssessmentStatuses.Cancelled; a.UpdatedAtUtc = DateTime.UtcNow; a.ConcurrencyVersion++; }
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "CycleCancelled", "TalentCycle", cycleId, $"Cycle '{c.Name}' cancelled.", reason, new AuditPropertyChange("Status", old, TalentCycleStatuses.Cancelled));
        return TalentActionResult.Ok("Cycle cancelled. Finalised results are preserved.", cycleId);
    }
}
