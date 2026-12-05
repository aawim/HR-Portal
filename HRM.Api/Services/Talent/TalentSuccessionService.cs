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

/// <summary>Succession planning. A high matrix placement never auto-qualifies anyone; appointments follow Civil Service Commission procedures outside this module.</summary>
public sealed class TalentSuccessionService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IAuditLogService audit, IActivityLogService activity)
    : TalentServiceBase(factory, access, audit, activity), ITalentSuccessionService
{
    public async Task<IReadOnlyList<TalentCriticalPositionDto>> ListAsync(CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageSuccession);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var positions = await db.TalentCriticalPositions.AsNoTracking().Where(c => c.OrganisationId == actor.OrganisationId && c.IsValid && c.IsActive).ToListAsync(ct);
        var posIds = positions.Select(p => p.PositionId).ToArray();
        var posNames = await db.Positions.AsNoTracking().Where(p => posIds.Contains(p.PositionId)).ToDictionaryAsync(p => p.PositionId, p => p.Name, ct);
        var cpIds = positions.Select(p => p.CriticalPositionId).ToArray();
        var plans = await db.TalentSuccessionPlans.AsNoTracking().Where(p => cpIds.Contains(p.CriticalPositionId) && p.IsValid).ToListAsync(ct);
        var planIds = plans.Select(p => p.SuccessionPlanId).ToArray();
        var cands = await db.TalentSuccessionCandidates.AsNoTracking().Where(c => planIds.Contains(c.SuccessionPlanId) && c.IsValid).ToListAsync(ct);
        var inds = cands.Select(c => c.IndividualId).Concat(plans.Where(p => p.CurrentHolderIndividualId != null).Select(p => p.CurrentHolderIndividualId!.Value)).Distinct().ToArray();
        var names = await NamesAsync(db, inds, ct);
        // Latest finalised assessment per candidate (history is preserved; only the latest finalised result is displayed).
        var latest = (await db.TalentAssessments.AsNoTracking().Where(a => a.OrganisationId == actor.OrganisationId && inds.Contains(a.IndividualId) && a.IsValid && (a.Status == TalentAssessmentStatuses.Finalised || a.Status == TalentAssessmentStatuses.Acknowledged))
            .Select(a => new { a.IndividualId, a.FinalisedAtUtc, a.PerformanceScorePercent, a.PotentialScorePercent, a.RecommendedBoxNumber }).ToListAsync(ct))
            .GroupBy(a => a.IndividualId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.FinalisedAtUtc).First());
        return [.. positions.Select(p =>
        {
            var plan = plans.FirstOrDefault(x => x.CriticalPositionId == p.CriticalPositionId);
            var holder = plan?.CurrentHolderIndividualId;
            return new TalentCriticalPositionDto(p.CriticalPositionId, p.PositionId, posNames.GetValueOrDefault(p.PositionId) ?? $"#{p.PositionId}", p.OrganisationStructureId, p.RiskLevel, p.Rationale, holder, holder is int h ? names.GetValueOrDefault(h) : null,
                [.. cands.Where(c => plan != null && c.SuccessionPlanId == plan.SuccessionPlanId).Select(c =>
                {
                    latest.TryGetValue(c.IndividualId, out var l);
                    return new TalentSuccessionCandidateDto(c.SuccessionCandidateId, c.IndividualId, names.GetValueOrDefault(c.IndividualId) ?? "", c.ReadinessStatus, l?.PerformanceScorePercent, l?.PotentialScorePercent, l?.RecommendedBoxNumber,
                        c.CompetencyMatchPercent, c.QualificationMatchPercent, c.DevelopmentRequirements);
                })]);
        })];
    }

    public async Task<TalentActionResult> SaveCriticalPositionAsync(SaveCriticalPositionRequest r, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageSuccession);
        if (r.RiskLevel is not ("Low" or "Medium" or "High" or "Critical")) return TalentActionResult.Fail("Choose a valid risk level.");
        await using var db = await Factory.CreateDbContextAsync(ct);
        if (!await db.Positions.AsNoTracking().AnyAsync(p => p.PositionId == r.PositionId && p.IsActive == true && (p.OrganisationId == actor.OrganisationId || p.IsGlobal), ct)) return TalentActionResult.Fail("The position is not available in your organisation.");
        if (r.CurrentHolderIndividualId is int h && !await db.Jobs.AsNoTracking().AnyAsync(j => j.IndividualID == h && j.OrganisationID == actor.OrganisationId && j.JobStateId == SharedConfig.JobStates.APPROVED && j.TerminatedDate == null, ct)) return TalentActionResult.Fail("The current holder has no active job in your organisation.");
        var cp = await db.TalentCriticalPositions.Include(c => c.Plans).SingleOrDefaultAsync(c => c.OrganisationId == actor.OrganisationId && c.PositionId == r.PositionId && c.IsValid, ct);
        var isNew = cp is null;
        if (cp is null) { cp = new TalentCriticalPosition { OrganisationId = actor.OrganisationId, PositionId = r.PositionId, CreatedByUserId = actor.UserId }; db.TalentCriticalPositions.Add(cp); }
        var old = cp.RiskLevel; cp.OrganisationStructureId = r.OrganisationStructureId; cp.RiskLevel = r.RiskLevel; cp.Rationale = r.Rationale?.Trim(); cp.IsActive = true; cp.ConcurrencyVersion++; cp.UpdatedAtUtc = DateTime.UtcNow;
        var plan = cp.Plans.FirstOrDefault(p => p.IsValid);
        if (plan is null) { plan = new TalentSuccessionPlan { CriticalPosition = cp, OrganisationId = actor.OrganisationId, CreatedByUserId = actor.UserId }; db.TalentSuccessionPlans.Add(plan); }
        plan.CurrentHolderIndividualId = r.CurrentHolderIndividualId;
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, isNew ? "CriticalPositionAdded" : "CriticalPositionUpdated", "TalentCriticalPosition", cp.CriticalPositionId, "Critical position saved.", null, new AuditPropertyChange("RiskLevel", isNew ? null : old, r.RiskLevel));
        return TalentActionResult.Ok("Critical position saved.", cp.CriticalPositionId);
    }

    public async Task<TalentActionResult> SaveCandidateAsync(SaveSuccessionCandidateRequest r, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageSuccession);
        if (!TalentReadinessStatuses.All.Contains(r.ReadinessStatus)) return TalentActionResult.Fail("Choose a valid readiness status.");
        if (r.CompetencyMatchPercent is < 0 or > 100 || r.QualificationMatchPercent is < 0 or > 100) return TalentActionResult.Fail("Match percentages must be between 0 and 100.");
        await using var db = await Factory.CreateDbContextAsync(ct);
        var plan = await db.TalentSuccessionPlans.SingleOrDefaultAsync(p => p.CriticalPositionId == r.CriticalPositionId && p.OrganisationId == actor.OrganisationId && p.IsValid, ct);
        if (plan is null) return TalentActionResult.Fail("Critical position not found.");
        if (!await CanViewEmployeeAsync(db, actor, r.IndividualId, ct)) throw new UnauthorizedAccessException("The employee is outside your organisational scope.");
        if (plan.CurrentHolderIndividualId == r.IndividualId) return TalentActionResult.Fail("The current holder cannot be nominated as their own successor.");
        var cand = await db.TalentSuccessionCandidates.SingleOrDefaultAsync(c => c.SuccessionPlanId == plan.SuccessionPlanId && c.IndividualId == r.IndividualId && c.IsValid, ct);
        var isNew = cand is null; var oldStatus = cand?.ReadinessStatus;
        if (cand is null) { cand = new TalentSuccessionCandidate { SuccessionPlanId = plan.SuccessionPlanId, OrganisationId = actor.OrganisationId, IndividualId = r.IndividualId, CreatedByUserId = actor.UserId }; db.TalentSuccessionCandidates.Add(cand); }
        cand.ReadinessStatus = r.ReadinessStatus; cand.CompetencyMatchPercent = r.CompetencyMatchPercent; cand.QualificationMatchPercent = r.QualificationMatchPercent; cand.DevelopmentRequirements = r.DevelopmentRequirements?.Trim(); cand.UpdatedAtUtc = DateTime.UtcNow; cand.ConcurrencyVersion++;
        var latest = await db.TalentAssessments.AsNoTracking().Where(a => a.IndividualId == r.IndividualId && a.OrganisationId == actor.OrganisationId && a.IsValid && (a.Status == TalentAssessmentStatuses.Finalised || a.Status == TalentAssessmentStatuses.Acknowledged)).OrderByDescending(a => a.FinalisedAtUtc).Select(a => (int?)a.AssessmentId).FirstOrDefaultAsync(ct);
        await db.SaveChangesAsync(ct);
        db.TalentReadinessAssessments.Add(new TalentSuccessionReadinessAssessment { SuccessionCandidateId = cand.SuccessionCandidateId, OrganisationId = actor.OrganisationId, ReadinessStatus = r.ReadinessStatus, AssessmentId = latest, Rationale = r.Rationale?.Trim(), AssessedByIndividualId = actor.IndividualId });
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, isNew ? "SuccessionCandidateAdded" : "SuccessionCandidateUpdated", "TalentSuccessionCandidate", cand.SuccessionCandidateId, "Succession candidate saved.", r.Rationale, new AuditPropertyChange("Readiness", oldStatus, r.ReadinessStatus));
        return TalentActionResult.Ok("Candidate saved. Appointment decisions remain subject to Civil Service Commission procedures.", cand.SuccessionCandidateId);
    }

    public async Task<TalentActionResult> RemoveCandidateAsync(int candidateId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageSuccession);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var c = await db.TalentSuccessionCandidates.SingleOrDefaultAsync(x => x.SuccessionCandidateId == candidateId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (c is null) return TalentActionResult.Fail("Candidate not found.");
        c.IsValid = false; c.UpdatedAtUtc = DateTime.UtcNow; c.ConcurrencyVersion++;
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "SuccessionCandidateRemoved", "TalentSuccessionCandidate", candidateId, "Succession candidate removed (history retained).");
        return TalentActionResult.Ok("Candidate removed from the plan.", candidateId);
    }
}
