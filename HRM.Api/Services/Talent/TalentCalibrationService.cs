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

namespace HRM.Services.Talent;

public sealed class TalentCalibrationService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IAuditLogService audit, IActivityLogService activity, TalentAssessmentService assessments)
    : TalentServiceBase(factory, access, audit, activity), ITalentCalibrationService
{
    public async Task<IReadOnlyList<TalentCalibrationAdjustmentDto>> ListAdjustmentsAsync(int cycleId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.Calibrate, TalentPermissions.Approve);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var q = from adj in db.TalentCalibrationAdjustments.AsNoTracking().Where(x => x.OrganisationId == actor.OrganisationId && x.IsValid)
                join a in db.TalentAssessments.AsNoTracking().Where(x => x.AssessmentCycleId == cycleId) on adj.AssessmentId equals a.AssessmentId
                select new { adj, a.IndividualId };
        var rows = await q.OrderByDescending(x => x.adj.ProposedAtUtc).ToListAsync(ct);
        var scope = await VisibleEmployeesAsync(db, actor, rows.Select(r => r.IndividualId), ct);
        rows = [.. rows.Where(r => scope.Organisation || (scope.Scoped?.Contains(r.IndividualId) ?? false))];
        var names = await NamesAsync(db, rows.Select(r => r.IndividualId), ct);
        return rows.Select(r => new TalentCalibrationAdjustmentDto(r.adj.CalibrationAdjustmentId, r.adj.AssessmentId, names.GetValueOrDefault(r.IndividualId) ?? "", r.adj.Dimension, r.adj.AssessmentCriterionId, r.adj.SourceType,
            r.adj.OriginalValue, r.adj.ProposedValue, r.adj.Reason, r.adj.EvidenceReference, r.adj.ApprovalStatus, r.adj.ProposedByIndividualId, r.adj.ProposedAtUtc)).ToList();
    }

    public async Task<TalentActionResult> ProposeAsync(ProposeCalibrationAdjustmentRequest r, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.Calibrate);
        if (string.IsNullOrWhiteSpace(r.Reason) || r.Reason.Trim().Length < 10) return TalentActionResult.Fail("A documented adjustment reason (at least 10 characters) is required.");
        if (string.IsNullOrWhiteSpace(r.EvidenceReference)) return TalentActionResult.Fail("Supporting evidence is required for every calibration adjustment.");
        if (r.Dimension is not (TalentDimensions.Performance or TalentDimensions.Potential)) return TalentActionResult.Fail("Choose Performance or Potential.");
        await using var db = await Factory.CreateDbContextAsync(ct);
        var a = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == r.AssessmentId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (a is null) return TalentActionResult.Fail("Assessment not found.");
        if (!await CanViewEmployeeAsync(db, actor, a.IndividualId, ct)) throw new UnauthorizedAccessException("The employee is outside your organisational scope.");
        if (a.IndividualId == actor.IndividualId) return TalentActionResult.Fail("You cannot calibrate your own assessment.");
        if (a.Status is not (TalentAssessmentStatuses.Submitted or TalentAssessmentStatuses.Calibration)) return TalentActionResult.Fail("Only submitted assessments can be calibrated.");
        var (cfg, version) = await LoadConfigAsync(db, a.AssessmentFrameworkVersionId, ct);

        decimal original;
        if (r.CriterionId is int cid)
        {
            var crit = cfg.Criteria.FirstOrDefault(c => c.CriterionId == cid && c.Dimension == r.Dimension);
            if (crit is null) return TalentActionResult.Fail("The criterion does not belong to this assessment dimension.");
            if (r.ProposedValue < 1 || r.ProposedValue > version.MaxRatingValue) return TalentActionResult.Fail($"Proposed ratings must be between 1 and {version.MaxRatingValue}.");
            var submitted = db.TalentEvaluators.Where(e => e.AssessmentId == a.AssessmentId && e.IsValid && (e.Status == "Submitted" || e.SourceType == TalentEvaluatorSources.SystemEvidence)).Select(e => e.AssessmentEvaluatorId);
            var vals = await db.TalentRatings.AsNoTracking().Where(x => x.AssessmentId == a.AssessmentId && x.AssessmentCriterionId == cid && x.IsValid && x.RatingValue != null && submitted.Contains(x.AssessmentEvaluatorId) &&
                (r.SourceType == null || x.SourceType == r.SourceType)).Select(x => x.RatingValue!.Value).ToListAsync(ct);
            if (vals.Count == 0) return TalentActionResult.Fail("There is no submitted rating to adjust for that criterion/source.");
            original = Math.Round(vals.Average(), 3);
        }
        else
        {
            if (r.ProposedValue < 0 || r.ProposedValue > 100) return TalentActionResult.Fail("Proposed score must be between 0 and 100 percent.");
            original = (r.Dimension == TalentDimensions.Performance ? a.PerformanceScorePercent : a.PotentialScorePercent) ?? -1m;
            if (original < 0) return TalentActionResult.Fail("No calculated score exists yet for that dimension.");
        }
        var session = await db.TalentCalibrationSessions.FirstOrDefaultAsync(s => s.AssessmentCycleId == a.AssessmentCycleId && s.OrganisationId == actor.OrganisationId && s.Status == "Open" && s.IsValid && (r.SessionId == null || s.CalibrationSessionId == r.SessionId), ct);
        if (session is null) { session = new TalentCalibrationSession { AssessmentCycleId = a.AssessmentCycleId, OrganisationId = actor.OrganisationId, Name = "Calibration " + DateTime.UtcNow.ToString("yyyy-MM-dd"), CreatedByUserId = actor.UserId }; db.TalentCalibrationSessions.Add(session); }
        var adj = new TalentCalibrationAdjustment { Session = session, AssessmentId = a.AssessmentId, OrganisationId = actor.OrganisationId, AssessmentCriterionId = r.CriterionId, SourceType = r.SourceType, Dimension = r.Dimension,
            OriginalValue = original, ProposedValue = r.ProposedValue, Reason = r.Reason.Trim(), EvidenceReference = r.EvidenceReference.Trim(), ProposedByIndividualId = actor.IndividualId, CreatedByUserId = actor.UserId };
        db.TalentCalibrationAdjustments.Add(adj);
        var old = a.Status; a.Status = TalentAssessmentStatuses.Calibration; a.ConcurrencyVersion++; a.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "CalibrationAdjustmentProposed", "TalentCalibrationAdjustment", adj.CalibrationAdjustmentId, "Calibration adjustment proposed.", r.Reason,
            new AuditPropertyChange("Value", original, r.ProposedValue), new AuditPropertyChange("Status", old, a.Status));
        return TalentActionResult.Ok("Adjustment proposed. It takes effect only after independent approval; original ratings are preserved.", adj.CalibrationAdjustmentId);
    }

    public async Task<TalentActionResult> DecideAsync(DecideCalibrationAdjustmentRequest r, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.Approve);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var adj = await db.TalentCalibrationAdjustments.SingleOrDefaultAsync(x => x.CalibrationAdjustmentId == r.AdjustmentId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (adj is null) return TalentActionResult.Fail("Adjustment not found.");
        if (adj.ApprovalStatus != "Pending") return TalentActionResult.Fail("This adjustment has already been decided.");
        if (adj.ProposedByIndividualId == actor.IndividualId) return TalentActionResult.Fail("An adjustment must be approved by someone other than its author.");
        var a = await db.TalentAssessments.SingleAsync(x => x.AssessmentId == adj.AssessmentId, ct);
        if (a.IndividualId == actor.IndividualId) return TalentActionResult.Fail("You cannot decide adjustments on your own assessment.");
        if (!await CanViewEmployeeAsync(db, actor, a.IndividualId, ct)) throw new UnauthorizedAccessException("The employee is outside your organisational scope.");
        if (!r.Approve && string.IsNullOrWhiteSpace(r.Comment)) return TalentActionResult.Fail("A comment is required when rejecting an adjustment.");
        adj.ApprovalStatus = r.Approve ? "Approved" : "Rejected"; adj.UpdatedAtUtc = DateTime.UtcNow; adj.UpdatedByUserId = actor.UserId; adj.ConcurrencyVersion++;
        db.TalentCalibrationApprovals.Add(new TalentCalibrationApproval { CalibrationAdjustmentId = adj.CalibrationAdjustmentId, ApproverIndividualId = actor.IndividualId, Decision = adj.ApprovalStatus, Comment = r.Comment?.Trim() });
        await db.SaveChangesAsync(ct);
        if (r.Approve)
        {
            var old = (a.RecommendedBoxNumber, a.PerformanceScorePercent, a.PotentialScorePercent);
            await assessments.RecalculateInternalAsync(db, actor, a, ct);
            await db.SaveChangesAsync(ct);
            await AuditAsync(actor, "MatrixPlacementChanged", "TalentAssessment", a.AssessmentId, "Matrix placement recalculated after approved calibration.", r.Comment,
                new AuditPropertyChange("BoxNumber", old.RecommendedBoxNumber, a.RecommendedBoxNumber), new AuditPropertyChange("PerformanceScore", old.PerformanceScorePercent, a.PerformanceScorePercent), new AuditPropertyChange("PotentialScore", old.PotentialScorePercent, a.PotentialScorePercent));
        }
        await AuditAsync(actor, r.Approve ? "CalibrationAdjustmentApproved" : "CalibrationAdjustmentRejected", "TalentCalibrationAdjustment", adj.CalibrationAdjustmentId, "Calibration adjustment decided.", r.Comment);
        return TalentActionResult.Ok(r.Approve ? "Adjustment approved and placement recalculated." : "Adjustment rejected.", adj.CalibrationAdjustmentId);
    }
}
