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

public sealed class TalentDevelopmentService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IAuditLogService audit, IActivityLogService activity)
    : TalentServiceBase(factory, access, audit, activity), ITalentDevelopmentService
{
    internal async Task<List<TalentDevelopmentPlanDto>> ListForProfileAsync(HrmTeContext db, TalentActor actor, int individualId, CancellationToken ct)
    {
        var plans = await db.TalentDevelopmentPlans.AsNoTracking().Include(p => p.Objectives.Where(o => o.IsValid)).ThenInclude(o => o.Actions.Where(x => x.IsValid))
            .Where(p => p.OrganisationId == actor.OrganisationId && p.IndividualId == individualId && p.IsValid && p.Status != "Cancelled").OrderByDescending(p => p.DevelopmentPlanId).ToListAsync(ct);
        // Employees only see approved (active/completed) plans; unapproved suggestions stay with HR/supervisors.
        if (individualId == actor.IndividualId && !await actor.HasAsync(TalentPermissions.ManageDevelopmentPlans)) plans = [.. plans.Where(p => p.Status is "Active" or "Completed")];
        var names = await NamesAsync(db, [individualId], ct);
        return [.. plans.Select(p => new TalentDevelopmentPlanDto(p.DevelopmentPlanId, p.IndividualId, names.GetValueOrDefault(p.IndividualId) ?? "", p.AssessmentId, p.BoxNumber, p.Status, p.StartDate, p.TargetCompletionDate, p.NextReviewDate,
            p.ProgressPercent, p.CareerPathway, p.MentorIndividualId, p.ResponsibleSupervisorIndividualId, p.IsAiAssisted,
            p.Objectives.Select(o => new TalentDevelopmentObjectiveDto(o.DevelopmentObjectiveId, o.Objective, o.RequiredCompetency, o.SuccessCriteria, o.ProgressPercent, o.Status,
                o.Actions.Select(x => new TalentDevelopmentActionDto(x.DevelopmentActionId, x.Action, x.ActionType, x.TargetDate, x.ProgressPercent, x.Status, x.CompletionEvidence)).ToList())).ToList()))];
    }

    public async Task<IReadOnlyList<TalentDevelopmentPlanDto>> ListAsync(int? individualId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await using var db = await Factory.CreateDbContextAsync(ct);
        if (individualId is int one)
        {
            if (one == actor.IndividualId ? !await actor.HasAsync(TalentPermissions.ViewOwn) : !await CanViewEmployeeAsync(db, actor, one, ct) || !(await actor.HasAsync(TalentPermissions.ManageDevelopmentPlans) || await actor.HasAsync(TalentPermissions.ViewTeam) || await actor.HasAsync(TalentPermissions.ViewDepartment) || await actor.HasAsync(TalentPermissions.ViewOrganisation)))
                throw new UnauthorizedAccessException("You are not authorised to view these development plans.");
            return await ListForProfileAsync(db, actor, one, ct);
        }
        await RequireAsync(actor, TalentPermissions.ManageDevelopmentPlans, TalentPermissions.ViewOrganisation, TalentPermissions.ViewDepartment, TalentPermissions.ViewTeam);
        var q = db.TalentDevelopmentPlans.AsNoTracking().Include(p => p.Objectives.Where(o => o.IsValid)).ThenInclude(o => o.Actions.Where(x => x.IsValid))
            .Where(p => p.OrganisationId == actor.OrganisationId && p.IsValid && p.Status != "Cancelled");
        var candidates = await q.Select(p => p.IndividualId).Distinct().ToListAsync(ct);
        var (all, scoped) = await VisibleEmployeesAsync(db, actor, candidates, ct);
        var scope = scoped ?? [];
        var rows = await (all ? q : q.Where(p => scope.Contains(p.IndividualId))).OrderByDescending(p => p.DevelopmentPlanId).Take(200).ToListAsync(ct);
        var names = await NamesAsync(db, rows.Select(p => p.IndividualId), ct);
        return [.. rows.Select(p => new TalentDevelopmentPlanDto(p.DevelopmentPlanId, p.IndividualId, names.GetValueOrDefault(p.IndividualId) ?? "", p.AssessmentId, p.BoxNumber, p.Status, p.StartDate, p.TargetCompletionDate, p.NextReviewDate, p.ProgressPercent,
            p.CareerPathway, p.MentorIndividualId, p.ResponsibleSupervisorIndividualId, p.IsAiAssisted,
            p.Objectives.Select(o => new TalentDevelopmentObjectiveDto(o.DevelopmentObjectiveId, o.Objective, o.RequiredCompetency, o.SuccessCriteria, o.ProgressPercent, o.Status,
                o.Actions.Select(x => new TalentDevelopmentActionDto(x.DevelopmentActionId, x.Action, x.ActionType, x.TargetDate, x.ProgressPercent, x.Status, x.CompletionEvidence)).ToList())).ToList()))];
    }

    /// <summary>Rule-based suggestions from the placement box and weakest criteria. Suggestions are never saved automatically and always need human review.</summary>
    public async Task<IReadOnlyList<TalentDevelopmentObjectiveDto>> SuggestAsync(int assessmentId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageDevelopmentPlans);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var a = await db.TalentAssessments.AsNoTracking().SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (a is null || a.RecommendedBoxNumber is null) return [];
        if (!await CanViewEmployeeAsync(db, actor, a.IndividualId, ct)) throw new UnauthorizedAccessException("The employee is outside your organisational scope.");
        var box = TalentDefaults.MatrixBoxes.First(b => b.BoxNumber == a.RecommendedBoxNumber);
        var cat = await db.TalentMatrixCategories.AsNoTracking().Where(c => c.OrganisationId == actor.OrganisationId && c.BoxNumber == box.BoxNumber && c.IsValid).OrderByDescending(c => c.MatrixConfigurationId).FirstOrDefaultAsync(ct);
        var recs = box.DefaultDevelopmentRecommendations.ToList();
        try { var custom = cat is null ? null : System.Text.Json.JsonSerializer.Deserialize<List<string>>(cat.RecommendedActionsJson); if (custom is { Count: > 0 }) recs = custom; } catch { }
        var i = 0;
        var result = recs.Select(x => new TalentDevelopmentObjectiveDto(--i, x, null, "Reviewed with supervisor at the next review date.", 0, "Suggested", [new(i, x, "Coaching", null, 0, "NotStarted", null)])).ToList();
        // Gap-driven suggestions: lowest source-weighted criteria from the latest original snapshot.
        var snap = await db.TalentScoreSnapshots.AsNoTracking().Where(s => s.AssessmentId == assessmentId && !s.IsCalibrated).OrderByDescending(s => s.CalculatedAtUtc).FirstOrDefaultAsync(ct);
        if (snap is not null)
        {
            try
            {
                var items = System.Text.Json.JsonSerializer.Deserialize<List<System.Text.Json.JsonElement>>(snap.CriterionBreakdownJson) ?? [];
                foreach (var gap in items.Where(e => e.TryGetProperty("sourceWeightedRating", out var v) && v.ValueKind == System.Text.Json.JsonValueKind.Number && v.GetDecimal() < 3m).Take(3))
                    result.Add(new(--i, $"Close the competency gap in {gap.GetProperty("code").GetString()}.", gap.GetProperty("code").GetString(), "Rating reaches 'Meets Expectations' at the next review.", 0, "Suggested", [new(i, "Targeted training or mentoring", "Training", null, 0, "NotStarted", null)]));
            }
            catch { }
        }
        return result;
    }

    public async Task<TalentActionResult> SaveAsync(SaveDevelopmentPlanRequest r, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageDevelopmentPlans);
        if (r.Objectives.Count == 0 || r.Objectives.Any(o => string.IsNullOrWhiteSpace(o.Objective))) return TalentActionResult.Fail("Add at least one objective with a description.");
        if (r.TargetCompletionDate < r.StartDate) return TalentActionResult.Fail("Target completion cannot be before the start date.");
        await using var db = await Factory.CreateDbContextAsync(ct);
        if (!await CanViewEmployeeAsync(db, actor, r.IndividualId, ct)) throw new UnauthorizedAccessException("The employee is outside your organisational scope.");
        TalentAssessment? a = null;
        if (r.AssessmentId is int aid)
        {
            a = await db.TalentAssessments.AsNoTracking().SingleOrDefaultAsync(x => x.AssessmentId == aid && x.OrganisationId == actor.OrganisationId && x.IndividualId == r.IndividualId && x.IsValid, ct);
            if (a is null) return TalentActionResult.Fail("The referenced assessment does not belong to this employee.");
        }
        TalentDevelopmentPlan plan;
        if (r.PlanId is int pid)
        {
            plan = await db.TalentDevelopmentPlans.Include(p => p.Objectives).ThenInclude(o => o.Actions).SingleOrDefaultAsync(p => p.DevelopmentPlanId == pid && p.OrganisationId == actor.OrganisationId && p.IsValid, ct) ?? throw new InvalidOperationException("Plan not found.");
            if (plan.ConcurrencyVersion != r.ConcurrencyVersion) return TalentActionResult.Fail("This plan was changed by someone else. Reload and try again.");
            if (plan.Status is "Completed" or "Cancelled") return TalentActionResult.Fail("Completed or cancelled plans cannot be edited.");
            foreach (var o in plan.Objectives.Where(o => o.IsValid)) { o.IsValid = false; foreach (var x in o.Actions) x.IsValid = false; }
            plan.ConcurrencyVersion++; plan.UpdatedAtUtc = DateTime.UtcNow; plan.UpdatedByUserId = actor.UserId; if (plan.Status == "Active") plan.Status = "Suggested"; // changes require re-approval
        }
        else
        {
            plan = new TalentDevelopmentPlan { OrganisationId = actor.OrganisationId, IndividualId = r.IndividualId, CreatedByUserId = actor.UserId };
            db.TalentDevelopmentPlans.Add(plan);
        }
        plan.JobId = a?.JobId ?? plan.JobId; plan.AssessmentId = r.AssessmentId; plan.BoxNumber = a?.RecommendedBoxNumber ?? plan.BoxNumber; plan.MentorIndividualId = r.MentorIndividualId; plan.CareerPathway = r.CareerPathway;
        plan.ResponsibleSupervisorIndividualId ??= actor.IndividualId; plan.StartDate = r.StartDate.Date; plan.TargetCompletionDate = r.TargetCompletionDate?.Date; plan.NextReviewDate = r.NextReviewDate?.Date;
        foreach (var o in r.Objectives)
        {
            var obj = new TalentDevelopmentObjective { Plan = plan, Objective = o.Objective.Trim(), RequiredCompetency = o.RequiredCompetency, SuccessCriteria = o.SuccessCriteria, CreatedByUserId = actor.UserId };
            db.TalentDevelopmentObjectives.Add(obj);
            foreach (var x in o.Actions.Where(x => !string.IsNullOrWhiteSpace(x.Action)))
                db.TalentDevelopmentActions.Add(new TalentDevelopmentAction { Objective = obj, Action = x.Action.Trim(), ActionType = x.ActionType, TargetDate = x.TargetDate?.Date, StartDate = plan.StartDate, CreatedByUserId = actor.UserId });
        }
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, r.PlanId is null ? "DevelopmentPlanCreated" : "DevelopmentPlanUpdated", "TalentDevelopmentPlan", plan.DevelopmentPlanId, "Individual development plan saved; awaiting approval.");
        return TalentActionResult.Ok("Development plan saved. It must be approved by authorised personnel before it becomes active.", plan.DevelopmentPlanId);
    }

    public async Task<TalentActionResult> ApproveAsync(int planId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.Approve);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var plan = await db.TalentDevelopmentPlans.SingleOrDefaultAsync(p => p.DevelopmentPlanId == planId && p.OrganisationId == actor.OrganisationId && p.IsValid, ct);
        if (plan is null) return TalentActionResult.Fail("Plan not found.");
        if (!await CanViewEmployeeAsync(db, actor, plan.IndividualId, ct)) throw new UnauthorizedAccessException("The employee is outside your organisational scope.");
        if (plan.IndividualId == actor.IndividualId) return TalentActionResult.Fail("You cannot approve your own development plan.");
        if (plan.Status != "Suggested") return TalentActionResult.Fail("Only suggested plans can be approved.");
        plan.Status = "Active"; plan.ApprovedByUserId = actor.UserId; plan.ApprovedAtUtc = DateTime.UtcNow; plan.ConcurrencyVersion++;
        await NotifyAsync(db, actor.OrganisationId, plan.IndividualId, "A development plan was assigned to you. Open the application to review it.", "/online/talent");
        if (plan.ResponsibleSupervisorIndividualId is int sup && sup != actor.IndividualId) await NotifyAsync(db, actor.OrganisationId, sup, "A development plan for a team member is now active.", "/admin/talent/development");
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "DevelopmentPlanApproved", "TalentDevelopmentPlan", planId, "Development plan approved.");
        return TalentActionResult.Ok("Development plan approved and assigned.", planId);
    }

    public async Task<TalentActionResult> UpdateProgressAsync(UpdateDevelopmentProgressRequest r, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        if (r.ProgressPercent < 0 || r.ProgressPercent > 100) return TalentActionResult.Fail("Progress must be between 0 and 100.");
        await using var db = await Factory.CreateDbContextAsync(ct);
        var plan = await db.TalentDevelopmentPlans.Include(p => p.Objectives).ThenInclude(o => o.Actions).SingleOrDefaultAsync(p => p.DevelopmentPlanId == r.PlanId && p.OrganisationId == actor.OrganisationId && p.IsValid, ct);
        if (plan is null) return TalentActionResult.Fail("Plan not found.");
        var isOwner = plan.IndividualId == actor.IndividualId;
        var isManager = await actor.HasAsync(TalentPermissions.ManageDevelopmentPlans) && await CanViewEmployeeAsync(db, actor, plan.IndividualId, ct);
        if (!isOwner && !isManager && plan.ResponsibleSupervisorIndividualId != actor.IndividualId && plan.MentorIndividualId != actor.IndividualId) throw new UnauthorizedAccessException("You cannot update this development plan.");
        if (plan.Status != "Active") return TalentActionResult.Fail("Progress can only be updated on active plans.");
        var action = r.ActionId is int aid ? plan.Objectives.SelectMany(o => o.Actions).FirstOrDefault(x => x.DevelopmentActionId == aid && x.IsValid) : null;
        if (r.ActionId != null && action is null) return TalentActionResult.Fail("Action not found on this plan.");
        if (action is not null)
        {
            action.ProgressPercent = r.ProgressPercent; action.CompletionEvidence = r.CompletionEvidence?.Trim() ?? action.CompletionEvidence; action.Status = r.ProgressPercent >= 100 ? "Completed" : r.ProgressPercent > 0 ? "InProgress" : "NotStarted";
            action.UpdatedAtUtc = DateTime.UtcNow; action.ConcurrencyVersion++;
        }
        foreach (var o in plan.Objectives.Where(o => o.IsValid))
        { var xs = o.Actions.Where(x => x.IsValid).ToList(); if (xs.Count > 0) { o.ProgressPercent = Math.Round(xs.Average(x => x.ProgressPercent), 2); o.Status = o.ProgressPercent >= 100 ? "Completed" : o.ProgressPercent > 0 ? "InProgress" : "NotStarted"; } }
        var objs = plan.Objectives.Where(o => o.IsValid).ToList();
        plan.ProgressPercent = action is null && objs.Count == 0 ? r.ProgressPercent : objs.Count == 0 ? 0 : Math.Round(objs.Average(o => o.ProgressPercent), 2);
        if (plan.ProgressPercent >= 100) plan.Status = "Completed";
        plan.UpdatedAtUtc = DateTime.UtcNow; plan.ConcurrencyVersion++;
        if (!isOwner && !string.IsNullOrWhiteSpace(r.Comments))
            db.TalentDevelopmentReviews.Add(new TalentDevelopmentReview { DevelopmentPlanId = plan.DevelopmentPlanId, ReviewerIndividualId = actor.IndividualId, ProgressPercent = plan.ProgressPercent, Comments = r.Comments.Trim(), CreatedByUserId = actor.UserId });
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, "DevelopmentProgressUpdated", "TalentDevelopmentPlan", plan.DevelopmentPlanId, "Development progress updated.");
        return TalentActionResult.Ok("Progress updated.", plan.DevelopmentPlanId);
    }
}
