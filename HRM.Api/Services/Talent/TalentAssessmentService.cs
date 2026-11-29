using HRM.ActivityLogs.Abstractions;
using HRM.AuditLogs.Abstractions;
using HRM.AuditLogs.Models;
using HRM.Models;
using HRM.Services.Interfaces;
using HRM.TalentManagement.Application.Abstractions;
using HRM.TalentManagement.Application.Contracts;
using HRM.TalentManagement.Application.Scoring;
using HRM.TalentManagement.Domain.Constants;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services.Talent;

/// <summary>Shared projection helpers (single place for names, titles and box labels; avoids N+1 queries).</summary>
internal static class TalentProjection
{
    public static async Task<Dictionary<int, string>> BoxNamesAsync(HrmTeContext db, int orgId, CancellationToken ct)
    {
        var rows = await db.TalentMatrixCategories.AsNoTracking().Where(c => c.OrganisationId == orgId && c.IsValid).OrderByDescending(c => c.MatrixConfigurationId).Select(c => new { c.BoxNumber, c.Name }).ToListAsync(ct);
        var map = TalentDefaults.MatrixBoxes.ToDictionary(b => b.BoxNumber, b => b.Name);
        foreach (var r in rows.GroupBy(r => r.BoxNumber).Select(g => g.First())) map[r.BoxNumber] = r.Name;
        return map;
    }

    public static async Task<List<TalentAssessmentListItemDto>> EnrichAsync(HrmTeContext db, int orgId, IReadOnlyList<TalentAssessment> rows, CancellationToken ct)
    {
        if (rows.Count == 0) return [];
        var inds = rows.Select(r => r.IndividualId).Distinct().ToArray();
        var jobs = rows.Select(r => r.JobId).Distinct().ToArray();
        var cycles = rows.Select(r => r.AssessmentCycleId).Distinct().ToArray();
        var structures = rows.Where(r => r.OrganisationStructureId != null).Select(r => r.OrganisationStructureId!.Value).Distinct().ToArray();
        var ids = rows.Select(r => r.AssessmentId).ToArray();
        var names = await db.Individuals.AsNoTracking().Where(i => inds.Contains(i.BusinessEntityId)).Select(i => new { i.BusinessEntityId, i.FirstNameEnglish, i.LastNameEnglish }).ToListAsync(ct);
        var numbers = await db.Staffs.AsNoTracking().Where(s => inds.Contains(s.IndividualId)).Select(s => new { s.IndividualId, s.EmployeeNumber }).ToListAsync(ct);
        var titles = await (from jp in db.JobPositions.AsNoTracking().Where(x => jobs.Contains(x.JobId) && x.ToDate == null)
                            join p in db.Positions.AsNoTracking() on jp.PositionId equals p.PositionId select new { jp.JobId, p.Name }).ToListAsync(ct);
        var depts = await db.OrganisationStructures.AsNoTracking().Where(s => structures.Contains(s.OrganisationStructureId)).Select(s => new { s.OrganisationStructureId, s.Name }).ToListAsync(ct);
        var cycleNames = await db.TalentCycles.AsNoTracking().Where(c => cycles.Contains(c.AssessmentCycleId)).Select(c => new { c.AssessmentCycleId, c.Name }).ToListAsync(ct);
        var plans = await db.TalentDevelopmentPlans.AsNoTracking().Where(p => p.AssessmentId != null && ids.Contains(p.AssessmentId.Value) && p.IsValid && p.Status != "Cancelled").Select(p => p.AssessmentId!.Value).Distinct().ToListAsync(ct);
        var boxes = await BoxNamesAsync(db, orgId, ct);
        return rows.Select(a =>
        {
            var n = names.FirstOrDefault(x => x.BusinessEntityId == a.IndividualId);
            var final = a.Status is TalentAssessmentStatuses.Finalised or TalentAssessmentStatuses.Acknowledged;
            return new TalentAssessmentListItemDto(a.AssessmentId, a.AssessmentCycleId, cycleNames.FirstOrDefault(c => c.AssessmentCycleId == a.AssessmentCycleId)?.Name ?? "", a.IndividualId,
                n is null ? $"#{a.IndividualId}" : $"{n.FirstNameEnglish} {n.LastNameEnglish}".Trim(), numbers.FirstOrDefault(x => x.IndividualId == a.IndividualId)?.EmployeeNumber?.ToString(),
                titles.FirstOrDefault(t => t.JobId == a.JobId)?.Name, a.OrganisationStructureId is int s ? depts.FirstOrDefault(d => d.OrganisationStructureId == s)?.Name : null, a.JobId, a.OrganisationStructureId, a.Status,
                a.PerformanceScorePercent, a.PotentialScorePercent, a.PerformanceBand, a.PotentialBand, a.RecommendedBoxNumber, a.RecommendedBoxNumber is int b && boxes.TryGetValue(b, out var bn) ? bn : null,
                a.CompletenessPercent, a.EvidenceCoveragePercent, plans.Contains(a.AssessmentId), final);
        }).ToList();
    }
}

public sealed partial class TalentAssessmentService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IAuditLogService audit, IActivityLogService activity, ITalentScoringService scoring)
    : TalentServiceBase(factory, access, audit, activity), ITalentAssessmentService
{
    private static readonly string[] Editable = [TalentAssessmentStatuses.PendingAssessment, TalentAssessmentStatuses.Draft, TalentAssessmentStatuses.InProgress,
        TalentAssessmentStatuses.InsufficientEvidence, TalentAssessmentStatuses.Reopened];
    private static readonly string[] PreApproval = [TalentAssessmentStatuses.PendingAssessment, TalentAssessmentStatuses.Draft, TalentAssessmentStatuses.InProgress, TalentAssessmentStatuses.Submitted,
        TalentAssessmentStatuses.InsufficientEvidence, TalentAssessmentStatuses.Calibration, TalentAssessmentStatuses.PendingApproval, TalentAssessmentStatuses.Reopened];

    private static bool IsFinal(string status) => status is TalentAssessmentStatuses.Finalised or TalentAssessmentStatuses.Acknowledged;

    /// <summary>Access decision for one assessment: HR/scope viewers, own finalised result, or assigned evaluator.</summary>
    private async Task<(bool Allowed, bool IsEvaluator, bool IsSelf, bool Privileged)> AccessAsync(HrmTeContext db, TalentActor actor, TalentAssessment a, CancellationToken ct)
    {
        if (a.OrganisationId != actor.OrganisationId) return (false, false, false, false);
        var evaluator = await db.TalentEvaluators.AsNoTracking().AnyAsync(e => e.AssessmentId == a.AssessmentId && e.EvaluatorIndividualId == actor.IndividualId && e.IsValid && e.SourceType != TalentEvaluatorSources.SystemEvidence, ct);
        var self = a.IndividualId == actor.IndividualId;
        var privileged = await actor.HasAsync(TalentPermissions.Calibrate) || await actor.HasAsync(TalentPermissions.Approve) || await actor.HasAsync(TalentPermissions.Finalise) || await actor.HasAsync(TalentPermissions.ManageCycles);
        if (evaluator) return (true, true, self, privileged);
        if (self) return (await actor.HasAsync(TalentPermissions.ViewOwn) && IsFinal(a.Status), false, true, false);
        return (await CanViewEmployeeAsync(db, actor, a.IndividualId, ct), false, false, privileged);
    }

    public async Task<TalentPagedResult<TalentAssessmentListItemDto>> ListAsync(TalentAssessmentFilter f, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await using var db = await Factory.CreateDbContextAsync(ct);
        var q = db.TalentAssessments.AsNoTracking().Where(a => a.OrganisationId == actor.OrganisationId && a.IsValid && a.Status != TalentAssessmentStatuses.Cancelled);
        if (f.CycleId is int c) q = q.Where(a => a.AssessmentCycleId == c);
        if (!string.IsNullOrWhiteSpace(f.Status)) q = q.Where(a => a.Status == f.Status);
        if (f.OrganisationStructureId is int s) q = q.Where(a => a.OrganisationStructureId == s);
        if (f.BoxNumber is int b) q = q.Where(a => a.RecommendedBoxNumber == b);
        if (f.PendingOnly) q = q.Where(a => a.Status == TalentAssessmentStatuses.PendingAssessment || a.Status == TalentAssessmentStatuses.Draft || a.Status == TalentAssessmentStatuses.InProgress || a.Status == TalentAssessmentStatuses.InsufficientEvidence);
        if (f.JobTypeId is int jt) { var jobIds = db.Jobs.Where(j => j.OrganisationID == actor.OrganisationId && j.JobTypeId == jt).Select(j => j.JobId); q = q.Where(a => jobIds.Contains(a.JobId)); }
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var term = f.Search.Trim();
            var matches = db.Individuals.Where(i => (i.FirstNameEnglish + " " + i.LastNameEnglish).Contains(term)).Select(i => i.BusinessEntityId);
            var byNumber = db.Staffs.Where(x => x.EmployeeNumber != null && x.EmployeeNumber.Contains(term)).Select(x => x.IndividualId);
            q = q.Where(a => matches.Contains(a.IndividualId) || byNumber.Contains(a.IndividualId));
        }

        var mineIds = await db.TalentEvaluators.AsNoTracking().Where(e => e.OrganisationId == actor.OrganisationId && e.IsValid && e.EvaluatorIndividualId == actor.IndividualId && e.SourceType != TalentEvaluatorSources.SystemEvidence)
            .Select(e => e.AssessmentId).Distinct().ToListAsync(ct);
        if (f.MineAsEvaluator) q = q.Where(a => mineIds.Contains(a.AssessmentId));
        else
        {
            var candidates = await q.Select(a => a.IndividualId).Distinct().ToListAsync(ct);
            var (all, scoped) = await VisibleEmployeesAsync(db, actor, candidates, ct);
            var own = await actor.HasAsync(TalentPermissions.ViewOwn);
            var me = actor.IndividualId;
            if (!all)
            {
                var scope = scoped ?? [];
                q = q.Where(a => scope.Contains(a.IndividualId) || mineIds.Contains(a.AssessmentId) ||
                    (own && a.IndividualId == me && (a.Status == TalentAssessmentStatuses.Finalised || a.Status == TalentAssessmentStatuses.Acknowledged)));
            }
        }
        var total = await q.CountAsync(ct);
        q = (f.SortBy?.ToLowerInvariant()) switch
        {
            "performance" => f.Descending ? q.OrderByDescending(a => a.PerformanceScorePercent) : q.OrderBy(a => a.PerformanceScorePercent),
            "potential" => f.Descending ? q.OrderByDescending(a => a.PotentialScorePercent) : q.OrderBy(a => a.PotentialScorePercent),
            "status" => f.Descending ? q.OrderByDescending(a => a.Status) : q.OrderBy(a => a.Status),
            _ => f.Descending ? q.OrderByDescending(a => a.AssessmentId) : q.OrderBy(a => a.AssessmentId)
        };
        var page = Math.Max(1, f.Page); var size = Math.Clamp(f.PageSize, 1, 200);
        var rows = await q.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var items = await TalentProjection.EnrichAsync(db, actor.OrganisationId, rows, ct);
        return new TalentPagedResult<TalentAssessmentListItemDto>(items, total, page, size);
    }

    public async Task<TalentAssessmentDetailDto?> GetAsync(int assessmentId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await using var db = await Factory.CreateDbContextAsync(ct);
        var a = await db.TalentAssessments.AsNoTracking().SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.IsValid, ct);
        if (a is null) return null;
        var (allowed, isEvaluator, isSelf, privileged) = await AccessAsync(db, actor, a, ct);
        if (!allowed) throw new UnauthorizedAccessException("You are not authorised to view this talent assessment.");
        var header = (await TalentProjection.EnrichAsync(db, actor.OrganisationId, [a], ct))[0];
        var fw = await db.TalentFrameworkVersions.AsNoTracking().Include(v => v.Framework).SingleAsync(v => v.AssessmentFrameworkVersionId == a.AssessmentFrameworkVersionId, ct);
        var dto = await TalentFrameworkService.ToDtoAsync(db, fw.Framework!, fw, ct);
        var evaluators = await db.TalentEvaluators.AsNoTracking().Where(e => e.AssessmentId == assessmentId && e.IsValid).ToListAsync(ct);
        var mine = evaluators.Where(e => e.EvaluatorIndividualId == actor.IndividualId && e.SourceType != TalentEvaluatorSources.SystemEvidence).OrderBy(e => e.SourceType == TalentEvaluatorSources.SelfAssessment ? 1 : 0).ToList();
        var myRow = mine.FirstOrDefault();
        var ratings = await db.TalentRatings.AsNoTracking().Where(r => r.AssessmentId == assessmentId && r.IsValid).ToListAsync(ct);
        var names = await NamesAsync(db, evaluators.Select(e => e.EvaluatorIndividualId), ct);
        var canSeeConfidential = await actor.HasAsync(TalentPermissions.ViewConfidentialFeedback);
        var showEvaluatorIdentity = privileged || canSeeConfidential;
        var evalDtos = evaluators.Where(e => e.SourceType != TalentEvaluatorSources.SystemEvidence).Select(e => new TalentEvaluatorDto(e.AssessmentEvaluatorId,
            showEvaluatorIdentity || e.EvaluatorIndividualId == actor.IndividualId || !TalentEvaluatorSources.Is360Source(e.SourceType) ? e.EvaluatorIndividualId : 0,
            showEvaluatorIdentity || e.EvaluatorIndividualId == actor.IndividualId || !TalentEvaluatorSources.Is360Source(e.SourceType) ? names.GetValueOrDefault(e.EvaluatorIndividualId) : "Confidential",
            e.SourceType, e.CompletesPerformance, e.CompletesPotential, e.Status, e.EvaluatorIndividualId == actor.IndividualId)).ToList();
        var myIds = mine.Select(m => m.AssessmentEvaluatorId).ToHashSet();
        var myRatings = ratings.Where(r => myIds.Contains(r.AssessmentEvaluatorId)).Select(r => new TalentRatingDto(r.AssessmentCriterionId, r.SourceType, r.RatingState, r.RatingValue, r.Comment, r.EvidenceReference)).ToList();

        var submittedIds = evaluators.Where(e => e.Status == "Submitted" || e.SourceType == TalentEvaluatorSources.SystemEvidence).Select(e => e.AssessmentEvaluatorId).ToHashSet();
        var scoringRatings = ratings.Where(r => submittedIds.Contains(r.AssessmentEvaluatorId) || myIds.Contains(r.AssessmentEvaluatorId)).ToList();
        var (cfg, _) = await LoadConfigAsync(db, a.AssessmentFrameworkVersionId, ct);
        TalentScoringResult? result = null;
        try { result = scoring.Calculate(cfg, scoringRatings.Select(r => new ScoringRating(r.AssessmentCriterionId, r.SourceType, r.AssessmentEvaluatorId, r.RatingState, r.RatingValue)).ToList()); } catch (TalentScoringException) { }

        // Aggregated ratings never expose individual 360 / self feedback to non-authorised viewers.
        var aggregated = new List<TalentRatingDto>();
        if (privileged || canSeeConfidential || IsFinal(a.Status) && !isSelf)
            aggregated = [.. scoringRatings.Where(r => r.RatingState == TalentRatingStates.Rated && (canSeeConfidential || privileged || !TalentEvaluatorSources.Is360Source(r.SourceType)) && r.SourceType != TalentEvaluatorSources.SelfAssessment)
                .GroupBy(r => (r.AssessmentCriterionId, r.SourceType)).Select(g => new TalentRatingDto(g.Key.AssessmentCriterionId, g.Key.SourceType, TalentRatingStates.Rated, g.Average(x => x.RatingValue), null, null))];

        var evidence = isSelf && !isEvaluator ? [] : await db.TalentEvidence.AsNoTracking().Where(e => e.AssessmentId == assessmentId && e.IsValid).OrderBy(e => e.SourceModule).ToListAsync(ct);
        var showScores = !(isSelf && !IsFinal(a.Status)) && (isEvaluator || privileged || IsFinal(a.Status) || await actor.HasAsync(TalentPermissions.ViewOrganisation) || await actor.HasAsync(TalentPermissions.ViewDepartment) || await actor.HasAsync(TalentPermissions.ViewTeam));
        TalentDimensionSummaryDto Sum(DimensionScoreResult? d, string dim) => d is null || !showScores
            ? new(dim, null, TalentBands.Unclassified, d?.CompletenessPercent ?? 0, d?.EvidenceCoveragePercent ?? 0, d?.MissingMandatoryCriteria ?? [], false)
            : new(dim, d.ScorePercent, d.Band, d.CompletenessPercent, d.EvidenceCoveragePercent, d.MissingMandatoryCriteria, d.IsComplete);
        var editable = Editable.Contains(a.Status) || a.Status == TalentAssessmentStatuses.Submitted;
        var canSubmit = isEvaluator && myRow is not null && myRow.Status != "Submitted" && Editable.Contains(a.Status) && (myRow.SourceType == TalentEvaluatorSources.SelfAssessment || await actor.HasAsync(TalentPermissions.SubmitAssessment));
        var hasPendingAdj = await db.TalentCalibrationAdjustments.AsNoTracking().AnyAsync(x => x.AssessmentId == assessmentId && x.ApprovalStatus == "Pending" && x.IsValid, ct);
        var canCal = await actor.HasAsync(TalentPermissions.Calibrate) && (a.Status is TalentAssessmentStatuses.Submitted or TalentAssessmentStatuses.Calibration);
        var canApprove = await actor.HasAsync(TalentPermissions.Approve) && a.Status is TalentAssessmentStatuses.Submitted or TalentAssessmentStatuses.Calibration or TalentAssessmentStatuses.PendingApproval && !hasPendingAdj && !isSelf;
        var canFin = await actor.HasAsync(TalentPermissions.Finalise) && a.Status == TalentAssessmentStatuses.Approved && !isSelf;
        var canReopen = await actor.HasAsync(TalentPermissions.Reopen) && (IsFinal(a.Status) || a.Status is TalentAssessmentStatuses.Approved or TalentAssessmentStatuses.Submitted or TalentAssessmentStatuses.PendingApproval or TalentAssessmentStatuses.Calibration);
        _ = editable;
        return new TalentAssessmentDetailDto(header, fw.Framework!.Name, fw.VersionNumber, dto.Criteria, dto.RatingScale, evalDtos, myRatings, aggregated, evidence.Select(e => new TalentEvidenceDto(e.AssessmentEvidenceId, e.AssessmentCriterionId,
            e.SourceModule, e.SourceReference, e.Summary, e.SuggestedRatingValue, e.IsSystemGenerated, e.ContextNote)).ToList(), Sum(result?.Performance, TalentDimensions.Performance), Sum(result?.Potential, TalentDimensions.Potential),
            result?.CanFinalise ?? false, a.CareerAspiration, a.CareerPathway, canSubmit, canCal, canApprove, canFin, canReopen, isSelf, myRow?.ConcurrencyVersion ?? a.ConcurrencyVersion, myRow?.SourceType, myRow?.Status ?? "None");
    }

    public async Task<TalentActionResult> SaveRatingsAsync(SaveTalentRatingsRequest r, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await using var db = await Factory.CreateDbContextAsync(ct);
        var a = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == r.AssessmentId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (a is null) return TalentActionResult.Fail("Assessment not found.");
        if (!Editable.Contains(a.Status)) return TalentActionResult.Fail("This assessment is no longer open for evaluator input.");
        var ev = await db.TalentEvaluators.SingleOrDefaultAsync(e => e.AssessmentId == a.AssessmentId && e.EvaluatorIndividualId == actor.IndividualId && e.SourceType == r.SourceType && e.IsValid, ct);
        if (ev is null || r.SourceType == TalentEvaluatorSources.SystemEvidence) throw new UnauthorizedAccessException("You are not an assigned evaluator for this assessment.");
        if (ev.SourceType != TalentEvaluatorSources.SelfAssessment) await RequireAsync(actor, TalentPermissions.SubmitAssessment);
        if (ev.Status == "Submitted") return TalentActionResult.Fail("You have already submitted this assessment.");
        if (ev.ConcurrencyVersion != r.ConcurrencyVersion) return TalentActionResult.Fail("This assessment was changed in another session. Reload to continue.");

        var (cfg, version) = await LoadConfigAsync(db, a.AssessmentFrameworkVersionId, ct);
        var crits = cfg.Criteria.Where(c => c.IsActive).ToDictionary(c => c.CriterionId);
        var mandatoryEvidence = await db.TalentCriteria.AsNoTracking().Where(c => c.AssessmentFrameworkVersionId == a.AssessmentFrameworkVersionId).ToDictionaryAsync(c => c.AssessmentCriterionId, c => c.MandatoryEvidence, ct);
        var existing = await db.TalentRatings.Where(x => x.AssessmentEvaluatorId == ev.AssessmentEvaluatorId && x.IsValid).ToListAsync(ct);
        foreach (var x in r.Ratings)
        {
            if (!crits.TryGetValue(x.CriterionId, out var crit)) return TalentActionResult.Fail("A rating references a criterion that is not part of this assessment.");
            if ((crit.Dimension == TalentDimensions.Performance && !ev.CompletesPerformance) || (crit.Dimension == TalentDimensions.Potential && !ev.CompletesPotential)) return TalentActionResult.Fail($"You are not assigned to rate {crit.Dimension.ToLowerInvariant()} criteria.");
            if (x.RatingState is not (TalentRatingStates.Rated or TalentRatingStates.NotApplicable or TalentRatingStates.NotAssessed or TalentRatingStates.InsufficientEvidence)) return TalentActionResult.Fail("Unknown rating state.");
            if (x.RatingState == TalentRatingStates.Rated && (x.Value is null || x.Value < 1 || x.Value > version.MaxRatingValue)) return TalentActionResult.Fail($"Ratings must be between 1 and {version.MaxRatingValue}.");
        }
        if (r.Submit)
        {
            foreach (var crit in cfg.Criteria.Where(c => c.IsActive && c.IsMandatory && ((c.Dimension == TalentDimensions.Performance && ev.CompletesPerformance) || (c.Dimension == TalentDimensions.Potential && ev.CompletesPotential))))
            {
                var x = r.Ratings.FirstOrDefault(y => y.CriterionId == crit.CriterionId);
                if (x is null || x.RatingState == TalentRatingStates.NotAssessed) return TalentActionResult.Fail($"Criterion {crit.Code} must be rated, marked Not Applicable, or marked Insufficient Evidence before submission.");
            }
            foreach (var x in r.Ratings.Where(y => y.RatingState == TalentRatingStates.Rated))
            {
                var extreme = x.Value <= version.ExtremeLowRatingThreshold || x.Value >= version.ExtremeHighRatingThreshold;
                if (extreme && version.RequireCommentsForExtremeRatings && string.IsNullOrWhiteSpace(x.Comment)) return TalentActionResult.Fail($"A comment is required for extreme rating on {crits[x.CriterionId].Code}.");
                if (extreme && version.RequireEvidenceForExtremeRatings && mandatoryEvidence.GetValueOrDefault(x.CriterionId) && string.IsNullOrWhiteSpace(x.EvidenceReference) && string.IsNullOrWhiteSpace(x.Comment))
                    return TalentActionResult.Fail($"Supporting evidence is required for extreme rating on {crits[x.CriterionId].Code}.");
            }
        }
        foreach (var x in r.Ratings)
        {
            var row = existing.FirstOrDefault(e => e.AssessmentCriterionId == x.CriterionId);
            if (row is null) { row = new TalentAssessmentRating { AssessmentId = a.AssessmentId, AssessmentEvaluatorId = ev.AssessmentEvaluatorId, AssessmentCriterionId = x.CriterionId, SourceType = ev.SourceType, CreatedByUserId = actor.UserId }; db.TalentRatings.Add(row); }
            row.RatingState = x.RatingState; row.RatingValue = x.RatingState == TalentRatingStates.Rated ? x.Value : null; row.Comment = x.Comment?.Trim(); row.EvidenceReference = x.EvidenceReference?.Trim(); row.UpdatedAtUtc = DateTime.UtcNow; row.ConcurrencyVersion++;
        }
        ev.OverallComment = r.OverallComment?.Trim(); ev.UpdatedAtUtc = DateTime.UtcNow; ev.UpdatedByUserId = actor.UserId; ev.ConcurrencyVersion++;
        ev.Status = r.Submit ? "Submitted" : "Draft"; if (r.Submit) ev.SubmittedAtUtc = DateTime.UtcNow;
        if (ev.SourceType == TalentEvaluatorSources.SelfAssessment) { a.CareerAspiration = r.CareerAspiration?.Trim(); if (TalentCareerPathways.All.Contains(r.CareerPathway ?? "")) a.CareerPathway = r.CareerPathway; }
        if (a.Status is TalentAssessmentStatuses.PendingAssessment) a.Status = TalentAssessmentStatuses.InProgress;
        a.UpdatedAtUtc = DateTime.UtcNow; a.UpdatedByUserId = actor.UserId; a.ConcurrencyVersion++;
        var cycle = await db.TalentCycles.SingleAsync(c => c.AssessmentCycleId == a.AssessmentCycleId, ct);
        if (cycle.Status == TalentCycleStatuses.Published) { cycle.Status = TalentCycleStatuses.InProgress; cycle.ConcurrencyVersion++; }
        await db.SaveChangesAsync(ct);
        if (r.Submit)
        {
            await RecalculateInternalAsync(db, actor, a, ct);
            await db.SaveChangesAsync(ct);
            await AuditAsync(actor, "AssessmentSubmitted", "TalentAssessment", a.AssessmentId, $"{ev.SourceType} input submitted for a talent assessment (no scores logged).");
        }
        return TalentActionResult.Ok(r.Submit ? "Assessment submitted." : "Draft saved.", a.AssessmentId);
    }

    public async Task<TalentActionResult> RecalculateAsync(int assessmentId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageCycles, TalentPermissions.Calibrate);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var a = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == actor.OrganisationId && x.IsValid, ct);
        if (a is null) return TalentActionResult.Fail("Assessment not found.");
        if (!PreApproval.Contains(a.Status)) return TalentActionResult.Fail("Approved or finalised assessments are never recalculated automatically. Reopen the assessment first.");
        await RecalculateInternalAsync(db, actor, a, ct);
        await db.SaveChangesAsync(ct);
        return TalentActionResult.Ok("Scores recalculated on the server.", assessmentId);
    }

    /// <summary>Server-side scoring. Stores immutable snapshots, never modifies submitted ratings, and updates the active placement.</summary>
    internal async Task RecalculateInternalAsync(HrmTeContext db, TalentActor actor, TalentAssessment a, CancellationToken ct)
    {
        var (cfg, version) = await LoadConfigAsync(db, a.AssessmentFrameworkVersionId, ct);
        var evaluators = await db.TalentEvaluators.AsNoTracking().Where(e => e.AssessmentId == a.AssessmentId && e.IsValid).ToListAsync(ct);
        var submitted = evaluators.Where(e => e.Status == "Submitted" || e.SourceType == TalentEvaluatorSources.SystemEvidence).Select(e => e.AssessmentEvaluatorId).ToHashSet();
        var ratings = (await db.TalentRatings.AsNoTracking().Where(r => r.AssessmentId == a.AssessmentId && r.IsValid).ToListAsync(ct)).Where(r => submitted.Contains(r.AssessmentEvaluatorId))
            .Select(r => new ScoringRating(r.AssessmentCriterionId, r.SourceType, r.AssessmentEvaluatorId, r.RatingState, r.RatingValue)).ToList();
        var evidence = (await db.TalentEvidence.AsNoTracking().Where(e => e.AssessmentId == a.AssessmentId && e.IsValid && e.AssessmentCriterionId != null).GroupBy(e => e.AssessmentCriterionId!.Value).Select(g => new { Id = g.Key, N = g.Count() }).ToListAsync(ct))
            .Select(e => new ScoringEvidenceCoverage(e.Id, e.N)).ToList();
        var original = scoring.Calculate(cfg, ratings, evidence);

        // Approved calibration adjustments produce a separate calibrated result; original evaluator ratings stay untouched.
        var adjustments = await db.TalentCalibrationAdjustments.AsNoTracking().Where(x => x.AssessmentId == a.AssessmentId && x.ApprovalStatus == "Approved" && x.IsValid).OrderBy(x => x.ProposedAtUtc).ToListAsync(ct);
        var final = original; var calibrated = false;
        if (adjustments.Count > 0)
        {
            calibrated = true;
            var adjusted = ratings.ToList();
            foreach (var adj in adjustments.Where(x => x.AssessmentCriterionId != null))
            {
                adjusted.RemoveAll(r => r.CriterionId == adj.AssessmentCriterionId && (adj.SourceType == null || r.SourceType == adj.SourceType));
                adjusted.Add(new ScoringRating(adj.AssessmentCriterionId!.Value, adj.SourceType ?? TalentEvaluatorSources.DirectSupervisor, -1, TalentRatingStates.Rated, adj.ProposedValue));
            }
            var recalculated = scoring.Calculate(cfg, adjusted, evidence);
            var perfOverride = adjustments.LastOrDefault(x => x.AssessmentCriterionId == null && x.Dimension == TalentDimensions.Performance)?.ProposedValue;
            var potOverride = adjustments.LastOrDefault(x => x.AssessmentCriterionId == null && x.Dimension == TalentDimensions.Potential)?.ProposedValue;
            var perf = perfOverride is null ? recalculated.Performance : recalculated.Performance with { ScorePercent = perfOverride, Band = scoring.Classify(perfOverride.Value, cfg.LowUpperThreshold, cfg.HighLowerThreshold) };
            var pot = potOverride is null ? recalculated.Potential : recalculated.Potential with { ScorePercent = potOverride, Band = scoring.Classify(potOverride.Value, cfg.LowUpperThreshold, cfg.HighLowerThreshold) };
            var box = recalculated.CanFinalise && perf.ScorePercent.HasValue && pot.ScorePercent.HasValue ? TalentDefaults.ResolveBox(perf.Band, pot.Band) : null;
            final = new TalentScoringResult(perf, pot, recalculated.CanFinalise, recalculated.IsInsufficientEvidence, box?.BoxNumber, box?.Code);
        }

        string Config() => System.Text.Json.JsonSerializer.Serialize(new { version.VersionNumber, cfg.LowUpperThreshold, cfg.HighLowerThreshold, cfg.MaxRating, cfg.MinimumEvaluatorSources,
            Criteria = cfg.Criteria.Select(c => new { c.Code, c.Dimension, c.WeightPercent }), Sources = cfg.SourceWeights }, Json);
        void Snapshot(TalentScoringResult r, bool isCalibrated) => db.TalentScoreSnapshots.Add(new TalentAssessmentScoreSnapshot
        {
            AssessmentId = a.AssessmentId, OrganisationId = a.OrganisationId, AssessmentFrameworkVersionId = a.AssessmentFrameworkVersionId, IsCalibrated = isCalibrated,
            PerformanceScorePercent = r.Performance.ScorePercent ?? 0m, PotentialScorePercent = r.Potential.ScorePercent ?? 0m, PerformanceBand = r.Performance.Band, PotentialBand = r.Potential.Band, BoxNumber = r.BoxNumber,
            CompletenessPercent = Math.Min(r.Performance.CompletenessPercent, r.Potential.CompletenessPercent), EvidenceCoveragePercent = (r.Performance.EvidenceCoveragePercent + r.Potential.EvidenceCoveragePercent) / 2m,
            ConfigurationJson = Config(), CriterionBreakdownJson = System.Text.Json.JsonSerializer.Serialize(r.Performance.Criteria.Concat(r.Potential.Criteria), Json),
            MissingItemsJson = System.Text.Json.JsonSerializer.Serialize(new { PerformanceMissing = r.Performance.MissingMandatoryCriteria, PotentialMissing = r.Potential.MissingMandatoryCriteria, PerformanceInsufficient = r.Performance.InsufficientSources, PotentialInsufficient = r.Potential.InsufficientSources }, Json), CalculatedByUserId = actor.UserId
        });
        Snapshot(original, false); if (calibrated) Snapshot(final, true);

        a.PerformanceScorePercent = final.Performance.ScorePercent; a.PotentialScorePercent = final.Potential.ScorePercent;
        a.PerformanceBand = final.Performance.Band; a.PotentialBand = final.Potential.Band; a.RecommendedBoxNumber = final.BoxNumber;
        a.CompletenessPercent = Math.Min(final.Performance.CompletenessPercent, final.Potential.CompletenessPercent);
        a.EvidenceCoveragePercent = (final.Performance.EvidenceCoveragePercent + final.Potential.EvidenceCoveragePercent) / 2m;
        var required = evaluators.Where(e => e.SourceType is not (TalentEvaluatorSources.SelfAssessment or TalentEvaluatorSources.SystemEvidence) && e.Status != "Declined").ToList();
        var allSubmitted = required.Count > 0 && required.All(e => e.Status == "Submitted");
        if (a.Status is TalentAssessmentStatuses.Reopened or TalentAssessmentStatuses.PendingAssessment or TalentAssessmentStatuses.Draft or TalentAssessmentStatuses.InProgress or TalentAssessmentStatuses.InsufficientEvidence or TalentAssessmentStatuses.Submitted)
            a.Status = !allSubmitted ? (a.Status == TalentAssessmentStatuses.Reopened ? TalentAssessmentStatuses.Reopened : TalentAssessmentStatuses.InProgress) : final.CanFinalise ? TalentAssessmentStatuses.Submitted : TalentAssessmentStatuses.InsufficientEvidence;

        var placement = await db.TalentPlacements.SingleOrDefaultAsync(p => p.AssessmentCycleId == a.AssessmentCycleId && p.IndividualId == a.IndividualId && p.JobId == a.JobId && p.IsActive && p.IsValid, ct);
        if (final.CanFinalise && final.BoxNumber is int box2)
        {
            if (placement is null) { placement = new TalentMatrixPlacement { AssessmentCycleId = a.AssessmentCycleId, AssessmentId = a.AssessmentId, OrganisationId = a.OrganisationId, IndividualId = a.IndividualId, JobId = a.JobId, CreatedByUserId = actor.UserId }; db.TalentPlacements.Add(placement); }
            if (!placement.IsFinal)
            {
                placement.OrganisationStructureId = a.OrganisationStructureId; placement.BoxNumber = box2; placement.PerformanceBand = final.Performance.Band; placement.PotentialBand = final.Potential.Band;
                placement.PerformanceScorePercent = final.Performance.ScorePercent ?? 0m; placement.PotentialScorePercent = final.Potential.ScorePercent ?? 0m; placement.IsCalibrated = calibrated; placement.PlacedAtUtc = DateTime.UtcNow;
            }
        }
        else if (placement is { IsFinal: false }) placement.IsActive = false;
    }
}
