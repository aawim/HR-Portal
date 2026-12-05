using System.Text.Json;
using HRM.Models;
using HRM.Services.Interfaces;
using HRM.TalentManagement.Application.Abstractions;
using HRM.TalentManagement.Application.Contracts;
using HRM.TalentManagement.Application.Scoring;
using HRM.TalentManagement.Domain.Constants;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services;

public sealed class TalentPlanningService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, ITalentScoringService scoring) :
    ITalentCalibrationService, ITalentDevelopmentService, ITalentSuccessionService
{
    private sealed record Actor(int Org, int User, int Person, bool Manager);
    private async Task<Actor> ActorAsync(string? permission = null)
    {
        var actor = await access.RequireContextAsync(); var org = await access.GetCurrentOrganisationIdAsync();
        if (org <= 0 || (!actor.IsSuperAdministrator && !await access.HasOrganisationAccessAsync(org))) throw new UnauthorizedAccessException("Select an organisation you can access.");
        var manager = actor.IsSuperAdministrator || actor.IsOrganisationAdmin || actor.IsHRHead || actor.IsHRManager;
        if (permission is not null && !manager && !await access.HasPermissionAsync(permission)) throw new UnauthorizedAccessException($"The {permission} permission is required.");
        return new(org, actor.UserId, actor.IndividualId, manager || permission is not null);
    }
    private static string Name(Individual? p) => p is null ? "Employee" : string.Join(' ', new[] { p.FirstNameEnglish, p.MiddleNameEnglish, p.LastNameEnglish }.Where(x => !string.IsNullOrWhiteSpace(x)));

    public async Task<IReadOnlyList<TalentCalibrationAdjustmentDto>> ListAdjustmentsAsync(int cycleId, CancellationToken ct = default)
    {
        var a = await ActorAsync(TalentPermissions.Calibrate); await using var db = await factory.CreateDbContextAsync(ct);
        return await db.TalentCalibrationAdjustments.AsNoTracking().Where(x => x.OrganisationId == a.Org && x.IsValid && db.TalentAssessments.Any(s => s.AssessmentId == x.AssessmentId && s.AssessmentCycleId == cycleId))
            .OrderByDescending(x => x.ProposedAtUtc).Select(x => new TalentCalibrationAdjustmentDto(x.CalibrationAdjustmentId, x.AssessmentId,
                db.Individuals.Where(i => i.BusinessEntityId == db.TalentAssessments.Where(s => s.AssessmentId == x.AssessmentId).Select(s => s.IndividualId).First()).Select(i => i.FirstNameEnglish + " " + i.LastNameEnglish).FirstOrDefault() ?? "Employee",
                x.Dimension, x.AssessmentCriterionId, x.SourceType, x.OriginalValue, x.ProposedValue, x.Reason, x.EvidenceReference, x.ApprovalStatus, x.ProposedByIndividualId, x.ProposedAtUtc)).ToListAsync(ct);
    }

    public async Task<TalentActionResult> ProposeAsync(ProposeCalibrationAdjustmentRequest request, CancellationToken ct = default)
    {
        var a = await ActorAsync(TalentPermissions.Calibrate); if (request.ProposedValue is < 0 or > 100 || string.IsNullOrWhiteSpace(request.Reason)) return TalentActionResult.Fail("Enter a proposed score from 0 to 100 and a reason.");
        if (request.Dimension is not (TalentDimensions.Performance or TalentDimensions.Potential)) return TalentActionResult.Fail("Select Performance or Potential.");
        await using var db = await factory.CreateDbContextAsync(ct); var assessment = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == request.AssessmentId && x.OrganisationId == a.Org && x.IsValid, ct);
        if (assessment is null) return TalentActionResult.Fail("Assessment was not found.");
        var original = request.Dimension == TalentDimensions.Performance ? assessment.PerformanceScorePercent : assessment.PotentialScorePercent;
        if (!original.HasValue) return TalentActionResult.Fail("The assessment must be scored before calibration.");
        TalentCalibrationSession? session = request.SessionId.HasValue ? await db.TalentCalibrationSessions.SingleOrDefaultAsync(x => x.CalibrationSessionId == request.SessionId && x.OrganisationId == a.Org && x.IsValid, ct) : null;
        session ??= await db.TalentCalibrationSessions.FirstOrDefaultAsync(x => x.AssessmentCycleId == assessment.AssessmentCycleId && x.OrganisationId == a.Org && x.Status == "Open" && x.IsValid, ct);
        if (session is null) { session = new() { AssessmentCycleId = assessment.AssessmentCycleId, OrganisationId = a.Org, Name = "Assessment Calibration", CreatedByUserId = a.User }; db.TalentCalibrationSessions.Add(session); }
        session.Adjustments.Add(new() { AssessmentId = assessment.AssessmentId, OrganisationId = a.Org, AssessmentCriterionId = request.CriterionId, SourceType = request.SourceType,
            Dimension = request.Dimension, OriginalValue = original.Value, ProposedValue = request.ProposedValue, Reason = request.Reason.Trim(), EvidenceReference = request.EvidenceReference?.Trim(),
            ProposedByIndividualId = a.Person, CreatedByUserId = a.User });
        assessment.Status = TalentAssessmentStatuses.Calibration; assessment.UpdatedByUserId = a.User; assessment.ConcurrencyVersion++;
        await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Calibration adjustment proposed.", session.Adjustments.Last().CalibrationAdjustmentId);
    }

    public async Task<TalentActionResult> DecideAsync(DecideCalibrationAdjustmentRequest request, CancellationToken ct = default)
    {
        var a = await ActorAsync(TalentPermissions.Approve); await using var db = await factory.CreateDbContextAsync(ct);
        var adjustment = await db.TalentCalibrationAdjustments.SingleOrDefaultAsync(x => x.CalibrationAdjustmentId == request.AdjustmentId && x.OrganisationId == a.Org && x.IsValid, ct);
        if (adjustment is null) return TalentActionResult.Fail("Calibration adjustment was not found."); if (adjustment.ApprovalStatus != "Pending") return TalentActionResult.Fail("This adjustment has already been decided.");
        adjustment.ApprovalStatus = request.Approve ? "Approved" : "Rejected"; adjustment.UpdatedByUserId = a.User;
        db.TalentCalibrationApprovals.Add(new() { CalibrationAdjustmentId = adjustment.CalibrationAdjustmentId, ApproverIndividualId = a.Person, Decision = adjustment.ApprovalStatus, Comment = request.Comment?.Trim() });
        if (request.Approve)
        {
            var row = await db.TalentAssessments.SingleAsync(x => x.AssessmentId == adjustment.AssessmentId, ct); var version = await db.TalentFrameworkVersions.AsNoTracking().SingleAsync(x => x.AssessmentFrameworkVersionId == row.AssessmentFrameworkVersionId, ct);
            if (adjustment.Dimension == TalentDimensions.Performance) { row.PerformanceScorePercent = adjustment.ProposedValue; row.PerformanceBand = scoring.Classify(adjustment.ProposedValue, version.LowUpperThreshold, version.HighLowerThreshold); }
            else { row.PotentialScorePercent = adjustment.ProposedValue; row.PotentialBand = scoring.Classify(adjustment.ProposedValue, version.LowUpperThreshold, version.HighLowerThreshold); }
            row.RecommendedBoxNumber = TalentDefaults.ResolveBox(row.PerformanceBand ?? TalentBands.Unclassified, row.PotentialBand ?? TalentBands.Unclassified)?.BoxNumber;
            row.Status = TalentAssessmentStatuses.PendingApproval; row.UpdatedByUserId = a.User; row.ConcurrencyVersion++;
            if (row.PerformanceScorePercent.HasValue && row.PotentialScorePercent.HasValue)
                db.TalentScoreSnapshots.Add(new() { AssessmentId = row.AssessmentId, OrganisationId = a.Org, AssessmentFrameworkVersionId = row.AssessmentFrameworkVersionId, IsCalibrated = true,
                    PerformanceScorePercent = row.PerformanceScorePercent.Value, PotentialScorePercent = row.PotentialScorePercent.Value, PerformanceBand = row.PerformanceBand!, PotentialBand = row.PotentialBand!,
                    BoxNumber = row.RecommendedBoxNumber, CompletenessPercent = row.CompletenessPercent, EvidenceCoveragePercent = row.EvidenceCoveragePercent,
                    ConfigurationJson = JsonSerializer.Serialize(new { adjustment.CalibrationAdjustmentId }), CriterionBreakdownJson = "[]", CalculatedByUserId = a.User });
        }
        await db.SaveChangesAsync(ct); return TalentActionResult.Ok($"Calibration adjustment {adjustment.ApprovalStatus.ToLowerInvariant()}.", adjustment.CalibrationAdjustmentId);
    }

    public async Task<IReadOnlyList<TalentDevelopmentPlanDto>> ListAsync(int? individualId, CancellationToken ct = default)
    {
        var a = await ActorAsync(); var person = individualId ?? a.Person; var canManage = a.Manager || await access.HasPermissionAsync(TalentPermissions.ManageDevelopmentPlans);
        if (person != a.Person && !canManage) throw new UnauthorizedAccessException("You cannot view this development plan.");
        await using var db = await factory.CreateDbContextAsync(ct); var rows = await db.TalentDevelopmentPlans.AsNoTracking().Include(x => x.Objectives).ThenInclude(x => x.Actions)
            .Where(x => x.OrganisationId == a.Org && x.IndividualId == person && x.IsValid).OrderByDescending(x => x.StartDate).ToListAsync(ct);
        var names = await db.Individuals.AsNoTracking().Where(x => rows.Select(r => r.IndividualId).Contains(x.BusinessEntityId)).ToDictionaryAsync(x => x.BusinessEntityId, ct);
        return rows.Select(x => PlanDto(x, names.TryGetValue(x.IndividualId, out var p) ? Name(p) : "Employee")).ToList();
    }
    private static TalentDevelopmentPlanDto PlanDto(TalentDevelopmentPlan x, string employee) => new(x.DevelopmentPlanId, x.IndividualId, employee, x.AssessmentId, x.BoxNumber, x.Status, x.StartDate,
        x.TargetCompletionDate, x.NextReviewDate, x.ProgressPercent, x.CareerPathway, x.MentorIndividualId, x.ResponsibleSupervisorIndividualId, x.IsAiAssisted,
        x.Objectives.Where(o => o.IsValid).Select(o => new TalentDevelopmentObjectiveDto(o.DevelopmentObjectiveId, o.Objective, o.RequiredCompetency, o.SuccessCriteria, o.ProgressPercent, o.Status,
            o.Actions.Where(z => z.IsValid).Select(z => new TalentDevelopmentActionDto(z.DevelopmentActionId, z.Action, z.ActionType, z.TargetDate, z.ProgressPercent, z.Status, z.CompletionEvidence)).ToList())).ToList());

    public async Task<IReadOnlyList<TalentDevelopmentObjectiveDto>> SuggestAsync(int assessmentId, CancellationToken ct = default)
    {
        var a = await ActorAsync(); await using var db = await factory.CreateDbContextAsync(ct); var assessment = await db.TalentAssessments.AsNoTracking().SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == a.Org && x.IsValid, ct);
        if (assessment is null || (!a.Manager && assessment.IndividualId != a.Person)) throw new UnauthorizedAccessException("You cannot generate suggestions for this assessment.");
        var json = await db.TalentMatrixCategories.AsNoTracking().Where(x => x.OrganisationId == a.Org && x.BoxNumber == assessment.RecommendedBoxNumber && x.IsValid).Select(x => x.RecommendedActionsJson).FirstOrDefaultAsync(ct);
        var suggestions = string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<string>>(json) ?? [];
        return suggestions.Select(x => new TalentDevelopmentObjectiveDto(0, x, null, "Evidence of demonstrated improvement and supervisor review.", 0, "NotStarted", [])).ToList();
    }

    public async Task<TalentActionResult> SaveAsync(SaveDevelopmentPlanRequest request, CancellationToken ct = default)
    {
        var a = await ActorAsync(); var canManage = a.Manager || await access.HasPermissionAsync(TalentPermissions.ManageDevelopmentPlans);
        if (request.IndividualId != a.Person && !canManage) throw new UnauthorizedAccessException("You cannot manage this development plan.");
        if (request.Objectives.Count == 0 || request.Objectives.Any(x => string.IsNullOrWhiteSpace(x.Objective))) return TalentActionResult.Fail("Add at least one development objective.");
        await using var db = await factory.CreateDbContextAsync(ct); TalentDevelopmentPlan? plan = request.PlanId.HasValue ? await db.TalentDevelopmentPlans.Include(x => x.Objectives).ThenInclude(x => x.Actions).SingleOrDefaultAsync(x => x.DevelopmentPlanId == request.PlanId && x.OrganisationId == a.Org && x.IsValid, ct) : null;
        if (request.PlanId.HasValue && plan is null) return TalentActionResult.Fail("Development plan was not found."); if (plan is not null && request.ConcurrencyVersion > 0 && plan.ConcurrencyVersion != request.ConcurrencyVersion) return TalentActionResult.Fail("This plan changed after it was opened. Refresh and try again.");
        plan ??= new() { OrganisationId = a.Org, IndividualId = request.IndividualId, CreatedByUserId = a.User }; if (plan.DevelopmentPlanId == 0) db.TalentDevelopmentPlans.Add(plan);
        foreach (var old in plan.Objectives.Where(x => x.IsValid)) { old.IsValid = false; foreach (var action in old.Actions.Where(x => x.IsValid)) action.IsValid = false; }
        plan.AssessmentId = request.AssessmentId; plan.MentorIndividualId = request.MentorIndividualId; plan.CareerPathway = request.CareerPathway; plan.StartDate = request.StartDate;
        plan.TargetCompletionDate = request.TargetCompletionDate; plan.NextReviewDate = request.NextReviewDate; plan.Status = plan.Status == "Suggested" ? "Suggested" : plan.Status; plan.UpdatedByUserId = a.User; plan.ConcurrencyVersion++;
        if (request.AssessmentId.HasValue) { var assessment = await db.TalentAssessments.AsNoTracking().SingleOrDefaultAsync(x => x.AssessmentId == request.AssessmentId && x.OrganisationId == a.Org, ct); plan.BoxNumber = assessment?.RecommendedBoxNumber; plan.JobId = assessment?.JobId; }
        foreach (var input in request.Objectives) { var objective = new TalentDevelopmentObjective { Objective = input.Objective.Trim(), RequiredCompetency = input.RequiredCompetency?.Trim(), SuccessCriteria = input.SuccessCriteria?.Trim(), CreatedByUserId = a.User };
            foreach (var action in input.Actions.Where(x => !string.IsNullOrWhiteSpace(x.Action))) objective.Actions.Add(new() { Action = action.Action.Trim(), ActionType = action.ActionType, TargetDate = action.TargetDate, StartDate = request.StartDate, CreatedByUserId = a.User }); plan.Objectives.Add(objective); }
        await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Development plan saved.", plan.DevelopmentPlanId);
    }

    public async Task<TalentActionResult> ApproveAsync(int planId, CancellationToken ct = default)
    {
        var a = await ActorAsync(TalentPermissions.ManageDevelopmentPlans); await using var db = await factory.CreateDbContextAsync(ct); var plan = await db.TalentDevelopmentPlans.SingleOrDefaultAsync(x => x.DevelopmentPlanId == planId && x.OrganisationId == a.Org && x.IsValid, ct);
        if (plan is null) return TalentActionResult.Fail("Development plan was not found."); plan.Status = "Active"; plan.ApprovedByUserId = a.User; plan.ApprovedAtUtc = DateTime.UtcNow; plan.UpdatedByUserId = a.User; plan.ConcurrencyVersion++;
        await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Development plan approved and activated.", planId);
    }

    public async Task<TalentActionResult> UpdateProgressAsync(UpdateDevelopmentProgressRequest request, CancellationToken ct = default)
    {
        var a = await ActorAsync(); if (request.ProgressPercent is < 0 or > 100) return TalentActionResult.Fail("Progress must be from 0 to 100."); await using var db = await factory.CreateDbContextAsync(ct);
        var plan = await db.TalentDevelopmentPlans.Include(x => x.Objectives).ThenInclude(x => x.Actions).SingleOrDefaultAsync(x => x.DevelopmentPlanId == request.PlanId && x.OrganisationId == a.Org && x.IsValid, ct);
        if (plan is null) return TalentActionResult.Fail("Development plan was not found."); var canManage = a.Manager || plan.IndividualId == a.Person || plan.MentorIndividualId == a.Person || plan.ResponsibleSupervisorIndividualId == a.Person || await access.HasPermissionAsync(TalentPermissions.ManageDevelopmentPlans);
        if (!canManage) throw new UnauthorizedAccessException("You cannot update this development plan.");
        if (request.ActionId.HasValue) { var action = plan.Objectives.SelectMany(x => x.Actions).SingleOrDefault(x => x.DevelopmentActionId == request.ActionId && x.IsValid); if (action is null) return TalentActionResult.Fail("Development action was not found."); action.ProgressPercent = request.ProgressPercent; action.CompletionEvidence = request.CompletionEvidence?.Trim(); action.Status = request.ProgressPercent >= 100 ? "Completed" : request.ProgressPercent > 0 ? "InProgress" : "NotStarted"; action.UpdatedByUserId = a.User; }
        foreach (var objective in plan.Objectives.Where(x => x.IsValid)) { var actions = objective.Actions.Where(x => x.IsValid).ToList(); objective.ProgressPercent = actions.Count == 0 ? objective.ProgressPercent : actions.Average(x => x.ProgressPercent); objective.Status = objective.ProgressPercent >= 100 ? "Completed" : objective.ProgressPercent > 0 ? "InProgress" : "NotStarted"; }
        var objectives = plan.Objectives.Where(x => x.IsValid).ToList(); plan.ProgressPercent = request.ActionId.HasValue && objectives.Count > 0 ? objectives.Average(x => x.ProgressPercent) : request.ProgressPercent; plan.Status = plan.ProgressPercent >= 100 ? "Completed" : "Active"; plan.UpdatedByUserId = a.User; plan.ConcurrencyVersion++;
        plan.Reviews.Add(new() { ReviewerIndividualId = a.Person, ProgressPercent = plan.ProgressPercent, Comments = request.Comments?.Trim(), CreatedByUserId = a.User }); await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Development progress updated.", plan.DevelopmentPlanId);
    }

    async Task<IReadOnlyList<TalentCriticalPositionDto>> ITalentSuccessionService.ListAsync(CancellationToken ct)
    {
        var a = await ActorAsync(TalentPermissions.ManageSuccession); await using var db = await factory.CreateDbContextAsync(ct); var rows = await db.TalentCriticalPositions.AsNoTracking().Include(x => x.Plans).ThenInclude(x => x.Candidates).Where(x => x.OrganisationId == a.Org && x.IsValid && x.IsActive).ToListAsync(ct);
        var positions = await db.Positions.AsNoTracking().Where(x => rows.Select(r => r.PositionId).Contains(x.PositionId)).ToDictionaryAsync(x => x.PositionId, ct); var ids = rows.SelectMany(x => x.Plans).SelectMany(x => x.Candidates).Select(x => x.IndividualId).Concat(rows.SelectMany(x => x.Plans).Where(x => x.CurrentHolderIndividualId.HasValue).Select(x => x.CurrentHolderIndividualId!.Value)).Distinct().ToList();
        var people = await db.Individuals.AsNoTracking().Where(x => ids.Contains(x.BusinessEntityId)).ToDictionaryAsync(x => x.BusinessEntityId, ct);
        var latest = await db.TalentAssessments.AsNoTracking().Where(x => x.OrganisationId == a.Org && ids.Contains(x.IndividualId) && x.IsValid && x.Status != TalentAssessmentStatuses.Cancelled).OrderByDescending(x => x.AssessmentCycleId).ToListAsync(ct);
        return rows.Select(x => { var plan = x.Plans.Where(p => p.IsValid && p.Status == "Active").OrderByDescending(p => p.SuccessionPlanId).FirstOrDefault(); return new TalentCriticalPositionDto(x.CriticalPositionId, x.PositionId, positions.GetValueOrDefault(x.PositionId)?.Name ?? "Position", x.OrganisationStructureId, x.RiskLevel, x.Rationale, plan?.CurrentHolderIndividualId,
            plan?.CurrentHolderIndividualId is { } holder && people.TryGetValue(holder, out var hp) ? Name(hp) : null, plan?.Candidates.Where(c => c.IsValid).Select(c => { var score = latest.FirstOrDefault(s => s.IndividualId == c.IndividualId); return new TalentSuccessionCandidateDto(c.SuccessionCandidateId, c.IndividualId, people.TryGetValue(c.IndividualId, out var cp) ? Name(cp) : "Employee", c.ReadinessStatus, score?.PerformanceScorePercent, score?.PotentialScorePercent, score?.RecommendedBoxNumber, c.CompetencyMatchPercent, c.QualificationMatchPercent, c.DevelopmentRequirements); }).ToList() ?? []); }).ToList();
    }

    public async Task<TalentActionResult> SaveCriticalPositionAsync(SaveCriticalPositionRequest request, CancellationToken ct = default)
    {
        var a = await ActorAsync(TalentPermissions.ManageSuccession); if (request.RiskLevel is not ("Low" or "Medium" or "High" or "Critical")) return TalentActionResult.Fail("Select a valid position risk level."); await using var db = await factory.CreateDbContextAsync(ct);
        if (!await db.Positions.AnyAsync(x => x.PositionId == request.PositionId && (x.OrganisationId == a.Org || x.IsGlobal), ct)) return TalentActionResult.Fail("Position was not found.");
        var row = await db.TalentCriticalPositions.Include(x => x.Plans).SingleOrDefaultAsync(x => x.PositionId == request.PositionId && x.OrganisationId == a.Org && x.IsValid, ct);
        row ??= new() { OrganisationId = a.Org, PositionId = request.PositionId, CreatedByUserId = a.User }; if (row.CriticalPositionId == 0) db.TalentCriticalPositions.Add(row); row.OrganisationStructureId = request.OrganisationStructureId; row.RiskLevel = request.RiskLevel; row.Rationale = request.Rationale?.Trim(); row.UpdatedByUserId = a.User;
        var plan = row.Plans.FirstOrDefault(x => x.IsValid && x.Status == "Active"); if (plan is null) row.Plans.Add(new() { OrganisationId = a.Org, CurrentHolderIndividualId = request.CurrentHolderIndividualId, CreatedByUserId = a.User }); else plan.CurrentHolderIndividualId = request.CurrentHolderIndividualId;
        await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Critical position and succession plan saved.", row.CriticalPositionId);
    }

    public async Task<TalentActionResult> SaveCandidateAsync(SaveSuccessionCandidateRequest request, CancellationToken ct = default)
    {
        var a = await ActorAsync(TalentPermissions.ManageSuccession); if (!TalentReadinessStatuses.All.Contains(request.ReadinessStatus)) return TalentActionResult.Fail("Select a valid readiness status."); await using var db = await factory.CreateDbContextAsync(ct);
        var critical = await db.TalentCriticalPositions.Include(x => x.Plans).ThenInclude(x => x.Candidates).SingleOrDefaultAsync(x => x.CriticalPositionId == request.CriticalPositionId && x.OrganisationId == a.Org && x.IsValid, ct); if (critical is null) return TalentActionResult.Fail("Critical position was not found.");
        var plan = critical.Plans.FirstOrDefault(x => x.IsValid && x.Status == "Active"); if (plan is null) { plan = new() { OrganisationId = a.Org, CreatedByUserId = a.User }; critical.Plans.Add(plan); }
        var candidate = plan.Candidates.SingleOrDefault(x => x.IndividualId == request.IndividualId && x.IsValid); candidate ??= new() { OrganisationId = a.Org, IndividualId = request.IndividualId, CreatedByUserId = a.User }; if (candidate.SuccessionCandidateId == 0) plan.Candidates.Add(candidate);
        candidate.ReadinessStatus = request.ReadinessStatus; candidate.CompetencyMatchPercent = request.CompetencyMatchPercent; candidate.QualificationMatchPercent = request.QualificationMatchPercent; candidate.DevelopmentRequirements = request.DevelopmentRequirements?.Trim(); candidate.UpdatedByUserId = a.User;
        await db.SaveChangesAsync(ct); db.TalentReadinessAssessments.Add(new() { SuccessionCandidateId = candidate.SuccessionCandidateId, OrganisationId = a.Org, ReadinessStatus = candidate.ReadinessStatus, Rationale = request.Rationale?.Trim(), AssessedByIndividualId = a.Person }); await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Succession candidate saved.", candidate.SuccessionCandidateId);
    }

    public async Task<TalentActionResult> RemoveCandidateAsync(int candidateId, CancellationToken ct = default)
    {
        var a = await ActorAsync(TalentPermissions.ManageSuccession); await using var db = await factory.CreateDbContextAsync(ct); var row = await db.TalentSuccessionCandidates.SingleOrDefaultAsync(x => x.SuccessionCandidateId == candidateId && x.OrganisationId == a.Org && x.IsValid, ct); if (row is null) return TalentActionResult.Fail("Succession candidate was not found."); row.IsValid = false; row.UpdatedByUserId = a.User; await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Succession candidate removed.");
    }
}
