using HRM.TalentManagement.Domain.Constants;

namespace HRM.TalentManagement.Application.Scoring;

public sealed record ScoringCriterion(int CriterionId, string Code, string Dimension, decimal WeightPercent, bool IsMandatory, bool IsActive = true);

public sealed record ScoringSourceWeight(string SourceType, decimal PerformanceWeightPercent, decimal PotentialWeightPercent, bool IncludeInNumericalScore = true, int MinimumRespondentCount = 1);

public sealed record ScoringRating(int CriterionId, string SourceType, int EvaluatorKey, string RatingState, decimal? Value);

public sealed record ScoringEvidenceCoverage(int CriterionId, int EvidenceItems);

public sealed record ScoringConfiguration(
    IReadOnlyList<ScoringCriterion> Criteria,
    IReadOnlyList<ScoringSourceWeight> SourceWeights,
    decimal LowUpperThreshold,
    decimal HighLowerThreshold,
    int MaxRating,
    int MinimumEvaluatorSources,
    bool AllowNotApplicableReweighting,
    bool AllowMissingSourceReweighting)
{
    public static ScoringConfiguration Default(IReadOnlyList<ScoringCriterion> criteria, IReadOnlyList<ScoringSourceWeight> sources) =>
        new(criteria, sources, TalentDefaults.DefaultLowUpperThreshold, TalentDefaults.DefaultHighLowerThreshold,
            TalentDefaults.DefaultMaxRating, 1, true, true);
}

public sealed record CriterionScoreDetail(int CriterionId, string Code, decimal WeightPercent, decimal? SourceWeightedRating, decimal? WeightedScore, string State, IReadOnlyList<string> SourcesUsed);

public sealed record DimensionScoreResult(
    string Dimension,
    decimal? ScorePercent,
    string Band,
    decimal CompletenessPercent,
    decimal EvidenceCoveragePercent,
    IReadOnlyList<CriterionScoreDetail> Criteria,
    IReadOnlyList<string> MissingMandatoryCriteria,
    IReadOnlyList<string> InsufficientSources,
    bool IsComplete);

public sealed record TalentScoringResult(
    DimensionScoreResult Performance,
    DimensionScoreResult Potential,
    bool CanFinalise,
    bool IsInsufficientEvidence,
    int? BoxNumber,
    string? BoxCode);

public sealed class TalentScoringException(string message) : Exception(message);

/// <summary>Deterministic, side-effect free scoring engine. Uses unrounded decimals for classification.</summary>
public interface ITalentScoringService
{
    TalentScoringResult Calculate(ScoringConfiguration config, IReadOnlyList<ScoringRating> ratings, IReadOnlyList<ScoringEvidenceCoverage>? evidence = null);
    string Classify(decimal scorePercent, decimal lowUpper, decimal highLower);
    void ValidateWeights(ScoringConfiguration config);
}

public sealed class TalentScoringService : ITalentScoringService
{
    public string Classify(decimal scorePercent, decimal lowUpper, decimal highLower) =>
        scorePercent < lowUpper ? TalentBands.Low : scorePercent < highLower ? TalentBands.Medium : TalentBands.High;

    public void ValidateWeights(ScoringConfiguration config)
    {
        if (config.MaxRating < 2) throw new TalentScoringException("Maximum rating must be at least 2.");
        if (config.LowUpperThreshold <= 0 || config.HighLowerThreshold <= config.LowUpperThreshold || config.HighLowerThreshold > 100)
            throw new TalentScoringException("Thresholds must satisfy 0 < low < high <= 100.");
        foreach (var dim in new[] { TalentDimensions.Performance, TalentDimensions.Potential })
        {
            var active = config.Criteria.Where(c => c.IsActive && c.Dimension == dim).ToList();
            if (active.Count == 0) throw new TalentScoringException($"{dim} requires at least one active criterion.");
            var total = active.Sum(c => c.WeightPercent);
            if (total != 100m) throw new TalentScoringException($"Active {dim} criterion weights must total 100% (currently {total}%).");
            if (active.Any(c => c.WeightPercent <= 0)) throw new TalentScoringException("Criterion weights must be positive.");
        }
    }

    public TalentScoringResult Calculate(ScoringConfiguration config, IReadOnlyList<ScoringRating> ratings, IReadOnlyList<ScoringEvidenceCoverage>? evidence = null)
    {
        ValidateWeights(config);
        foreach (var r in ratings)
            if (r.RatingState == TalentRatingStates.Rated && (r.Value is null || r.Value < 1 || r.Value > config.MaxRating))
                throw new TalentScoringException($"Rating for criterion {r.CriterionId} must be between 1 and {config.MaxRating}.");

        var perf = ScoreDimension(config, TalentDimensions.Performance, ratings, evidence);
        var pot = ScoreDimension(config, TalentDimensions.Potential, ratings, evidence);
        var insufficient = perf.ScorePercent is null || pot.ScorePercent is null;
        var canFinalise = perf.IsComplete && pot.IsComplete && !insufficient;
        int? box = null; string? code = null;
        if (!insufficient && canFinalise)
        {
            var def = TalentDefaults.ResolveBox(perf.Band, pot.Band);
            box = def?.BoxNumber; code = def?.Code;
        }
        return new TalentScoringResult(perf, pot, canFinalise, !canFinalise, box, code);
    }

    private static DimensionScoreResult ScoreDimension(ScoringConfiguration config, string dimension,
        IReadOnlyList<ScoringRating> ratings, IReadOnlyList<ScoringEvidenceCoverage>? evidence)
    {
        var criteria = config.Criteria.Where(c => c.IsActive && c.Dimension == dimension).ToList();
        var sourceWeights = config.SourceWeights
            .Where(s => s.IncludeInNumericalScore)
            .Select(s => (s.SourceType, Weight: dimension == TalentDimensions.Performance ? s.PerformanceWeightPercent : s.PotentialWeightPercent, s.MinimumRespondentCount))
            .Where(s => s.Weight > 0).ToList();

        var details = new List<CriterionScoreDetail>();
        var missing = new List<string>();
        var insufficientSources = new HashSet<string>();
        decimal weightedSum = 0m, assessedWeight = 0m, coveredWeight = 0m, evidenceWeight = 0m;

        foreach (var criterion in criteria)
        {
            // Duplicate submissions by the same evaluator for a criterion: the last submitted wins (no double counting).
            var mine = ratings.Where(r => r.CriterionId == criterion.CriterionId)
                .GroupBy(r => (r.SourceType, r.EvaluatorKey)).Select(g => g.Last()).ToList();

            if (mine.Count > 0 && mine.All(r => r.RatingState == TalentRatingStates.NotApplicable))
            {
                details.Add(new(criterion.CriterionId, criterion.Code, criterion.WeightPercent, null, null, TalentRatingStates.NotApplicable, []));
                if (config.AllowNotApplicableReweighting) { coveredWeight += criterion.WeightPercent; continue; }
                missing.Add(criterion.Code); continue;
            }

            decimal srcNumerator = 0m, srcDenominator = 0m, availableSourceWeight = 0m;
            var used = new List<string>();
            foreach (var (source, weight, minRespondents) in sourceWeights)
            {
                var rated = mine.Where(r => r.SourceType == source && r.RatingState == TalentRatingStates.Rated && r.Value.HasValue).ToList();
                if (rated.Count == 0) continue;
                if (rated.Count < minRespondents) { insufficientSources.Add(source); continue; }
                srcNumerator += weight * rated.Average(r => r.Value!.Value);
                srcDenominator += weight;
                used.Add(source);
            }
            availableSourceWeight = srcDenominator;
            var totalSourceWeight = sourceWeights.Sum(s => s.Weight);
            var sourcesMissing = availableSourceWeight < totalSourceWeight;

            if (srcDenominator == 0m || (sourcesMissing && !config.AllowMissingSourceReweighting) || used.Count < Math.Min(config.MinimumEvaluatorSources, sourceWeights.Count))
            {
                var state = mine.Any(r => r.RatingState == TalentRatingStates.InsufficientEvidence) ? TalentRatingStates.InsufficientEvidence : TalentRatingStates.NotAssessed;
                details.Add(new(criterion.CriterionId, criterion.Code, criterion.WeightPercent, null, null, state, used));
                if (criterion.IsMandatory) missing.Add(criterion.Code);
                continue;
            }

            var sourceWeighted = srcNumerator / srcDenominator;
            var weighted = sourceWeighted / config.MaxRating * criterion.WeightPercent;
            weightedSum += weighted; assessedWeight += criterion.WeightPercent; coveredWeight += criterion.WeightPercent;
            details.Add(new(criterion.CriterionId, criterion.Code, criterion.WeightPercent, sourceWeighted, weighted, TalentRatingStates.Rated, used));
        }

        // Evidence coverage: share of criterion weight with at least one evidence item or a system-evidence rating.
        foreach (var c in criteria)
            if ((evidence?.Any(e => e.CriterionId == c.CriterionId && e.EvidenceItems > 0) ?? false) ||
                details.Any(d => d.CriterionId == c.CriterionId && d.SourcesUsed.Contains(TalentEvaluatorSources.SystemEvidence)))
                evidenceWeight += c.WeightPercent;

        var totalWeight = criteria.Sum(c => c.WeightPercent);
        decimal? score = null;
        if (assessedWeight > 0m)
        {
            // Not Applicable / unassessed criteria are excluded (never zero-filled); score is rescaled over the assessed weight.
            score = weightedSum / assessedWeight * 100m;
        }

        var complete = missing.Count == 0 && insufficientSources.Count == 0 && score.HasValue;
        var band = score.HasValue ? new TalentScoringService().Classify(score.Value, config.LowUpperThreshold, config.HighLowerThreshold) : TalentBands.Unclassified;
        var completeness = totalWeight == 0 ? 0m : coveredWeight / totalWeight * 100m;
        var coverage = totalWeight == 0 ? 0m : evidenceWeight / totalWeight * 100m;
        return new DimensionScoreResult(dimension, score, band, completeness, coverage, details, missing, insufficientSources.ToList(), complete);
    }
}
