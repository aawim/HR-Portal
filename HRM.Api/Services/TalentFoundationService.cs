using System.Data;
using System.Text.Json;
using HRM.Models;
using HRM.Services.Interfaces;
using HRM.TalentManagement.Application.Abstractions;
using HRM.TalentManagement.Application.Contracts;
using HRM.TalentManagement.Domain.Constants;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services;

public sealed class TalentFoundationService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access) :
    ITalentFrameworkService, ITalentCycleService, ITalentMatrixService, ITalentAnalyticsService
{
    private async Task<(int Org, int User)> RequireAsync(string permission, bool manage)
    {
        var actor = await access.RequireContextAsync();
        var org = await access.GetCurrentOrganisationIdAsync();
        if (org <= 0 || (!actor.IsSuperAdministrator && !await access.HasOrganisationAccessAsync(org)))
            throw new UnauthorizedAccessException("Select an organisation you can access.");
        var allowed = actor.IsSuperAdministrator || actor.IsOrganisationAdmin || actor.IsHRHead || actor.IsHRManager ||
            await access.HasPermissionAsync("Admin") || await access.HasPermissionAsync(permission);
        if (!allowed && (manage || !actor.IsHRStaff && !await access.HasPermissionAsync(TalentPermissions.View)))
            throw new UnauthorizedAccessException("You do not have permission to access Talent Management.");
        return (org, actor.UserId);
    }

    public async Task EnsureDefaultFrameworkAsync(CancellationToken ct = default)
    {
        var a = await RequireAsync(TalentPermissions.ManageFrameworks, true);
        await using var db = await factory.CreateDbContextAsync(ct);
        await EnsureDefaultsAsync(db, a.Org, a.User, ct);
    }

    private static async Task EnsureDefaultsAsync(HrmTeContext db, int org, int user, CancellationToken ct)
    {
        if (await db.TalentFrameworks.AnyAsync(x => x.OrganisationId == org && x.IsValid, ct)) return;
        var framework = new TalentAssessmentFramework
        {
            OrganisationId = org, Code = "ENTERPRISE_DEFAULT", Name = "Enterprise Performance and Potential Framework",
            Description = "Default evidence-based performance and potential assessment framework.",
            IsDefaultForOrganisation = true, EffectiveFrom = DateTime.UtcNow.Date, CreatedByUserId = user
        };
        var version = new TalentAssessmentFrameworkVersion { OrganisationId = org, CreatedByUserId = user };
        framework.Versions.Add(version);
        var definitions = TalentDefaults.DefaultPerformanceCriteria.Concat(TalentDefaults.DefaultPotentialCriteria).ToList();
        for (var i = 0; i < definitions.Count; i++)
        {
            var d = definitions[i];
            var criterion = new TalentAssessmentCriterion
            {
                OrganisationId = org, Code = d.Code, Dimension = d.Dimension, Name = d.Name, Description = d.Description,
                IsMandatory = d.IsMandatory, MandatoryEvidence = d.RequiresEvidenceOnExtreme, SortOrder = i + 1, CreatedByUserId = user
            };
            foreach (var anchor in d.BehavioralAnchors)
                criterion.RatingDescriptions.Add(new() { RatingValue = anchor.Key, BehavioralAnchor = anchor.Value, CreatedByUserId = user });
            version.Criteria.Add(criterion);
            version.CriterionWeights.Add(new() { Criterion = criterion, Dimension = d.Dimension, WeightPercent = d.WeightPercent, CreatedByUserId = user });
        }
        foreach (var rating in TalentDefaults.DefaultRatingScale)
            version.RatingScales.Add(new() { RatingValue = rating.Rating, Label = rating.Label, Description = rating.Guidance,
                RequiresJustification = rating.Rating is 1 or 5, RequiresEvidence = rating.Rating is 1 or 5, CreatedByUserId = user });
        foreach (var source in TalentDefaults.DefaultSourceWeights)
            version.SourceWeights.Add(new() { SourceType = source.Source, PerformanceWeightPercent = source.PerformanceWeight,
                PotentialWeightPercent = source.PotentialWeight, IncludeInNumericalScore = source.IncludeInScore,
                IsConfidentialSource = source.Source == TalentEvaluatorSources.PeerEvaluator,
                MinimumRespondentCount = source.Source == TalentEvaluatorSources.PeerEvaluator ? TalentDefaults.DefaultMinPeerRespondents : 1, CreatedByUserId = user });
        db.TalentFrameworks.Add(framework);

        var matrix = new TalentMatrixConfiguration { OrganisationId = org, CreatedByUserId = user };
        foreach (var box in TalentDefaults.MatrixBoxes)
            matrix.Categories.Add(new() { OrganisationId = org, BoxNumber = box.BoxNumber, Code = box.Code, Name = box.Name,
                PerformanceBand = box.PerformanceBand, PotentialBand = box.PotentialBand, ColorHex = box.ColorHex,
                BadgeClass = box.BadgeClass, Description = box.Description,
                RecommendedActionsJson = JsonSerializer.Serialize(box.DefaultDevelopmentRecommendations), CreatedByUserId = user });
        db.TalentMatrixConfigurations.Add(matrix);
        await db.SaveChangesAsync(ct);
    }

    async Task<IReadOnlyList<TalentFrameworkSummaryDto>> ITalentFrameworkService.ListAsync(CancellationToken ct)
    {
        var a = await RequireAsync(TalentPermissions.ViewOrganisation, false);
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.TalentFrameworks.AsNoTracking().Where(x => x.OrganisationId == a.Org && x.IsValid)
            .OrderByDescending(x => x.IsDefaultForOrganisation).ThenBy(x => x.Name)
            .Select(x => new TalentFrameworkSummaryDto(x.AssessmentFrameworkId, x.Code, x.Name, x.Description, x.ActiveVersionNumber,
                x.Versions.Where(v => v.IsValid && v.VersionNumber == x.ActiveVersionNumber).Select(v => v.AssessmentFrameworkVersionId).FirstOrDefault(),
                x.IsDefaultForOrganisation, x.IsActive, x.ApplicableJobFamilyName, x.ApplicableGradeCode, x.ApplicableJobTypeId,
                x.ApplicableOrganisationStructureId, x.ApplicableEmployeeCategory, x.EffectiveFrom, x.EffectiveTo)).ToListAsync(ct);
    }

    public async Task<TalentFrameworkVersionDto?> GetActiveVersionAsync(int frameworkId, CancellationToken ct = default)
    {
        var a = await RequireAsync(TalentPermissions.ViewOrganisation, false);
        await using var db = await factory.CreateDbContextAsync(ct);
        var row = await db.TalentFrameworkVersions.AsNoTracking().Include(x => x.Framework).Include(x => x.Criteria).ThenInclude(x => x.RatingDescriptions)
            .Include(x => x.CriterionWeights).Include(x => x.SourceWeights).Include(x => x.RatingScales)
            .Where(x => x.AssessmentFrameworkId == frameworkId && x.OrganisationId == a.Org && x.IsValid)
            .OrderByDescending(x => x.VersionNumber).FirstOrDefaultAsync(ct);
        if (row is null) return null;
        return new(row.AssessmentFrameworkId, row.AssessmentFrameworkVersionId, row.VersionNumber, row.Framework?.Name ?? "Framework",
            row.LowUpperThreshold, row.HighLowerThreshold, row.MaxRatingValue, row.MinimumEvaluatorSources, row.MinimumPeerRespondents,
            row.RequireEvidenceForExtremeRatings, row.AllowNotApplicableReweighting, row.AllowMissingSourceReweighting,
            row.Criteria.Where(x => x.IsValid && x.IsActive).OrderBy(x => x.SortOrder).Select(x => new TalentCriterionDto(
                x.AssessmentCriterionId, x.Code, x.Dimension, x.Name, x.Description,
                row.CriterionWeights.Where(w => w.AssessmentCriterionId == x.AssessmentCriterionId && w.IsValid && w.IsActive).Select(w => w.WeightPercent).First(),
                x.IsMandatory, x.MandatoryEvidence, x.SortOrder,
                x.RatingDescriptions.Where(r => r.IsValid).OrderBy(r => r.RatingValue).Select(r => new TalentRatingAnchorDto(r.RatingValue, r.BehavioralAnchor)).ToList())).ToList(),
            row.SourceWeights.Where(x => x.IsValid).Select(x => new TalentSourceWeightDto(x.SourceType, x.PerformanceWeightPercent, x.PotentialWeightPercent, x.IncludeInNumericalScore, x.MinimumRespondentCount)).ToList(),
            row.RatingScales.Where(x => x.IsValid).OrderBy(x => x.RatingValue).Select(x => new TalentRatingScaleDto(x.RatingValue, x.Label, x.Description)).ToList());
    }

    public async Task<TalentActionResult> SaveAsync(SaveTalentFrameworkRequest request, CancellationToken ct = default)
    {
        var a = await RequireAsync(TalentPermissions.ManageFrameworks, true);
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name)) return TalentActionResult.Fail("Code and name are required.");
        foreach (var dimension in new[] { TalentDimensions.Performance, TalentDimensions.Potential })
            if (request.Criteria.Where(x => x.Dimension == dimension).Sum(x => x.WeightPercent) != 100m)
                return TalentActionResult.Fail($"{dimension} criterion weights must total 100%.");
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var framework = request.FrameworkId.HasValue
            ? await db.TalentFrameworks.Include(x => x.Versions).SingleOrDefaultAsync(x => x.AssessmentFrameworkId == request.FrameworkId && x.OrganisationId == a.Org && x.IsValid, ct) : null;
        if (request.FrameworkId.HasValue && framework is null) return TalentActionResult.Fail("Framework was not found in this organisation.");
        framework ??= new() { OrganisationId = a.Org, CreatedByUserId = a.User };
        if (framework.AssessmentFrameworkId == 0) db.TalentFrameworks.Add(framework);
        framework.Code = request.Code.Trim().ToUpperInvariant(); framework.Name = request.Name.Trim(); framework.Description = request.Description?.Trim();
        framework.IsDefaultForOrganisation = request.IsDefault; framework.ApplicableJobFamilyName = request.JobFamily?.Trim(); framework.ApplicableGradeCode = request.GradeCode?.Trim();
        framework.ApplicableJobTypeId = request.JobTypeId; framework.ApplicableOrganisationStructureId = request.OrganisationStructureId;
        framework.ApplicableEmployeeCategory = request.EmployeeCategory?.Trim(); framework.EffectiveFrom = request.EffectiveFrom; framework.EffectiveTo = request.EffectiveTo;
        if (request.IsDefault)
            foreach (var other in await db.TalentFrameworks.Where(x => x.OrganisationId == a.Org && x.IsDefaultForOrganisation && x.AssessmentFrameworkId != framework.AssessmentFrameworkId).ToListAsync(ct)) other.IsDefaultForOrganisation = false;
        var version = new TalentAssessmentFrameworkVersion { OrganisationId = a.Org, VersionNumber = framework.Versions.Select(x => x.VersionNumber).DefaultIfEmpty().Max() + 1,
            LowUpperThreshold = request.LowUpperThreshold, HighLowerThreshold = request.HighLowerThreshold, MinimumEvaluatorSources = request.MinimumEvaluatorSources,
            MinimumPeerRespondents = request.MinimumPeerRespondents, VersionNotes = request.VersionNotes, CreatedByUserId = a.User };
        framework.ActiveVersionNumber = version.VersionNumber; framework.Versions.Add(version);
        for (var i = 0; i < request.Criteria.Count; i++)
        {
            var input = request.Criteria[i];
            var criterion = new TalentAssessmentCriterion { OrganisationId = a.Org, Code = input.Code.Trim().ToUpperInvariant(), Dimension = input.Dimension,
                Name = input.Name.Trim(), Description = input.Description.Trim(), IsMandatory = input.IsMandatory, MandatoryEvidence = input.MandatoryEvidence, SortOrder = i + 1, CreatedByUserId = a.User };
            foreach (var anchor in input.Anchors) criterion.RatingDescriptions.Add(new() { RatingValue = anchor.RatingValue, BehavioralAnchor = anchor.Description, CreatedByUserId = a.User });
            version.Criteria.Add(criterion); version.CriterionWeights.Add(new() { Criterion = criterion, Dimension = input.Dimension, WeightPercent = input.WeightPercent, CreatedByUserId = a.User });
        }
        foreach (var source in request.SourceWeights) version.SourceWeights.Add(new() { SourceType = source.SourceType, PerformanceWeightPercent = source.PerformanceWeightPercent,
            PotentialWeightPercent = source.PotentialWeightPercent, IncludeInNumericalScore = source.IncludeInNumericalScore, MinimumRespondentCount = source.MinimumRespondentCount, CreatedByUserId = a.User });
        foreach (var rating in TalentDefaults.DefaultRatingScale) version.RatingScales.Add(new() { RatingValue = rating.Rating, Label = rating.Label, Description = rating.Guidance, CreatedByUserId = a.User });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return TalentActionResult.Ok("Talent assessment framework saved as a new version.", framework.AssessmentFrameworkId);
    }

    async Task<IReadOnlyList<TalentCycleDto>> ITalentCycleService.ListAsync(CancellationToken ct)
    {
        var a = await RequireAsync(TalentPermissions.ViewOrganisation, false); await using var db = await factory.CreateDbContextAsync(ct);
        return await db.TalentCycles.AsNoTracking().Where(x => x.OrganisationId == a.Org && x.IsValid).OrderByDescending(x => x.PeriodEnd)
            .Select(x => new TalentCycleDto(x.AssessmentCycleId, x.Name, x.AssessmentType, x.PeriodStart, x.PeriodEnd, x.SubmissionDeadline,
                x.CalibrationDeadline, x.ApprovalDeadline, x.Status, x.Employees.Count(e => e.IsValid && e.IsEligible),
                db.TalentAssessments.Count(s => s.AssessmentCycleId == x.AssessmentCycleId && s.IsValid && s.Status != TalentAssessmentStatuses.PendingAssessment),
                db.TalentAssessments.Count(s => s.AssessmentCycleId == x.AssessmentCycleId && s.IsValid && s.Status == TalentAssessmentStatuses.Finalised),
                x.DefaultAssessmentFrameworkId, x.PublishedAtUtc)).ToListAsync(ct);
    }

    public async Task<TalentActionResult> SaveAsync(SaveTalentCycleRequest request, CancellationToken ct = default)
    {
        var a = await RequireAsync(TalentPermissions.ManageCycles, true);
        if (string.IsNullOrWhiteSpace(request.Name) || request.PeriodEnd < request.PeriodStart || request.SubmissionDeadline < request.PeriodEnd)
            return TalentActionResult.Fail("Enter a cycle name and valid period/deadline dates.");
        await using var db = await factory.CreateDbContextAsync(ct);
        var cycle = request.CycleId.HasValue ? await db.TalentCycles.SingleOrDefaultAsync(x => x.AssessmentCycleId == request.CycleId && x.OrganisationId == a.Org && x.IsValid, ct) : null;
        if (request.CycleId.HasValue && cycle is null) return TalentActionResult.Fail("Cycle was not found in this organisation.");
        if (cycle is not null && cycle.Status != TalentCycleStatuses.Draft) return TalentActionResult.Fail("Only draft cycles can be edited.");
        cycle ??= new() { OrganisationId = a.Org, CreatedByUserId = a.User };
        if (cycle.AssessmentCycleId == 0) db.TalentCycles.Add(cycle);
        cycle.Name = request.Name.Trim(); cycle.AssessmentType = request.AssessmentType; cycle.PeriodStart = request.PeriodStart; cycle.PeriodEnd = request.PeriodEnd;
        cycle.SubmissionDeadline = request.SubmissionDeadline; cycle.CalibrationDeadline = request.CalibrationDeadline; cycle.ApprovalDeadline = request.ApprovalDeadline;
        cycle.DefaultAssessmentFrameworkId = request.DefaultFrameworkId;
        cycle.EligibilityFilterJson = JsonSerializer.Serialize(new { request.OrganisationStructureId, request.JobTypeId });
        await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Talent assessment cycle saved.", cycle.AssessmentCycleId);
    }

    public async Task<TalentActionResult> PublishAsync(int cycleId, CancellationToken ct = default)
    {
        var a = await RequireAsync(TalentPermissions.ManageCycles, true); await using var db = await factory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct); await EnsureDefaultsAsync(db, a.Org, a.User, ct);
        var cycle = await db.TalentCycles.Include(x => x.Employees).SingleOrDefaultAsync(x => x.AssessmentCycleId == cycleId && x.OrganisationId == a.Org && x.IsValid, ct);
        if (cycle is null) return TalentActionResult.Fail("Cycle was not found.");
        if (cycle.Status != TalentCycleStatuses.Draft) return TalentActionResult.Fail("Only a draft cycle can be published.");
        var framework = cycle.DefaultAssessmentFrameworkId.HasValue
            ? await db.TalentFrameworks.Include(x => x.Versions).SingleOrDefaultAsync(x => x.AssessmentFrameworkId == cycle.DefaultAssessmentFrameworkId && x.OrganisationId == a.Org && x.IsActive && x.IsValid, ct)
            : await db.TalentFrameworks.Include(x => x.Versions).FirstOrDefaultAsync(x => x.OrganisationId == a.Org && x.IsDefaultForOrganisation && x.IsActive && x.IsValid, ct);
        if (framework is null) return TalentActionResult.Fail("Configure an active default Talent framework before publishing.");
        var version = framework.Versions.Where(x => x.IsValid).OrderByDescending(x => x.VersionNumber).First();
        int? structure = null, jobType = null;
        if (!string.IsNullOrWhiteSpace(cycle.EligibilityFilterJson))
        {
            using var filter = JsonDocument.Parse(cycle.EligibilityFilterJson);
            if (filter.RootElement.TryGetProperty("OrganisationStructureId", out var s) && s.ValueKind == JsonValueKind.Number) structure = s.GetInt32();
            if (filter.RootElement.TryGetProperty("JobTypeId", out var j) && j.ValueKind == JsonValueKind.Number) jobType = j.GetInt32();
        }
        var jobs = await db.Jobs.AsNoTracking().Where(x => x.OrganisationID == a.Org && x.JoinedDate <= cycle.PeriodEnd &&
            (x.TerminatedDate == null || x.TerminatedDate >= cycle.PeriodStart) && (!structure.HasValue || x.OrganisationStructureId == structure) && (!jobType.HasValue || x.JobTypeId == jobType)).ToListAsync(ct);
        var structureIds = jobs.Select(x => x.OrganisationStructureId).Distinct().ToList();
        var supervisors = await db.OrganisationStructureSupervisors.AsNoTracking()
            .Where(x => structureIds.Contains(x.OrganisationStructureId) && x.IsActive && x.IsValid)
            .Select(x => new { x.OrganisationStructureId, IndividualId = x.SupervisorStaffId })
            .ToListAsync(ct);
        foreach (var job in jobs)
        {
            cycle.Employees.Add(new() { OrganisationId = a.Org, IndividualId = job.IndividualID, JobId = job.JobId, OrganisationStructureId = job.OrganisationStructureId,
                AssessmentFrameworkVersionId = version.AssessmentFrameworkVersionId, CreatedByUserId = a.User });
            var assessment = new TalentAssessment { AssessmentCycleId = cycleId, OrganisationId = a.Org, IndividualId = job.IndividualID, JobId = job.JobId,
                OrganisationStructureId = job.OrganisationStructureId, AssessmentFrameworkVersionId = version.AssessmentFrameworkVersionId, CreatedByUserId = a.User };
            assessment.Evaluators.Add(new() { OrganisationId = a.Org, EvaluatorIndividualId = job.IndividualID,
                SourceType = TalentEvaluatorSources.SelfAssessment, CreatedByUserId = a.User });
            foreach (var supervisor in supervisors.Where(x => x.OrganisationStructureId == job.OrganisationStructureId && x.IndividualId != job.IndividualID).DistinctBy(x => x.IndividualId))
                assessment.Evaluators.Add(new() { OrganisationId = a.Org, EvaluatorIndividualId = supervisor.IndividualId,
                    SourceType = TalentEvaluatorSources.DirectSupervisor, CreatedByUserId = a.User });
            db.TalentAssessments.Add(assessment);
        }
        cycle.DefaultAssessmentFrameworkId = framework.AssessmentFrameworkId; cycle.DefaultAssessmentFrameworkVersionId = version.AssessmentFrameworkVersionId;
        cycle.MatrixConfigurationId = await db.TalentMatrixConfigurations.Where(x => x.OrganisationId == a.Org && x.IsActive && x.IsValid).Select(x => (int?)x.MatrixConfigurationId).FirstOrDefaultAsync(ct);
        cycle.SnapshotJson = JsonSerializer.Serialize(new { framework.AssessmentFrameworkId, version.AssessmentFrameworkVersionId, version.VersionNumber, version.LowUpperThreshold, version.HighLowerThreshold });
        cycle.Status = TalentCycleStatuses.Published; cycle.PublishedAtUtc = DateTime.UtcNow; cycle.UpdatedByUserId = a.User; cycle.ConcurrencyVersion++;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return TalentActionResult.Ok($"Cycle published for {jobs.Count} eligible employees.", cycleId);
    }

    public async Task<TalentActionResult> AdvanceAsync(int cycleId, string targetStatus, string? reason, CancellationToken ct = default)
    {
        var a = await RequireAsync(TalentPermissions.ManageCycles, true); await using var db = await factory.CreateDbContextAsync(ct);
        var cycle = await db.TalentCycles.SingleOrDefaultAsync(x => x.AssessmentCycleId == cycleId && x.OrganisationId == a.Org && x.IsValid, ct);
        if (cycle is null) return TalentActionResult.Fail("Cycle was not found.");
        var order = new[] { TalentCycleStatuses.Draft, TalentCycleStatuses.Published, TalentCycleStatuses.InProgress,
            TalentCycleStatuses.Submitted, TalentCycleStatuses.Calibration, TalentCycleStatuses.PendingApproval,
            TalentCycleStatuses.Approved, TalentCycleStatuses.Finalised, TalentCycleStatuses.Archived }.ToList();
        if (order.IndexOf(targetStatus) != order.IndexOf(cycle.Status) + 1) return TalentActionResult.Fail("Cycles can advance only to the next configured status.");
        cycle.Status = targetStatus; cycle.UpdatedByUserId = a.User; cycle.ConcurrencyVersion++; await db.SaveChangesAsync(ct); return TalentActionResult.Ok($"Cycle advanced to {targetStatus}.");
    }

    public async Task<TalentActionResult> CancelAsync(int cycleId, string reason, CancellationToken ct = default)
    {
        var a = await RequireAsync(TalentPermissions.ManageCycles, true); if (string.IsNullOrWhiteSpace(reason)) return TalentActionResult.Fail("A cancellation reason is required.");
        await using var db = await factory.CreateDbContextAsync(ct); var cycle = await db.TalentCycles.SingleOrDefaultAsync(x => x.AssessmentCycleId == cycleId && x.OrganisationId == a.Org && x.IsValid, ct);
        if (cycle is null) return TalentActionResult.Fail("Cycle was not found."); cycle.Status = TalentCycleStatuses.Cancelled; cycle.CancellationReason = reason.Trim();
        cycle.UpdatedByUserId = a.User; cycle.ConcurrencyVersion++; await db.SaveChangesAsync(ct); return TalentActionResult.Ok("Cycle cancelled.");
    }

    public async Task<TalentMatrixDto> GetMatrixAsync(TalentAssessmentFilter filter, CancellationToken ct = default)
    {
        var a = await RequireAsync(TalentPermissions.ViewOrganisation, false); await using var db = await factory.CreateDbContextAsync(ct);
        var cycle = filter.CycleId.HasValue ? await db.TalentCycles.AsNoTracking().SingleOrDefaultAsync(x => x.AssessmentCycleId == filter.CycleId && x.OrganisationId == a.Org && x.IsValid, ct)
            : await db.TalentCycles.AsNoTracking().Where(x => x.OrganisationId == a.Org && x.IsValid).OrderByDescending(x => x.PeriodEnd).FirstOrDefaultAsync(ct);
        var categories = await db.TalentMatrixCategories.AsNoTracking().Where(x => x.OrganisationId == a.Org && x.IsValid && x.MatrixConfiguration!.IsActive).OrderBy(x => x.BoxNumber).ToListAsync(ct);
        var assessments = db.TalentAssessments.AsNoTracking().Where(x => x.OrganisationId == a.Org && x.IsValid && (!filter.CycleId.HasValue || x.AssessmentCycleId == filter.CycleId.Value));
        if (filter.OrganisationStructureId.HasValue) assessments = assessments.Where(x => x.OrganisationStructureId == filter.OrganisationStructureId);
        if (filter.JobTypeId.HasValue) assessments = assessments.Where(x => db.Jobs.Any(j => j.JobId == x.JobId && j.JobTypeId == filter.JobTypeId));
        var rows = await assessments.Select(x => x.RecommendedBoxNumber).ToListAsync(ct); var assessed = rows.Count(x => x.HasValue);
        var cells = categories.Select(c => { var count = rows.Count(x => x == c.BoxNumber); return new TalentMatrixCellDto(c.BoxNumber, c.Code, c.Name, c.Description, c.ColorHex,
            c.PerformanceBand, c.PotentialBand, count, assessed == 0 ? 0 : Math.Round(count * 100m / assessed, 2)); }).ToList();
        var matrix = await db.TalentMatrixConfigurations.AsNoTracking().FirstOrDefaultAsync(x => x.OrganisationId == a.Org && x.IsActive && x.IsValid, ct);
        return new(cycle?.AssessmentCycleId, cycle?.Name, rows.Count, assessed, rows.Count - assessed, cells,
            matrix?.PerformanceLowUpperThreshold ?? 60m, matrix?.PerformanceHighLowerThreshold ?? 80m);
    }

    public async Task<TalentDashboardDto> GetDashboardAsync(int? cycleId, CancellationToken ct = default)
    {
        var matrix = await GetMatrixAsync(new() { CycleId = cycleId }, ct); var a = await RequireAsync(TalentPermissions.ViewAnalytics, false);
        await using var db = await factory.CreateDbContextAsync(ct); var query = db.TalentAssessments.AsNoTracking().Where(x => x.OrganisationId == a.Org && x.IsValid && (!cycleId.HasValue || x.AssessmentCycleId == cycleId));
        var scores = await query.Where(x => x.PerformanceScorePercent.HasValue && x.PotentialScorePercent.HasValue).Select(x => new { Performance = x.PerformanceScorePercent!.Value, Potential = x.PotentialScorePercent!.Value, x.OrganisationStructureId }).ToListAsync(ct);
        var activePlans = await db.TalentDevelopmentPlans.CountAsync(x => x.OrganisationId == a.Org && x.IsValid && (x.Status == "Approved" || x.Status == "Active"), ct);
        var critical = await db.TalentCriticalPositions.CountAsync(x => x.OrganisationId == a.Org && x.IsValid && x.IsActive, ct);
        var covered = await db.TalentSuccessionPlans.CountAsync(x => x.OrganisationId == a.Org && x.IsValid && x.Candidates.Any(c => c.IsValid), ct);
        var structureIds = scores.Where(x => x.OrganisationStructureId.HasValue).Select(x => x.OrganisationStructureId!.Value).Distinct().ToList();
        var structureNames = await db.OrganisationStructures.AsNoTracking().Where(x => structureIds.Contains(x.OrganisationStructureId)).ToDictionaryAsync(x => x.OrganisationStructureId, x => x.Name, ct);
        var departments = scores.GroupBy(x => x.OrganisationStructureId).Select(x => new TalentGroupComparisonDto(
            x.Key.HasValue ? structureNames.GetValueOrDefault(x.Key.Value, $"Department {x.Key}") : "Unassigned", x.Count(), Math.Round(x.Average(s => s.Performance), 2), Math.Round(x.Average(s => s.Potential), 2))).OrderByDescending(x => x.Count).ToList();
        var trendRows = await db.TalentAssessments.AsNoTracking().Where(x => x.OrganisationId == a.Org && x.IsValid && x.PerformanceScorePercent.HasValue && x.PotentialScorePercent.HasValue)
            .Select(x => new { x.AssessmentCycleId, Performance = x.PerformanceScorePercent!.Value, Potential = x.PotentialScorePercent!.Value }).ToListAsync(ct);
        var trendCycleIds = trendRows.Select(x => x.AssessmentCycleId).Distinct().ToList();
        var trendCycles = await db.TalentCycles.AsNoTracking().Where(x => trendCycleIds.Contains(x.AssessmentCycleId)).ToDictionaryAsync(x => x.AssessmentCycleId, ct);
        var trend = trendRows.GroupBy(x => x.AssessmentCycleId).Where(x => trendCycles.ContainsKey(x.Key)).Select(x => new TalentTrendPointDto(trendCycles[x.Key].Name,
            trendCycles[x.Key].PeriodEnd, Math.Round(x.Average(s => s.Performance), 2), Math.Round(x.Average(s => s.Potential), 2), x.Count())).OrderBy(x => x.PeriodEnd).TakeLast(12).ToList();
        int Count(int box) => matrix.Cells.FirstOrDefault(x => x.BoxNumber == box)?.Count ?? 0;
        return new(matrix.CycleId, matrix.CycleName, matrix.TotalEligible, matrix.Assessed, matrix.PendingOrInsufficient,
            matrix.TotalEligible == 0 ? 0 : Math.Round(matrix.Assessed * 100m / matrix.TotalEligible, 2), Count(9), Count(6), Count(8), Count(1), activePlans,
            critical == 0 ? 0 : Math.Round(covered * 100m / critical, 2),
            scores.GroupBy(x => x.Performance < 60 ? "Low" : x.Performance < 80 ? "Medium" : "High").Select(x => new TalentDistributionPointDto(x.Key, x.Count())).ToList(),
            scores.GroupBy(x => x.Potential < 60 ? "Low" : x.Potential < 80 ? "Medium" : "High").Select(x => new TalentDistributionPointDto(x.Key, x.Count())).ToList(), departments, trend);
    }
}
