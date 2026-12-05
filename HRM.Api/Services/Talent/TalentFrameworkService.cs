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

public sealed class TalentFrameworkService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IAuditLogService audit, IActivityLogService activity, ITalentScoringService scoring)
    : TalentServiceBase(factory, access, audit, activity), ITalentFrameworkService
{
    public async Task<IReadOnlyList<TalentFrameworkSummaryDto>> ListAsync(CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageFrameworks, TalentPermissions.ViewOrganisation, TalentPermissions.ManageCycles, TalentPermissions.View);
        await EnsureDefaultFrameworkAsync(ct);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var rows = await db.TalentFrameworks.AsNoTracking().Where(f => f.OrganisationId == actor.OrganisationId && f.IsValid).OrderBy(f => f.Name).ToListAsync(ct);
        var ids = rows.Select(r => r.AssessmentFrameworkId).ToArray();
        var versions = await db.TalentFrameworkVersions.AsNoTracking().Where(v => ids.Contains(v.AssessmentFrameworkId) && v.Status == "Active").ToListAsync(ct);
        return rows.Select(f =>
        {
            var v = versions.FirstOrDefault(x => x.AssessmentFrameworkId == f.AssessmentFrameworkId);
            return new TalentFrameworkSummaryDto(f.AssessmentFrameworkId, f.Code, f.Name, f.Description, v?.VersionNumber ?? 0, v?.AssessmentFrameworkVersionId ?? 0, f.IsDefaultForOrganisation, f.IsActive,
                f.ApplicableJobFamilyName, f.ApplicableGradeCode, f.ApplicableJobTypeId, f.ApplicableOrganisationStructureId, f.ApplicableEmployeeCategory, f.EffectiveFrom, f.EffectiveTo);
        }).ToList();
    }

    public async Task<TalentFrameworkVersionDto?> GetActiveVersionAsync(int frameworkId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageFrameworks, TalentPermissions.ViewOrganisation, TalentPermissions.ManageCycles, TalentPermissions.SubmitAssessment, TalentPermissions.View);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var f = await db.TalentFrameworks.AsNoTracking().SingleOrDefaultAsync(x => x.AssessmentFrameworkId == frameworkId && x.OrganisationId == actor.OrganisationId, ct);
        if (f is null) return null;
        var v = await db.TalentFrameworkVersions.AsNoTracking().OrderByDescending(x => x.VersionNumber).FirstOrDefaultAsync(x => x.AssessmentFrameworkId == frameworkId && x.Status == "Active", ct);
        return v is null ? null : await ToDtoAsync(db, f, v, ct);
    }

    internal static async Task<TalentFrameworkVersionDto> ToDtoAsync(HrmTeContext db, TalentAssessmentFramework f, TalentAssessmentFrameworkVersion v, CancellationToken ct)
    {
        var criteria = await db.TalentCriteria.AsNoTracking().Where(c => c.AssessmentFrameworkVersionId == v.AssessmentFrameworkVersionId && c.IsValid).OrderBy(c => c.Dimension).ThenBy(c => c.SortOrder).ToListAsync(ct);
        var cids = criteria.Select(c => c.AssessmentCriterionId).ToArray();
        var weights = await db.TalentCriterionWeights.AsNoTracking().Where(w => w.AssessmentFrameworkVersionId == v.AssessmentFrameworkVersionId).ToListAsync(ct);
        var anchors = await db.TalentRatingDescriptions.AsNoTracking().Where(a => cids.Contains(a.AssessmentCriterionId)).ToListAsync(ct);
        var sources = await db.TalentSourceWeights.AsNoTracking().Where(s => s.AssessmentFrameworkVersionId == v.AssessmentFrameworkVersionId).ToListAsync(ct);
        var scale = await db.TalentRatingScales.AsNoTracking().Where(s => s.AssessmentFrameworkVersionId == v.AssessmentFrameworkVersionId).OrderBy(s => s.RatingValue).ToListAsync(ct);
        return new TalentFrameworkVersionDto(f.AssessmentFrameworkId, v.AssessmentFrameworkVersionId, v.VersionNumber, f.Name, v.LowUpperThreshold, v.HighLowerThreshold, v.MaxRatingValue,
            v.MinimumEvaluatorSources, v.MinimumPeerRespondents, v.RequireEvidenceForExtremeRatings, v.AllowNotApplicableReweighting, v.AllowMissingSourceReweighting,
            criteria.Select(c => new TalentCriterionDto(c.AssessmentCriterionId, c.Code, c.Dimension, c.Name, c.Description,
                weights.FirstOrDefault(w => w.AssessmentCriterionId == c.AssessmentCriterionId && w.IsActive)?.WeightPercent ?? 0m, c.IsMandatory, c.MandatoryEvidence, c.SortOrder,
                anchors.Where(a => a.AssessmentCriterionId == c.AssessmentCriterionId).OrderBy(a => a.RatingValue).Select(a => new TalentRatingAnchorDto(a.RatingValue, a.BehavioralAnchor)).ToList())).ToList(),
            sources.Select(s => new TalentSourceWeightDto(s.SourceType, s.PerformanceWeightPercent, s.PotentialWeightPercent, s.IncludeInNumericalScore, s.MinimumRespondentCount)).ToList(),
            scale.Select(s => new TalentRatingScaleDto(s.RatingValue, s.Label, s.Description)).ToList());
    }

    public async Task EnsureDefaultFrameworkAsync(CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await using var db = await Factory.CreateDbContextAsync(ct);
        if (!await db.TalentMatrixConfigurations.AnyAsync(m => m.OrganisationId == actor.OrganisationId && m.IsActive, ct))
        {
            var m = new TalentMatrixConfiguration { OrganisationId = actor.OrganisationId, CreatedByUserId = actor.UserId };
            foreach (var b in TalentDefaults.MatrixBoxes)
                m.Categories.Add(new TalentMatrixCategory { OrganisationId = actor.OrganisationId, BoxNumber = b.BoxNumber, Code = b.Code, Name = b.Name, PerformanceBand = b.PerformanceBand, PotentialBand = b.PotentialBand,
                    ColorHex = b.ColorHex, BadgeClass = b.BadgeClass, Description = b.Description, RecommendedActionsJson = System.Text.Json.JsonSerializer.Serialize(b.DefaultDevelopmentRecommendations) });
            db.TalentMatrixConfigurations.Add(m);
        }
        if (!await db.TalentFrameworks.AnyAsync(f => f.OrganisationId == actor.OrganisationId && f.IsDefaultForOrganisation && f.IsValid, ct))
        {
            var req = new SaveTalentFrameworkRequest
            {
                Code = "DEFAULT", Name = "Default Performance & Potential Framework", Description = "Standard weighted performance and potential criteria.", IsDefault = true,
                Criteria = [.. TalentDefaults.DefaultPerformanceCriteria.Concat(TalentDefaults.DefaultPotentialCriteria).Select(c => new SaveTalentCriterion
                {
                    Code = c.Code, Dimension = c.Dimension, Name = c.Name, Description = c.Description, WeightPercent = c.WeightPercent, IsMandatory = c.IsMandatory, MandatoryEvidence = c.RequiresEvidenceOnExtreme,
                    Anchors = [.. c.BehavioralAnchors.Select(a => new TalentRatingAnchorDto(a.Key, a.Value))]
                })],
                SourceWeights = [.. TalentDefaults.DefaultSourceWeights.Select(s => new TalentSourceWeightDto(s.Source, s.PerformanceWeight, s.PotentialWeight, s.IncludeInScore, s.Source == TalentEvaluatorSources.PeerEvaluator ? TalentDefaults.DefaultMinPeerRespondents : 1))]
            };
            AddFramework(db, actor, req, null, 1);
        }
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateException) { /* concurrent seed by another instance: unique indexes make this idempotent */ }
    }

    public async Task<TalentActionResult> SaveAsync(SaveTalentFrameworkRequest r, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ManageFrameworks);
        if (string.IsNullOrWhiteSpace(r.Code) || string.IsNullOrWhiteSpace(r.Name)) return TalentActionResult.Fail("Framework code and name are required.");
        try
        {
            var cfg = new ScoringConfiguration([.. r.Criteria.Select((c, i) => new ScoringCriterion(i + 1, c.Code, c.Dimension, c.WeightPercent, c.IsMandatory))],
                [.. r.SourceWeights.Select(s => new ScoringSourceWeight(s.SourceType, s.PerformanceWeightPercent, s.PotentialWeightPercent, s.IncludeInNumericalScore, s.MinimumRespondentCount))],
                r.LowUpperThreshold, r.HighLowerThreshold, 5, r.MinimumEvaluatorSources, true, true);
            scoring.ValidateWeights(cfg);
            if (r.Criteria.Select(c => c.Code.Trim().ToUpperInvariant()).Distinct().Count() != r.Criteria.Count) return TalentActionResult.Fail("Criterion codes must be unique.");
            foreach (var dim in new[] { TalentDimensions.Performance, TalentDimensions.Potential })
            {
                var perf = r.SourceWeights.Where(s => s.IncludeInNumericalScore).Sum(s => dim == TalentDimensions.Performance ? s.PerformanceWeightPercent : s.PotentialWeightPercent);
                if (perf != 100m) return TalentActionResult.Fail($"Source weights for {dim} must total 100% (currently {perf}%).");
            }
        }
        catch (TalentScoringException ex) { return TalentActionResult.Fail(ex.Message); }

        await using var db = await Factory.CreateDbContextAsync(ct);
        TalentAssessmentFramework? existing = null; int nextVersion = 1; int oldVersion = 0;
        if (r.FrameworkId is int fid)
        {
            existing = await db.TalentFrameworks.SingleOrDefaultAsync(f => f.AssessmentFrameworkId == fid && f.OrganisationId == actor.OrganisationId && f.IsValid, ct);
            if (existing is null) return TalentActionResult.Fail("Framework not found.");
            var prev = await db.TalentFrameworkVersions.Where(v => v.AssessmentFrameworkId == fid && v.Status == "Active").ToListAsync(ct);
            oldVersion = prev.Select(p => p.VersionNumber).DefaultIfEmpty(0).Max(); nextVersion = oldVersion + 1;
            foreach (var p in prev) { p.Status = "Superseded"; p.UpdatedAtUtc = DateTime.UtcNow; p.UpdatedByUserId = actor.UserId; }
        }
        else if (await db.TalentFrameworks.AnyAsync(f => f.OrganisationId == actor.OrganisationId && f.Code == r.Code && f.IsValid, ct))
            return TalentActionResult.Fail("A framework with this code already exists.");

        if (r.IsDefault)
            foreach (var other in await db.TalentFrameworks.Where(f => f.OrganisationId == actor.OrganisationId && f.IsDefaultForOrganisation && f.AssessmentFrameworkId != (existing != null ? existing.AssessmentFrameworkId : 0)).ToListAsync(ct))
                other.IsDefaultForOrganisation = false;

        var framework = AddFramework(db, actor, r, existing, nextVersion);
        await db.SaveChangesAsync(ct);
        await AuditAsync(actor, existing is null ? "FrameworkCreated" : "FrameworkVersionCreated", "TalentFramework", framework.AssessmentFrameworkId,
            $"Assessment framework '{r.Name}' saved as version {nextVersion}.", null,
            new AuditPropertyChange("VersionNumber", oldVersion, nextVersion),
            new AuditPropertyChange("Weights", null, string.Join(",", r.Criteria.Select(c => $"{c.Code}={c.WeightPercent}"))),
            new AuditPropertyChange("Thresholds", null, $"{r.LowUpperThreshold}/{r.HighLowerThreshold}"));
        return TalentActionResult.Ok($"Framework saved as version {nextVersion}. Existing cycles keep their published snapshot.", framework.AssessmentFrameworkId);
    }

    private static TalentAssessmentFramework AddFramework(HrmTeContext db, TalentActor actor, SaveTalentFrameworkRequest r, TalentAssessmentFramework? existing, int versionNumber)
    {
        var f = existing ?? new TalentAssessmentFramework { OrganisationId = actor.OrganisationId, Code = r.Code.Trim().ToUpperInvariant(), CreatedByUserId = actor.UserId };
        f.Name = r.Name.Trim(); f.Description = r.Description; f.IsDefaultForOrganisation = r.IsDefault; f.ApplicableJobFamilyName = r.JobFamily; f.ApplicableGradeCode = r.GradeCode;
        f.ApplicableJobTypeId = r.JobTypeId; f.ApplicableOrganisationStructureId = r.OrganisationStructureId; f.ApplicableEmployeeCategory = r.EmployeeCategory;
        f.EffectiveFrom = r.EffectiveFrom.Date; f.EffectiveTo = r.EffectiveTo?.Date; f.ActiveVersionNumber = versionNumber;
        if (existing is null) db.TalentFrameworks.Add(f); else { f.UpdatedAtUtc = DateTime.UtcNow; f.UpdatedByUserId = actor.UserId; f.ConcurrencyVersion++; }

        var v = new TalentAssessmentFrameworkVersion { Framework = f, OrganisationId = actor.OrganisationId, VersionNumber = versionNumber, Status = "Active", LowUpperThreshold = r.LowUpperThreshold,
            HighLowerThreshold = r.HighLowerThreshold, MinimumEvaluatorSources = r.MinimumEvaluatorSources, MinimumPeerRespondents = r.MinimumPeerRespondents, VersionNotes = r.VersionNotes, CreatedByUserId = actor.UserId };
        db.TalentFrameworkVersions.Add(v);
        var order = 0;
        foreach (var c in r.Criteria)
        {
            var crit = new TalentAssessmentCriterion { FrameworkVersion = v, OrganisationId = actor.OrganisationId, Code = c.Code.Trim().ToUpperInvariant(), Dimension = c.Dimension, Name = c.Name, Description = c.Description,
                IsMandatory = c.IsMandatory, MandatoryEvidence = c.MandatoryEvidence, SortOrder = order++, CreatedByUserId = actor.UserId };
            db.TalentCriteria.Add(crit);
            db.TalentCriterionWeights.Add(new TalentAssessmentCriterionWeight { FrameworkVersion = v, Criterion = crit, Dimension = c.Dimension, WeightPercent = c.WeightPercent, CreatedByUserId = actor.UserId });
            foreach (var a in c.Anchors) db.TalentRatingDescriptions.Add(new TalentAssessmentRatingDescription { Criterion = crit, RatingValue = a.RatingValue, BehavioralAnchor = a.Description, CreatedByUserId = actor.UserId });
        }
        foreach (var s in r.SourceWeights)
            db.TalentSourceWeights.Add(new TalentAssessmentSourceWeight { FrameworkVersion = v, SourceType = s.SourceType, PerformanceWeightPercent = s.PerformanceWeightPercent, PotentialWeightPercent = s.PotentialWeightPercent,
                IncludeInNumericalScore = s.IncludeInNumericalScore, MinimumRespondentCount = s.MinimumRespondentCount, IsConfidentialSource = TalentEvaluatorSources.Is360Source(s.SourceType), CreatedByUserId = actor.UserId });
        foreach (var (rating, label, guidance) in TalentDefaults.DefaultRatingScale)
            db.TalentRatingScales.Add(new TalentAssessmentRatingScale { FrameworkVersion = v, RatingValue = rating, Label = label, Description = guidance, RequiresJustification = rating is 1 or 5, RequiresEvidence = rating == 5, CreatedByUserId = actor.UserId });
        return f;
    }
}
