using System.Text.Json;
using HRM.Models;
using HRM.Services.Interfaces;
using HRM.TalentManagement.Application.Abstractions;
using HRM.TalentManagement.Application.Contracts;
using HRM.TalentManagement.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services.Talent;

public sealed class TalentInsightService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access) : ITalentInsightService
{
    public async Task<TalentInsightDto?> GetAsync(int assessmentId, CancellationToken ct = default)
    {
        var actor = await access.RequireContextAsync(); var org = await access.GetCurrentOrganisationIdAsync();
        if (org <= 0 || (!actor.IsSuperAdministrator && !await access.HasOrganisationAccessAsync(org))) throw new UnauthorizedAccessException("Select an authorised organisation.");
        await using var db = await factory.CreateDbContextAsync(ct);
        var row = await db.TalentAssessments.AsNoTracking().Include(x => x.Evaluators).Include(x => x.Evidence)
            .SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.OrganisationId == org && x.IsValid, ct);
        if (row is null) return null;
        var organisationView = actor.IsSuperAdministrator || actor.IsOrganisationAdmin || actor.IsHRHead || actor.IsHRManager || actor.IsHRStaff || await access.HasPermissionAsync(TalentPermissions.ViewOrganisation);
        var assigned = row.Evaluators.Any(x => x.IsValid && x.EvaluatorIndividualId == actor.IndividualId);
        if (!organisationView && row.IndividualId != actor.IndividualId && !assigned) throw new UnauthorizedAccessException("You cannot view advisory insights for this assessment.");

        var strengths = new List<string>(); var risks = new List<string>();
        if (row.PerformanceScorePercent >= 80) strengths.Add($"Performance is in the High band ({row.PerformanceScorePercent:0.#}%).");
        else if (row.PerformanceScorePercent < 60) risks.Add($"Performance is in the Low band ({row.PerformanceScorePercent:0.#}%).");
        if (row.PotentialScorePercent >= 80) strengths.Add($"Potential is in the High band ({row.PotentialScorePercent:0.#}%).");
        else if (row.PotentialScorePercent < 60) risks.Add($"Potential is in the Low band ({row.PotentialScorePercent:0.#}%).");
        strengths.AddRange(row.Evidence.Where(x => x.IsValid && x.SuggestedRatingValue >= 4).OrderByDescending(x => x.SuggestedRatingValue).Take(3).Select(x => x.Summary));
        risks.AddRange(row.Evidence.Where(x => x.IsValid && x.SuggestedRatingValue <= 2).OrderBy(x => x.SuggestedRatingValue).Take(3).Select(x => x.Summary));

        var versionCriteria = await db.TalentCriteria.AsNoTracking().Where(x => x.AssessmentFrameworkVersionId == row.AssessmentFrameworkVersionId && x.IsValid && x.IsActive).ToListAsync(ct);
        var evidenced = row.Evidence.Where(x => x.IsValid && x.AssessmentCriterionId.HasValue).Select(x => x.AssessmentCriterionId!.Value).ToHashSet();
        var gaps = versionCriteria.Where(x => x.MandatoryEvidence && !evidenced.Contains(x.AssessmentCriterionId)).OrderBy(x => x.SortOrder).Select(x => $"Evidence is still required for {x.Name}.").ToList();
        if (row.EvidenceCoveragePercent < 50) gaps.Insert(0, $"Overall evidence coverage is {row.EvidenceCoveragePercent:0.#}%; conclusions should be treated cautiously.");

        var actionsJson = row.RecommendedBoxNumber.HasValue ? await db.TalentMatrixCategories.AsNoTracking().Where(x => x.OrganisationId == org && x.BoxNumber == row.RecommendedBoxNumber && x.IsValid)
            .OrderByDescending(x => x.MatrixConfigurationId).Select(x => x.RecommendedActionsJson).FirstOrDefaultAsync(ct) : null;
        List<string> recommendations = [];
        try { recommendations = string.IsNullOrWhiteSpace(actionsJson) ? [] : JsonSerializer.Deserialize<List<string>>(actionsJson) ?? []; } catch { }
        if (recommendations.Count == 0 && row.RecommendedBoxNumber.HasValue)
            recommendations = TalentDefaults.MatrixBoxes.FirstOrDefault(x => x.BoxNumber == row.RecommendedBoxNumber)?.DefaultDevelopmentRecommendations.ToList() ?? [];
        var sources = row.Evidence.Where(x => x.IsValid).Select(x => $"{x.SourceModule}: {x.SourceReference}").Distinct().OrderBy(x => x).ToList();
        return new(row.AssessmentId, "RulesBasedEvidenceSynthesis", false,
            "Advisory decision support only. This insight does not alter scores, matrix placement, approvals, promotion, or succession decisions.",
            strengths.Distinct().ToList(), risks.Distinct().ToList(), gaps, recommendations, sources, DateTime.UtcNow);
    }
}
