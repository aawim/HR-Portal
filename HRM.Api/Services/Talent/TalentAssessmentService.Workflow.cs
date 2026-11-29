using HRM.AuditLogs.Models;
using HRM.Models;
using HRM.TalentManagement.Application.Contracts;
using HRM.TalentManagement.Domain.Constants;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services.Talent;

public sealed partial class TalentAssessmentService
{
    private static int RatingFromRatio(decimal ratio, decimal[] cuts) => ratio >= cuts[0] ? 5 : ratio >= cuts[1] ? 4 : ratio >= cuts[2] ? 3 : ratio >= cuts[3] ? 2 : 1;

    /// <summary>Collects source-referenced system evidence. Only suggests a rating when enough real data exists; never fabricates ratings.</summary>
    public async Task<TalentActionResult> CollectEvidenceAsync(int assessmentId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageCycles, TalentPermissions.Calibrate, TalentPermissions.SubmitAssessment);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var a = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (a is null) return TalentActionResult.Fail("Assessment not found.");
        if (!PreApproval.Contains(a.Status)) return TalentActionResult.Fail("Evidence cannot be collected for approved or finalised assessments.");
        var (allowed, isEval, _, privileged) = await AccessAsync(db, actor, a, ct);
        if (!allowed && !privileged) throw new UnauthorizedAccessException("You are not authorised to collect evidence for this assessment.");
        var n = await CollectInternalAsync(db, actor.UserId, a, ct);
        await db.SaveChangesAsync(ct);
        return TalentActionResult.Ok($"{n} evidence item(s) collected from existing DHR records.", assessmentId);
    }

    internal async Task<int> CollectInternalAsync(HrmTeContext db, int userId, TalentAssessment a, CancellationToken ct)
    {
        var cycle = await db.TalentCycles.AsNoTracking().SingleAsync(c => c.AssessmentCycleId == a.AssessmentCycleId, ct);
        var codes = await db.TalentCriteria.AsNoTracking().Where(c => c.AssessmentFrameworkVersionId == a.AssessmentFrameworkVersionId && c.IsValid).ToDictionaryAsync(c => c.Code, c => c.AssessmentCriterionId, ct);
        var existing = await db.TalentEvidence.Where(e => e.AssessmentId == a.AssessmentId && e.IsSystemGenerated && e.IsValid).ToListAsync(ct);
        var produced = new List<(string Module, string Reference, int? Criterion, string Summary, decimal? Suggested, string? Context)>();
        int? Id(string code) => codes.TryGetValue(code, out var v) ? v : null;
        var from = cycle.PeriodStart; var to = cycle.PeriodEnd.Date.AddDays(1);

        // Project & Task delivery: priority-weighted on-time ratio (never raw counts), minimum 3 completed tasks.
        var tasks = await db.ProjectTasks.AsNoTracking().Where(t => t.AssignedStaffId == a.IndividualId && t.Status != "Parked" && ((t.ActualCompletionDate != null && t.ActualCompletionDate >= from && t.ActualCompletionDate < to) ||
            (t.ActualCompletionDate == null && t.ExpectedEndDate != null && t.ExpectedEndDate < to && t.ExpectedEndDate >= from))).ToListAsync(ct);
        int W(string p) => p switch { "Critical" => 4, "High" => 3, "Medium" => 2, _ => 1 };
        var done = tasks.Where(t => t.ActualCompletionDate != null).ToList();
        if (tasks.Count > 0)
        {
            var total = tasks.Sum(t => W(t.Priority));
            var onTime = done.Where(t => t.ExpectedEndDate == null || t.ActualCompletionDate!.Value.Date <= t.ExpectedEndDate.Value.Date).Sum(t => W(t.Priority));
            var ratio = total == 0 ? 0m : (decimal)onTime / total;
            var enough = done.Count >= 3;
            produced.Add(("Task", $"tasks:{a.IndividualId}:{from:yyyyMMdd}-{cycle.PeriodEnd:yyyyMMdd}", Id("PERF_DELIVERY") ?? Id("DEV_DELIVERY") ?? Id("ADM_EFFICIENCY"),
                $"{done.Count} completed and {tasks.Count - done.Count} outstanding assigned task(s) in the period; priority-weighted on-time delivery {ratio:P0}." + (enough ? "" : " Fewer than 3 completed tasks: no rating suggested."),
                enough ? RatingFromRatio(ratio, [0.95m, 0.85m, 0.70m, 0.50m]) : null, "Weighted by task priority; parked tasks excluded."));
        }
        // Previous finalised staff evaluations (existing EV_Evaluations): reused as supporting evidence, not duplicated.
        var ev = await db.Evaluations.AsNoTracking().Where(e => e.StaffId == a.IndividualId && e.OrganisationId == a.OrganisationId && (e.Status == "Finalised" || e.Status == "Acknowledged") && e.EvaluationDate >= from && e.EvaluationDate < to)
            .OrderByDescending(e => e.EvaluationDate).FirstOrDefaultAsync(ct);
        if (ev is not null)
            produced.Add(("Evaluation", $"EV_Evaluations:{ev.EvaluationId}", Id("PERF_KPI") ?? Id("DEV_QUALITY"), $"Finalised staff evaluation '{ev.Period}' with overall rating {ev.OverallRating:0.0}/5.", Math.Clamp(Math.Round(ev.OverallRating, 1), 1m, 5m), "Prior evaluation reused as evidence."));
        // Attendance reliability: approved leave, official duty and manual overrides are excluded; overtime is never rewarded.
        var obligations = await db.AttendanceObligations.AsNoTracking().Where(o => o.IndividualId == a.IndividualId && o.OrganisationId == a.OrganisationId && o.WorkDate >= from && o.WorkDate < to && o.ObligationType == "Official").Select(o => new { o.WorkDate, o.ObligationState }).ToListAsync(ct);
        if (obligations.Count > 0)
        {
            var leaves = await db.Leaves.AsNoTracking().Where(l => l.JobId == a.JobId && l.LeaveStateId == 4 && l.ToDate >= from && l.FromDate < to).Select(l => new { l.FromDate, l.ToDate }).ToListAsync(ct);
            var counted = obligations.Where(o => !leaves.Any(l => o.WorkDate >= l.FromDate.Date && o.WorkDate <= l.ToDate.Date) && o.ObligationState != "NotStarted").ToList();
            var ok = counted.Count(o => o.ObligationState is "Completed" or "Late");
            var enough = counted.Count >= 10; var ratio = counted.Count == 0 ? 0m : (decimal)ok / counted.Count;
            produced.Add(("Attendance", $"AR_AttendanceObligations:{a.IndividualId}:{from:yyyyMMdd}-{cycle.PeriodEnd:yyyyMMdd}", Id("PERF_RELIABILITY") ?? Id("ADM_RELIABILITY") ?? Id("MED_RELIABILITY"),
                $"{ok} of {counted.Count} reconciled scheduled day(s) completed after excluding approved leave and official duty." + (enough ? "" : " Fewer than 10 days: no rating suggested."),
                enough ? RatingFromRatio(ratio, [0.98m, 0.95m, 0.90m, 0.80m]) : null, "Approved leave, medical/parental leave and official duty excluded; overtime not rewarded."));
        }
        // Previous finalised talent assessment (history).
        var prev = await db.TalentAssessments.AsNoTracking().Where(p => p.IndividualId == a.IndividualId && p.OrganisationId == a.OrganisationId && p.AssessmentCycleId != a.AssessmentCycleId && p.IsValid && (p.Status == TalentAssessmentStatuses.Finalised || p.Status == TalentAssessmentStatuses.Acknowledged))
            .OrderByDescending(p => p.FinalisedAtUtc).FirstOrDefaultAsync(ct);
        if (prev is not null) produced.Add(("TalentHistory", $"TL_Assessments:{prev.AssessmentId}", null, "A previous finalised talent assessment exists for this employee (see history).", null, "Reference only; not used in scoring."));

        foreach (var p in produced)
        {
            var row = existing.FirstOrDefault(e => e.SourceModule == p.Module && e.SourceReference == p.Reference);
            if (row is null) { row = new TalentAssessmentEvidence { AssessmentId = a.AssessmentId, OrganisationId = a.OrganisationId, SourceModule = p.Module, SourceReference = p.Reference, IsSystemGenerated = true, CreatedByUserId = userId }; db.TalentEvidence.Add(row); }
            row.AssessmentCriterionId = p.Criterion; row.Summary = p.Summary; row.SuggestedRatingValue = p.Suggested; row.IsContextAdjusted = p.Context != null; row.ContextNote = p.Context; row.CollectedAtUtc = DateTime.UtcNow; row.UpdatedAtUtc = DateTime.UtcNow; row.ConcurrencyVersion++;
        }
        foreach (var stale in existing.Where(e => !produced.Any(p => p.Module == e.SourceModule && p.Reference == e.SourceReference))) stale.IsValid = false;

        // System evidence is an evaluator source; its ratings mirror suggestions that exist. No suggestion means no rating (not zero).
        var sys = await db.TalentEvaluators.SingleOrDefaultAsync(e => e.AssessmentId == a.AssessmentId && e.SourceType == TalentEvaluatorSources.SystemEvidence && e.IsValid, ct);
        if (sys is null) { sys = new TalentAssessmentEvaluator { AssessmentId = a.AssessmentId, OrganisationId = a.OrganisationId, EvaluatorIndividualId = 0, SourceType = TalentEvaluatorSources.SystemEvidence, CompletesPotential = false, Status = "Submitted", SubmittedAtUtc = DateTime.UtcNow, CreatedByUserId = userId }; db.TalentEvaluators.Add(sys); await db.SaveChangesAsync(ct); }
        var sysRatings = await db.TalentRatings.Where(r => r.AssessmentEvaluatorId == sys.AssessmentEvaluatorId && r.IsValid).ToListAsync(ct);
        foreach (var r in sysRatings) r.IsValid = false;
        foreach (var g in produced.Where(p => p.Criterion != null && p.Suggested != null).GroupBy(p => p.Criterion!.Value))
            db.TalentRatings.Add(new TalentAssessmentRating { AssessmentId = a.AssessmentId, AssessmentEvaluatorId = sys.AssessmentEvaluatorId, AssessmentCriterionId = g.Key, SourceType = TalentEvaluatorSources.SystemEvidence,
                RatingState = TalentRatingStates.Rated, RatingValue = Math.Round(g.Average(x => x.Suggested!.Value), 1), Comment = "System-suggested from source records.", EvidenceReference = string.Join("; ", g.Select(x => x.Reference)), CreatedByUserId = userId });
        return produced.Count;
    }

    public async Task<TalentActionResult> ApproveAsync(int assessmentId, string? comment, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.Approve);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var a = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (a is null) return TalentActionResult.Fail("Assessment not found.");
        if (!await CanViewEmployeeAsync(db, actor, a.IndividualId, ct)) throw new UnauthorizedAccessException("The employee is outside your organisational scope.");
        if (a.IndividualId == actor.IndividualId) return TalentActionResult.Fail("You cannot approve your own assessment.");
        if (a.Status is not (TalentAssessmentStatuses.Submitted or TalentAssessmentStatuses.Calibration or TalentAssessmentStatuses.PendingApproval)) return TalentActionResult.Fail("Only submitted or calibrated assessments can be approved.");
        if (await db.TalentCalibrationAdjustments.AnyAsync(x => x.AssessmentId == assessmentId && x.ApprovalStatus == "Pending" && x.IsValid, ct)) return TalentActionResult.Fail("Resolve pending calibration adjustments before approval.");
        if (a.PerformanceScorePercent is null || a.PotentialScorePercent is null || a.RecommendedBoxNumber is null) return TalentActionResult.Fail("Mandatory assessment requirements are not satisfied; the assessment cannot be approved.");
        var old = a.Status; a.Status = TalentAssessmentStatuses.Approved; a.UpdatedAtUtc = DateTime.UtcNow; a.UpdatedByUserId = actor.UserId; a.ConcurrencyVersion++;
        var p = await db.TalentPlacements.SingleOrDefaultAsync(x => x.AssessmentCycleId == a.AssessmentCycleId && x.IndividualId == a.IndividualId && x.JobId == a.JobId && x.IsActive && x.IsValid, ct);
        if (p is not null) { p.IsApproved = true; p.UpdatedAtUtc = DateTime.UtcNow; }
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "AssessmentApproved", "TalentAssessment", assessmentId, "Talent assessment approved.", comment, new AuditPropertyChange("Status", old, a.Status));
        return TalentActionResult.Ok("Assessment approved. It can now be finalised.", assessmentId);
    }

    public async Task<TalentActionResult> FinaliseAsync(int assessmentId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.Finalise);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var a = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (a is null) return TalentActionResult.Fail("Assessment not found.");
        if (!await CanViewEmployeeAsync(db, actor, a.IndividualId, ct)) throw new UnauthorizedAccessException("The employee is outside your organisational scope.");
        if (a.Status != TalentAssessmentStatuses.Approved) return TalentActionResult.Fail("Only approved assessments can be finalised.");
        if (a.IndividualId == actor.IndividualId) return TalentActionResult.Fail("You cannot finalise your own assessment.");
        a.Status = TalentAssessmentStatuses.Finalised; a.FinalisedAtUtc = DateTime.UtcNow; a.FinalisedByUserId = actor.UserId; a.UpdatedAtUtc = DateTime.UtcNow; a.UpdatedByUserId = actor.UserId; a.ConcurrencyVersion++;
        var p = await db.TalentPlacements.SingleOrDefaultAsync(x => x.AssessmentCycleId == a.AssessmentCycleId && x.IndividualId == a.IndividualId && x.JobId == a.JobId && x.IsActive && x.IsValid, ct);
        if (p is null) return TalentActionResult.Fail("No matrix placement exists for this assessment.");
        var prevBox = p.BoxNumber; p.IsApproved = true; p.IsFinal = true; p.UpdatedAtUtc = DateTime.UtcNow; p.ConcurrencyVersion++;
        await NotifyAsync(db, actor.OrganisationId, a.IndividualId, "Your talent assessment has been finalised. Open the application to view and acknowledge it.", "/online/talent");
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "AssessmentFinalised", "TalentAssessment", assessmentId, "Talent assessment finalised and matrix placement locked.", null, new AuditPropertyChange("MatrixBox", null, prevBox));
        return TalentActionResult.Ok("Assessment finalised. A development plan can now be created.", assessmentId);
    }

    public async Task<TalentActionResult> ReopenAsync(int assessmentId, string reason, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.Reopen);
        if (string.IsNullOrWhiteSpace(reason)) return TalentActionResult.Fail("A reason is required to reopen an assessment.");
        await using var db = await Factory.CreateDbContextAsync(ct);
        var a = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (a is null) return TalentActionResult.Fail("Assessment not found.");
        if (!await CanViewEmployeeAsync(db, actor, a.IndividualId, ct)) throw new UnauthorizedAccessException("The employee is outside your organisational scope.");
        if (a.Status is TalentAssessmentStatuses.Cancelled or TalentAssessmentStatuses.Reopened or TalentAssessmentStatuses.PendingAssessment or TalentAssessmentStatuses.Draft or TalentAssessmentStatuses.InProgress) return TalentActionResult.Fail("This assessment is already open.");
        var old = a.Status; a.Status = TalentAssessmentStatuses.Reopened; a.FinalisedAtUtc = null; a.AcknowledgedAtUtc = null; a.UpdatedAtUtc = DateTime.UtcNow; a.UpdatedByUserId = actor.UserId; a.ConcurrencyVersion++;
        foreach (var e in await db.TalentEvaluators.Where(e => e.AssessmentId == assessmentId && e.IsValid && e.SourceType != TalentEvaluatorSources.SystemEvidence && e.Status == "Submitted").ToListAsync(ct)) { e.Status = "Draft"; e.ConcurrencyVersion++; }
        var p = await db.TalentPlacements.SingleOrDefaultAsync(x => x.AssessmentCycleId == a.AssessmentCycleId && x.IndividualId == a.IndividualId && x.JobId == a.JobId && x.IsActive && x.IsValid, ct);
        if (p is not null) { p.IsFinal = false; p.IsApproved = false; p.ConcurrencyVersion++; }
        await NotifyAsync(db, actor.OrganisationId, a.IndividualId, "A talent assessment was reopened for revision.", "/online/talent");
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "AssessmentReopened", "TalentAssessment", assessmentId, "Talent assessment reopened; prior score snapshots retained.", reason, new AuditPropertyChange("Status", old, a.Status));
        return TalentActionResult.Ok("Assessment reopened. Previous scores remain in history.", assessmentId);
    }

    public async Task<TalentActionResult> AcknowledgeAsync(int assessmentId, string? comment, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await using var db = await Factory.CreateDbContextAsync(ct);
        var a = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (a is null || a.IndividualId != actor.IndividualId) throw new UnauthorizedAccessException("Only the assessed employee can acknowledge this assessment.");
        if (a.Status != TalentAssessmentStatuses.Finalised) return TalentActionResult.Fail("Only finalised assessments can be acknowledged.");
        a.Status = TalentAssessmentStatuses.Acknowledged; a.AcknowledgedAtUtc = DateTime.UtcNow; a.EmployeeAcknowledgementComment = comment?.Trim(); a.ConcurrencyVersion++;
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "AssessmentAcknowledged", "TalentAssessment", assessmentId, "Employee acknowledged finalised talent assessment.");
        return TalentActionResult.Ok("Assessment acknowledged.", assessmentId);
    }

    public async Task<TalentEmployeeProfileDto?> GetEmployeeProfileAsync(int individualId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await using var db = await Factory.CreateDbContextAsync(ct);
        var self = individualId == actor.IndividualId;
        if (self ? !await actor.HasAsync(TalentPermissions.ViewOwn) : !await CanViewEmployeeAsync(db, actor, individualId, ct)) throw new UnauthorizedAccessException("You are not authorised to view this talent profile.");
        var q = db.TalentAssessments.AsNoTracking().Where(a => a.OrganisationId == actor.OrganisationId && a.IndividualId == individualId && a.IsValid && a.Status != TalentAssessmentStatuses.Cancelled);
        // Employees see only finalised results; managers see only finalised results in profiles too (in-progress data stays in the assessment workspace).
        q = q.Where(a => a.Status == TalentAssessmentStatuses.Finalised || a.Status == TalentAssessmentStatuses.Acknowledged);
        var rows = await q.OrderByDescending(a => a.FinalisedAtUtc).Take(12).ToListAsync(ct);
        var items = await TalentProjection.EnrichAsync(db, actor.OrganisationId, rows, ct);
        var names = await NamesAsync(db, [individualId], ct);
        var cycles = await db.TalentCycles.AsNoTracking().Where(c => rows.Select(r => r.AssessmentCycleId).Contains(c.AssessmentCycleId)).ToListAsync(ct);
        var trend = rows.Where(r => r.PerformanceScorePercent != null && r.PotentialScorePercent != null).OrderBy(r => r.FinalisedAtUtc).Select(r => { var c = cycles.First(x => x.AssessmentCycleId == r.AssessmentCycleId); return new TalentTrendPointDto(c.Name, c.PeriodEnd, r.PerformanceScorePercent!.Value, r.PotentialScorePercent!.Value, 1); }).ToList();
        var cur = rows.FirstOrDefault(); var prev = rows.Skip(1).FirstOrDefault();
        var aspiration = (await db.TalentAssessments.AsNoTracking().Where(a => a.IndividualId == individualId && a.CareerAspiration != null && a.OrganisationId == actor.OrganisationId).OrderByDescending(a => a.AssessmentId).Select(a => a.CareerAspiration).FirstOrDefaultAsync(ct));
        var canSucc = await actor.HasAsync(TalentPermissions.ManageSuccession);
        string? readiness = canSucc ? await db.TalentSuccessionCandidates.AsNoTracking().Where(c => c.IndividualId == individualId && c.OrganisationId == actor.OrganisationId && c.IsValid).Select(c => c.ReadinessStatus).FirstOrDefaultAsync(ct) : null;
        var plans = await new TalentDevelopmentService(Factory, Access, Audit, Activity).ListForProfileAsync(db, actor, individualId, ct);
        return new TalentEmployeeProfileDto(individualId, names.GetValueOrDefault(individualId) ?? "", cur?.RecommendedBoxNumber, cur?.RecommendedBoxNumber is int b ? BoxName(b) : null, cur?.PerformanceScorePercent, cur?.PotentialScorePercent, prev?.RecommendedBoxNumber, items, trend, plans, aspiration, canSucc, readiness);
    }
}
