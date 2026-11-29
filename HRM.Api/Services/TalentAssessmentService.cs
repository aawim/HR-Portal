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

public sealed class TalentAssessmentService(
    IDbContextFactory<HrmTeContext> factory,
    IUserAccessService access,
    ITalentScoringService scoring) : ITalentAssessmentService
{
    private sealed record Scope(int Org, int User, int Person, bool OrganisationView);

    private async Task<Scope> ScopeAsync(string? actionPermission = null)
    {
        var actor = await access.RequireContextAsync();
        var org = await access.GetCurrentOrganisationIdAsync();
        if (org <= 0 || (!actor.IsSuperAdministrator && !await access.HasOrganisationAccessAsync(org)))
            throw new UnauthorizedAccessException("Select an organisation you can access.");
        var manager = actor.IsSuperAdministrator || actor.IsOrganisationAdmin || actor.IsHRHead || actor.IsHRManager;
        var organisationView = manager || actor.IsHRStaff || await access.HasPermissionAsync(TalentPermissions.ViewOrganisation);
        if (actionPermission is not null && !manager && !await access.HasPermissionAsync(actionPermission))
            throw new UnauthorizedAccessException($"The {actionPermission} permission is required.");
        return new(org, actor.UserId, actor.IndividualId, organisationView || actionPermission is not null);
    }

    private static string Name(Individual? person) => person is null ? "Employee" :
        string.Join(' ', new[] { person.FirstNameEnglish, person.MiddleNameEnglish, person.LastNameEnglish }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private static IQueryable<TalentAssessment> Visible(IQueryable<TalentAssessment> query, Scope scope, HrmTeContext db) =>
        scope.OrganisationView ? query : query.Where(x => x.IndividualId == scope.Person ||
            db.TalentEvaluators.Any(e => e.AssessmentId == x.AssessmentId && e.EvaluatorIndividualId == scope.Person && e.IsValid));

    public async Task<TalentPagedResult<TalentAssessmentListItemDto>> ListAsync(TalentAssessmentFilter filter, CancellationToken ct = default)
    {
        var scope = await ScopeAsync(); await using var db = await factory.CreateDbContextAsync(ct);
        var query = Visible(db.TalentAssessments.AsNoTracking().Where(x => x.OrganisationId == scope.Org && x.IsValid), scope, db);
        if (filter.CycleId.HasValue) query = query.Where(x => x.AssessmentCycleId == filter.CycleId);
        if (!string.IsNullOrWhiteSpace(filter.Status)) query = query.Where(x => x.Status == filter.Status);
        if (filter.OrganisationStructureId.HasValue) query = query.Where(x => x.OrganisationStructureId == filter.OrganisationStructureId);
        if (filter.JobTypeId.HasValue) query = query.Where(x => db.Jobs.Any(j => j.JobId == x.JobId && j.JobTypeId == filter.JobTypeId));
        if (filter.BoxNumber.HasValue) query = query.Where(x => x.RecommendedBoxNumber == filter.BoxNumber);
        if (filter.PendingOnly) query = query.Where(x => x.Status != TalentAssessmentStatuses.Finalised && x.Status != TalentAssessmentStatuses.Acknowledged);
        if (filter.MineAsEvaluator) query = query.Where(x => db.TalentEvaluators.Any(e => e.AssessmentId == x.AssessmentId && e.EvaluatorIndividualId == scope.Person && e.IsValid));
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(x => db.Individuals.Any(i => i.BusinessEntityId == x.IndividualId &&
                (i.FirstNameEnglish.Contains(term) || (i.LastNameEnglish != null && i.LastNameEnglish.Contains(term)))));
        }
        var total = await query.CountAsync(ct); var page = Math.Max(1, filter.Page); var size = Math.Clamp(filter.PageSize, 1, 200);
        var rows = await query.OrderByDescending(x => x.AssessmentCycleId).ThenBy(x => x.IndividualId).Skip((page - 1) * size).Take(size)
            .Select(x => new { Assessment = x, CycleName = db.TalentCycles.Where(c => c.AssessmentCycleId == x.AssessmentCycleId).Select(c => c.Name).FirstOrDefault(),
                Person = db.Individuals.FirstOrDefault(i => i.BusinessEntityId == x.IndividualId),
                BoxName = db.TalentMatrixCategories.Where(b => b.OrganisationId == scope.Org && b.BoxNumber == x.RecommendedBoxNumber && b.IsValid).Select(b => b.Name).FirstOrDefault(),
                HasPlan = db.TalentDevelopmentPlans.Any(p => p.AssessmentId == x.AssessmentId && p.IsValid) }).ToListAsync(ct);
        return new(rows.Select(x => Item(x.Assessment, x.CycleName ?? "Assessment cycle", Name(x.Person), x.BoxName, x.HasPlan)).ToList(), total, page, size);
    }

    private static TalentAssessmentListItemDto Item(TalentAssessment x, string cycle, string employee, string? box, bool plan) =>
        new(x.AssessmentId, x.AssessmentCycleId, cycle, x.IndividualId, employee, null, null, null, x.JobId, x.OrganisationStructureId, x.Status,
            x.PerformanceScorePercent, x.PotentialScorePercent, x.PerformanceBand, x.PotentialBand, x.RecommendedBoxNumber, box,
            x.CompletenessPercent, x.EvidenceCoveragePercent, plan, x.Status is TalentAssessmentStatuses.Finalised or TalentAssessmentStatuses.Acknowledged);

    public async Task<TalentAssessmentDetailDto?> GetAsync(int assessmentId, CancellationToken ct = default)
    {
        var scope = await ScopeAsync(); await using var db = await factory.CreateDbContextAsync(ct);
        var assessment = await Visible(db.TalentAssessments.AsNoTracking().Where(x => x.AssessmentId == assessmentId && x.OrganisationId == scope.Org && x.IsValid), scope, db)
            .Include(x => x.Evaluators).Include(x => x.Ratings).Include(x => x.Evidence).SingleOrDefaultAsync(ct);
        if (assessment is null) return null;
        var cycle = await db.TalentCycles.AsNoTracking().SingleAsync(x => x.AssessmentCycleId == assessment.AssessmentCycleId, ct);
        var person = await db.Individuals.AsNoTracking().SingleOrDefaultAsync(x => x.BusinessEntityId == assessment.IndividualId, ct);
        var version = await db.TalentFrameworkVersions.AsNoTracking().Include(x => x.Framework).Include(x => x.Criteria).ThenInclude(x => x.RatingDescriptions)
            .Include(x => x.CriterionWeights).Include(x => x.RatingScales).SingleAsync(x => x.AssessmentFrameworkVersionId == assessment.AssessmentFrameworkVersionId, ct);
        var weights = version.CriterionWeights.ToDictionary(x => x.AssessmentCriterionId, x => x.WeightPercent);
        var criteria = version.Criteria.OrderBy(x => x.SortOrder).Select(x => new TalentCriterionDto(x.AssessmentCriterionId, x.Code, x.Dimension, x.Name, x.Description,
            weights.GetValueOrDefault(x.AssessmentCriterionId), x.IsMandatory, x.MandatoryEvidence, x.SortOrder,
            x.RatingDescriptions.OrderBy(r => r.RatingValue).Select(r => new TalentRatingAnchorDto(r.RatingValue, r.BehavioralAnchor)).ToList())).ToList();
        var evaluatorPeople = await db.Individuals.AsNoTracking().Where(x => assessment.Evaluators.Select(e => e.EvaluatorIndividualId).Contains(x.BusinessEntityId)).ToDictionaryAsync(x => x.BusinessEntityId, ct);
        var mine = assessment.Evaluators.FirstOrDefault(x => x.EvaluatorIndividualId == scope.Person && x.IsValid);
        var boxName = assessment.RecommendedBoxNumber.HasValue ? await db.TalentMatrixCategories.Where(x => x.OrganisationId == scope.Org && x.BoxNumber == assessment.RecommendedBoxNumber && x.IsValid).Select(x => x.Name).FirstOrDefaultAsync(ct) : null;
        var header = Item(assessment, cycle.Name, Name(person), boxName, await db.TalentDevelopmentPlans.AnyAsync(x => x.AssessmentId == assessmentId && x.IsValid, ct));
        var perf = Summary(TalentDimensions.Performance, assessment.PerformanceScorePercent, assessment.PerformanceBand, assessment);
        var pot = Summary(TalentDimensions.Potential, assessment.PotentialScorePercent, assessment.PotentialBand, assessment);
        var canManage = scope.OrganisationView;
        return new(header, version.Framework?.Name ?? "Talent framework", version.VersionNumber, criteria,
            version.RatingScales.OrderBy(x => x.RatingValue).Select(x => new TalentRatingScaleDto(x.RatingValue, x.Label, x.Description)).ToList(),
            assessment.Evaluators.Where(x => x.IsValid).Select(x => new TalentEvaluatorDto(x.AssessmentEvaluatorId, x.EvaluatorIndividualId,
                evaluatorPeople.TryGetValue(x.EvaluatorIndividualId, out var p) ? Name(p) : null, x.SourceType, x.CompletesPerformance, x.CompletesPotential, x.Status, x.EvaluatorIndividualId == scope.Person)).ToList(),
            assessment.Ratings.Where(x => x.IsValid && x.AssessmentEvaluatorId == mine?.AssessmentEvaluatorId).Select(Rating).ToList(),
            canManage ? assessment.Ratings.Where(x => x.IsValid).Select(Rating).ToList() : [],
            assessment.Evidence.Where(x => x.IsValid).Select(x => new TalentEvidenceDto(x.AssessmentEvidenceId, x.AssessmentCriterionId, x.SourceModule, x.SourceReference, x.Summary, x.SuggestedRatingValue, x.IsSystemGenerated, x.ContextNote)).ToList(),
            perf, pot, assessment.PerformanceScorePercent.HasValue && assessment.PotentialScorePercent.HasValue,
            assessment.CareerAspiration, assessment.CareerPathway, mine is not null && mine.Status != "Submitted",
            canManage && assessment.Status == TalentAssessmentStatuses.Submitted,
            canManage && assessment.Status is TalentAssessmentStatuses.Submitted or TalentAssessmentStatuses.Calibration or TalentAssessmentStatuses.PendingApproval,
            canManage && assessment.Status == TalentAssessmentStatuses.Approved,
            canManage && assessment.Status is TalentAssessmentStatuses.Finalised or TalentAssessmentStatuses.Acknowledged, assessment.IndividualId == scope.Person,
            assessment.ConcurrencyVersion, mine?.SourceType, mine?.Status ?? "NotAssigned");
    }

    private static TalentRatingDto Rating(TalentAssessmentRating x) => new(x.AssessmentCriterionId, x.SourceType, x.RatingState, x.RatingValue, x.Comment, x.EvidenceReference);
    private static TalentDimensionSummaryDto Summary(string dimension, decimal? score, string? band, TalentAssessment a) =>
        new(dimension, score, band ?? TalentBands.Unclassified, a.CompletenessPercent, a.EvidenceCoveragePercent, [], score.HasValue);

    public async Task<TalentActionResult> SaveRatingsAsync(SaveTalentRatingsRequest request, CancellationToken ct = default)
    {
        var scope = await ScopeAsync(); await using var db = await factory.CreateDbContextAsync(ct);
        var assessment = await db.TalentAssessments.Include(x => x.Evaluators).Include(x => x.Ratings)
            .SingleOrDefaultAsync(x => x.AssessmentId == request.AssessmentId && x.OrganisationId == scope.Org && x.IsValid, ct);
        if (assessment is null) return TalentActionResult.Fail("Assessment was not found.");
        if (assessment.Status is TalentAssessmentStatuses.Finalised or TalentAssessmentStatuses.Acknowledged) return TalentActionResult.Fail("Finalised assessments cannot be edited.");
        if (assessment.ConcurrencyVersion != request.ConcurrencyVersion) return TalentActionResult.Fail("This assessment changed after it was opened. Refresh and try again.");
        var evaluator = assessment.Evaluators.SingleOrDefault(x => x.EvaluatorIndividualId == scope.Person && x.SourceType == request.SourceType && x.IsValid);
        if (evaluator is null) return TalentActionResult.Fail("You are not assigned as this evaluator source.");
        if (evaluator.Status == "Submitted") return TalentActionResult.Fail("This evaluator submission is already complete.");
        var frameworkRules = await db.TalentFrameworkVersions.AsNoTracking().SingleAsync(x => x.AssessmentFrameworkVersionId == assessment.AssessmentFrameworkVersionId, ct);
        var validCriteria = await db.TalentCriteria.Where(x => x.AssessmentFrameworkVersionId == assessment.AssessmentFrameworkVersionId && x.IsActive && x.IsValid).Select(x => x.AssessmentCriterionId).ToListAsync(ct);
        foreach (var input in request.Ratings)
        {
            if (!validCriteria.Contains(input.CriterionId)) return TalentActionResult.Fail("A rating references a criterion outside this framework version.");
            if (input.RatingState is not (TalentRatingStates.Rated or TalentRatingStates.NotApplicable or TalentRatingStates.NotAssessed or TalentRatingStates.InsufficientEvidence))
                return TalentActionResult.Fail("A rating contains an unsupported state.");
            if (input.RatingState == TalentRatingStates.Rated && (input.Value is < 1 or > 5)) return TalentActionResult.Fail("Ratings must be between 1 and 5.");
            var extreme = input.Value.HasValue && (input.Value <= frameworkRules.ExtremeLowRatingThreshold || input.Value >= frameworkRules.ExtremeHighRatingThreshold);
            if (extreme && frameworkRules.RequireCommentsForExtremeRatings && string.IsNullOrWhiteSpace(input.Comment))
                return TalentActionResult.Fail("Extreme ratings require a written justification.");
            if (extreme && frameworkRules.RequireEvidenceForExtremeRatings && string.IsNullOrWhiteSpace(input.EvidenceReference))
                return TalentActionResult.Fail("Extreme ratings require an evidence reference.");
            var row = assessment.Ratings.SingleOrDefault(x => x.AssessmentEvaluatorId == evaluator.AssessmentEvaluatorId && x.AssessmentCriterionId == input.CriterionId && x.IsValid);
            row ??= new() { AssessmentEvaluatorId = evaluator.AssessmentEvaluatorId, AssessmentCriterionId = input.CriterionId, AssessmentId = assessment.AssessmentId,
                SourceType = evaluator.SourceType, CreatedByUserId = scope.User };
            if (row.AssessmentRatingId == 0) assessment.Ratings.Add(row);
            row.RatingState = input.RatingState; row.RatingValue = input.Value; row.Comment = input.Comment?.Trim(); row.EvidenceReference = input.EvidenceReference?.Trim();
        }
        evaluator.OverallComment = request.OverallComment?.Trim(); evaluator.Status = request.Submit ? "Submitted" : "Draft";
        evaluator.SubmittedAtUtc = request.Submit ? DateTime.UtcNow : null; assessment.CareerAspiration = request.CareerAspiration?.Trim(); assessment.CareerPathway = request.CareerPathway;
        assessment.Status = request.Submit ? TalentAssessmentStatuses.InProgress : TalentAssessmentStatuses.Draft;
        assessment.UpdatedByUserId = scope.User; assessment.ConcurrencyVersion++;
        await db.SaveChangesAsync(ct);
        if (request.Submit) await RecalculateInternalAsync(db, assessment.AssessmentId, scope, ct);
        return TalentActionResult.Ok(request.Submit ? "Assessment ratings submitted." : "Assessment draft saved.", assessment.AssessmentId);
    }

    public async Task<TalentActionResult> CollectEvidenceAsync(int assessmentId, CancellationToken ct = default)
    {
        var scope = await ScopeAsync(); await using var db = await factory.CreateDbContextAsync(ct);
        var assessment = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == scope.Org && x.IsValid, ct);
        if (assessment is null) return TalentActionResult.Fail("Assessment was not found.");
        if (!scope.OrganisationView && assessment.IndividualId != scope.Person && !await db.TalentEvaluators.AnyAsync(x => x.AssessmentId == assessmentId && x.EvaluatorIndividualId == scope.Person && x.IsValid, ct))
            throw new UnauthorizedAccessException("You cannot collect evidence for this assessment.");
        var job = await db.Jobs.AsNoTracking().SingleOrDefaultAsync(x => x.JobId == assessment.JobId && x.OrganisationID == scope.Org, ct);
        if (job is null) return TalentActionResult.Fail("The employee job snapshot is unavailable.");
        var cycle = await db.TalentCycles.AsNoTracking().SingleAsync(x => x.AssessmentCycleId == assessment.AssessmentCycleId, ct);
        var criteria = await db.TalentCriteria.AsNoTracking().Where(x => x.AssessmentFrameworkVersionId == assessment.AssessmentFrameworkVersionId && x.IsValid && x.IsActive).ToDictionaryAsync(x => x.Code, x => x.AssessmentCriterionId, ct);
        var existing = (await db.TalentEvidence.AsNoTracking().Where(x => x.AssessmentId == assessmentId && x.IsValid).Select(x => new { x.SourceModule, x.SourceReference }).ToListAsync(ct))
            .Select(x => $"{x.SourceModule}|{x.SourceReference}").ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = 0;
        void Add(string module, string reference, string summary, string? criterionCode = null, decimal? suggested = null)
        {
            if (!existing.Add($"{module}|{reference}")) return;
            db.TalentEvidence.Add(new() { AssessmentId = assessmentId, OrganisationId = scope.Org, AssessmentCriterionId = criterionCode is not null && criteria.TryGetValue(criterionCode, out var id) ? id : null,
                SourceModule = module, SourceReference = reference, Summary = summary, SuggestedRatingValue = suggested, IsSystemGenerated = true, CreatedByUserId = scope.User }); added++;
        }
        Add("JobHistory", $"job:{job.JobId}:{job.JoinedDate:yyyyMMdd}", $"Active employment from {job.JoinedDate:dd MMM yyyy}" + (job.TerminatedDate.HasValue ? $" to {job.TerminatedDate:dd MMM yyyy}." : "."), "PERF_RELIABILITY");

        var evaluations = await db.Evaluations.AsNoTracking().Include(x => x.Scores).Where(x => x.OrganisationId == scope.Org && x.StaffId == assessment.IndividualId &&
            x.EvaluationDate >= cycle.PeriodStart && x.EvaluationDate <= cycle.PeriodEnd && (x.Status == "Submitted" || x.Status == "Finalised" || x.Status == "Acknowledged")).ToListAsync(ct);
        foreach (var evaluation in evaluations)
        {
            Add("Evaluation", $"evaluation:{evaluation.EvaluationId}", $"{evaluation.TemplateName} ({evaluation.Period}) recorded an overall rating of {evaluation.OverallRating:0.##}.", "PERF_KPI", Math.Clamp(evaluation.OverallRating, 1m, 5m));
            foreach (var score in evaluation.Scores)
            {
                var text = $"{score.Category} {score.CriteriaName}".ToLowerInvariant();
                var code = text.Contains("quality") ? "PERF_QUALITY" : text.Contains("team") || text.Contains("collabor") ? "PERF_TEAM" :
                    text.Contains("compet") ? "PERF_COMP" : text.Contains("reliab") || text.Contains("attendance") ? "PERF_RELIABILITY" :
                    text.Contains("project") || text.Contains("task") || text.Contains("deliver") ? "PERF_DELIVERY" : "PERF_KPI";
                Add("Evaluation", $"evaluation-score:{score.ScoreId}", $"{score.CriteriaName}: {score.Score}/5" + (string.IsNullOrWhiteSpace(score.Comments) ? "." : $" — {score.Comments}"), code, Math.Clamp(score.Score, 1, 5));
            }
        }

        var projects = await db.ProjectMembers.AsNoTracking().Include(x => x.Project).Where(x => x.StaffId == assessment.IndividualId && x.Project.OrganisationId == scope.Org &&
            x.AssignedDate <= cycle.PeriodEnd && (!x.RemovedAt.HasValue || x.RemovedAt >= cycle.PeriodStart)).ToListAsync(ct);
        foreach (var member in projects)
            Add("Project", $"project-member:{member.ProjectMemberId}", $"Contributed to {member.Project.Name} as {member.Role}; project status {member.Project.Status}, progress {member.Project.ProgressPercentage}%.",
                member.Project.ProjectManagerStaffId == assessment.IndividualId ? "POT_CAPABILITY" : "PERF_TEAM");

        var tasks = await db.ProjectTasks.AsNoTracking().Include(x => x.Project).Where(x => x.AssignedStaffId == assessment.IndividualId && x.Project.OrganisationId == scope.Org &&
            (x.StartDate ?? x.CreatedAt) <= cycle.PeriodEnd && (!x.ActualCompletionDate.HasValue || x.ActualCompletionDate >= cycle.PeriodStart)).ToListAsync(ct);
        foreach (var task in tasks)
            Add("Task", $"project-task:{task.TaskId}", $"{task.Title} ({task.Priority}) — {task.Status}, progress {task.Progress}%.", "PERF_DELIVERY", task.Status == "Completed" ? 4m : null);

        if (added > 0) await db.SaveChangesAsync(ct);
        return TalentActionResult.Ok(added == 0 ? "System evidence is already up to date." : $"Collected {added} system evidence item(s) from job history, evaluations, projects, and tasks.", assessmentId);
    }

    public async Task<TalentActionResult> RecalculateAsync(int assessmentId, CancellationToken ct = default)
    {
        var scope = await ScopeAsync(); await using var db = await factory.CreateDbContextAsync(ct);
        return await RecalculateInternalAsync(db, assessmentId, scope, ct);
    }

    private async Task<TalentActionResult> RecalculateInternalAsync(HrmTeContext db, int assessmentId, Scope scope, CancellationToken ct)
    {
        var assessment = await db.TalentAssessments.Include(x => x.Evaluators).Include(x => x.Ratings).Include(x => x.Evidence)
            .SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == scope.Org && x.IsValid, ct);
        if (assessment is null) return TalentActionResult.Fail("Assessment was not found.");
        if (assessment.Status is TalentAssessmentStatuses.Finalised or TalentAssessmentStatuses.Acknowledged)
            return TalentActionResult.Fail("Finalised assessments must be reopened before recalculation.");
        if (!scope.OrganisationView && assessment.IndividualId != scope.Person && !assessment.Evaluators.Any(x => x.EvaluatorIndividualId == scope.Person && x.IsValid))
            throw new UnauthorizedAccessException("You cannot recalculate this assessment.");
        var version = await db.TalentFrameworkVersions.Include(x => x.Criteria).Include(x => x.CriterionWeights).Include(x => x.SourceWeights)
            .SingleAsync(x => x.AssessmentFrameworkVersionId == assessment.AssessmentFrameworkVersionId, ct);
        var weights = version.CriterionWeights.Where(x => x.IsValid && x.IsActive).ToDictionary(x => x.AssessmentCriterionId, x => x.WeightPercent);
        var config = new ScoringConfiguration(version.Criteria.Where(x => x.IsValid).Select(x => new ScoringCriterion(x.AssessmentCriterionId, x.Code, x.Dimension, weights.GetValueOrDefault(x.AssessmentCriterionId), x.IsMandatory, x.IsActive)).ToList(),
            version.SourceWeights.Where(x => x.IsValid).Select(x => new ScoringSourceWeight(x.SourceType, x.PerformanceWeightPercent, x.PotentialWeightPercent, x.IncludeInNumericalScore, x.MinimumRespondentCount)).ToList(),
            version.LowUpperThreshold, version.HighLowerThreshold, version.MaxRatingValue, version.MinimumEvaluatorSources, version.AllowNotApplicableReweighting, version.AllowMissingSourceReweighting);
        var submitted = assessment.Evaluators.Where(x => x.IsValid && x.Status == "Submitted").Select(x => x.AssessmentEvaluatorId).ToHashSet();
        var result = scoring.Calculate(config, assessment.Ratings.Where(x => x.IsValid && submitted.Contains(x.AssessmentEvaluatorId))
            .Select(x => new ScoringRating(x.AssessmentCriterionId, x.SourceType, x.AssessmentEvaluatorId, x.RatingState, x.RatingValue)).ToList(),
            assessment.Evidence.Where(x => x.IsValid && x.AssessmentCriterionId.HasValue).GroupBy(x => x.AssessmentCriterionId!.Value).Select(x => new ScoringEvidenceCoverage(x.Key, x.Count())).ToList());
        assessment.PerformanceScorePercent = result.Performance.ScorePercent; assessment.PotentialScorePercent = result.Potential.ScorePercent;
        assessment.PerformanceBand = result.Performance.Band; assessment.PotentialBand = result.Potential.Band;
        assessment.CompletenessPercent = (result.Performance.CompletenessPercent + result.Potential.CompletenessPercent) / 2m;
        assessment.EvidenceCoveragePercent = (result.Performance.EvidenceCoveragePercent + result.Potential.EvidenceCoveragePercent) / 2m;
        assessment.RecommendedBoxNumber = result.BoxNumber; assessment.Status = result.CanFinalise ? TalentAssessmentStatuses.Submitted : TalentAssessmentStatuses.InsufficientEvidence;
        assessment.UpdatedByUserId = scope.User; assessment.ConcurrencyVersion++;
        if (result.Performance.ScorePercent.HasValue && result.Potential.ScorePercent.HasValue)
            db.TalentScoreSnapshots.Add(new() { AssessmentId = assessment.AssessmentId, OrganisationId = scope.Org, AssessmentFrameworkVersionId = assessment.AssessmentFrameworkVersionId,
                PerformanceScorePercent = result.Performance.ScorePercent.Value, PotentialScorePercent = result.Potential.ScorePercent.Value, PerformanceBand = result.Performance.Band,
                PotentialBand = result.Potential.Band, BoxNumber = result.BoxNumber, CompletenessPercent = assessment.CompletenessPercent, EvidenceCoveragePercent = assessment.EvidenceCoveragePercent,
                ConfigurationJson = JsonSerializer.Serialize(new { version.VersionNumber, version.LowUpperThreshold, version.HighLowerThreshold }),
                CriterionBreakdownJson = JsonSerializer.Serialize(new { Performance = result.Performance.Criteria, Potential = result.Potential.Criteria }),
                MissingItemsJson = JsonSerializer.Serialize(new { Performance = result.Performance.MissingMandatoryCriteria, Potential = result.Potential.MissingMandatoryCriteria }), CalculatedByUserId = scope.User });
        await db.SaveChangesAsync(ct); return TalentActionResult.Ok(result.CanFinalise ? "Assessment recalculated and ready for review." : "Assessment recalculated; more evidence or evaluator ratings are required.", assessmentId);
    }

    public Task<TalentActionResult> ApproveAsync(int assessmentId, string? comment, CancellationToken ct = default) => ChangeStatusAsync(assessmentId, TalentPermissions.Approve, TalentAssessmentStatuses.Approved, comment, ct);
    public Task<TalentActionResult> FinaliseAsync(int assessmentId, CancellationToken ct = default) => ChangeStatusAsync(assessmentId, TalentPermissions.Finalise, TalentAssessmentStatuses.Finalised, null, ct);

    private async Task<TalentActionResult> ChangeStatusAsync(int id, string permission, string status, string? comment, CancellationToken ct)
    {
        var scope = await ScopeAsync(permission); if (!scope.OrganisationView) throw new UnauthorizedAccessException("Organisation Talent permission is required.");
        await using var db = await factory.CreateDbContextAsync(ct); var row = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == id && x.OrganisationId == scope.Org && x.IsValid, ct);
        if (row is null) return TalentActionResult.Fail("Assessment was not found.");
        if (!row.PerformanceScorePercent.HasValue || !row.PotentialScorePercent.HasValue || !row.RecommendedBoxNumber.HasValue) return TalentActionResult.Fail("Complete scoring before approval or finalisation.");
        if (status == TalentAssessmentStatuses.Approved && row.Status is not (TalentAssessmentStatuses.Submitted or TalentAssessmentStatuses.Calibration or TalentAssessmentStatuses.PendingApproval))
            return TalentActionResult.Fail("Only submitted or calibrated assessments can be approved.");
        if (status == TalentAssessmentStatuses.Finalised && row.Status != TalentAssessmentStatuses.Approved)
            return TalentActionResult.Fail("Approve the assessment before finalising it.");
        row.Status = status; row.UpdatedByUserId = scope.User; row.ConcurrencyVersion++;
        if (status == TalentAssessmentStatuses.Finalised) { row.FinalisedAtUtc = DateTime.UtcNow; row.FinalisedByUserId = scope.User;
            db.TalentPlacements.Add(new() { AssessmentCycleId = row.AssessmentCycleId, AssessmentId = row.AssessmentId, OrganisationId = scope.Org, IndividualId = row.IndividualId,
                JobId = row.JobId, OrganisationStructureId = row.OrganisationStructureId, BoxNumber = row.RecommendedBoxNumber.Value, PerformanceBand = row.PerformanceBand!, PotentialBand = row.PotentialBand!,
                PerformanceScorePercent = row.PerformanceScorePercent.Value, PotentialScorePercent = row.PotentialScorePercent.Value, IsApproved = true, IsFinal = true, CreatedByUserId = scope.User }); }
        await db.SaveChangesAsync(ct); return TalentActionResult.Ok($"Assessment {status.ToLowerInvariant()}.", id);
    }

    public async Task<TalentActionResult> ReopenAsync(int assessmentId, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason)) return TalentActionResult.Fail("A reopening reason is required.");
        var scope = await ScopeAsync(TalentPermissions.Reopen); if (!scope.OrganisationView) throw new UnauthorizedAccessException("Organisation Talent permission is required.");
        await using var db = await factory.CreateDbContextAsync(ct); var row = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == scope.Org && x.IsValid, ct);
        if (row is null) return TalentActionResult.Fail("Assessment was not found.");
        if (row.Status is not (TalentAssessmentStatuses.Finalised or TalentAssessmentStatuses.Acknowledged)) return TalentActionResult.Fail("Only finalised assessments can be reopened.");
        row.Status = TalentAssessmentStatuses.Reopened; row.FinalisedAtUtc = null; row.FinalisedByUserId = null; row.UpdatedByUserId = scope.User; row.ConcurrencyVersion++;
        foreach (var placement in await db.TalentPlacements.Where(x => x.AssessmentId == assessmentId && x.IsActive && x.IsValid).ToListAsync(ct)) { placement.IsActive = false; placement.UpdatedByUserId = scope.User; }
        await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Assessment reopened for correction.", assessmentId);
    }

    public async Task<TalentActionResult> AcknowledgeAsync(int assessmentId, string? comment, CancellationToken ct = default)
    {
        var scope = await ScopeAsync(); await using var db = await factory.CreateDbContextAsync(ct); var row = await db.TalentAssessments.SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == scope.Org && x.IndividualId == scope.Person && x.IsValid, ct);
        if (row is null) return TalentActionResult.Fail("Assessment was not found."); if (row.Status != TalentAssessmentStatuses.Finalised) return TalentActionResult.Fail("Only finalised assessments can be acknowledged.");
        row.Status = TalentAssessmentStatuses.Acknowledged; row.EmployeeAcknowledgementComment = comment?.Trim(); row.AcknowledgedAtUtc = DateTime.UtcNow; row.UpdatedByUserId = scope.User; row.ConcurrencyVersion++;
        await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Assessment acknowledged.", assessmentId);
    }

    public async Task<TalentEmployeeProfileDto?> GetEmployeeProfileAsync(int individualId, CancellationToken ct = default)
    {
        var scope = await ScopeAsync(); if (!scope.OrganisationView && scope.Person != individualId) throw new UnauthorizedAccessException("You cannot view this Talent profile.");
        await using var db = await factory.CreateDbContextAsync(ct); var person = await db.Individuals.AsNoTracking().SingleOrDefaultAsync(x => x.BusinessEntityId == individualId, ct); if (person is null) return null;
        var rows = await db.TalentAssessments.AsNoTracking().Where(x => x.OrganisationId == scope.Org && x.IndividualId == individualId && x.IsValid).OrderByDescending(x => x.AssessmentCycleId).ToListAsync(ct);
        var cycles = await db.TalentCycles.AsNoTracking().Where(x => x.OrganisationId == scope.Org).ToDictionaryAsync(x => x.AssessmentCycleId, ct);
        var history = rows.Select(x => Item(x, cycles.GetValueOrDefault(x.AssessmentCycleId)?.Name ?? "Assessment cycle", Name(person), null, false)).ToList(); var current = rows.FirstOrDefault();
        var trend = rows.Where(x => x.PerformanceScorePercent.HasValue && x.PotentialScorePercent.HasValue).Select(x => new TalentTrendPointDto(cycles.GetValueOrDefault(x.AssessmentCycleId)?.Name ?? "Cycle",
            cycles.GetValueOrDefault(x.AssessmentCycleId)?.PeriodEnd ?? x.CreatedAtUtc, x.PerformanceScorePercent!.Value, x.PotentialScorePercent!.Value, 1)).ToList();
        return new(individualId, Name(person), current?.RecommendedBoxNumber, null, current?.PerformanceScorePercent, current?.PotentialScorePercent, rows.Skip(1).FirstOrDefault()?.RecommendedBoxNumber,
            history, trend, [], current?.CareerAspiration, false, null);
    }
}
