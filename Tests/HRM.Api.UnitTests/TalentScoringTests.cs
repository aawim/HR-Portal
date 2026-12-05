using HRM.TalentManagement.Application.Scoring;
using HRM.TalentManagement.Domain.Constants;
using Xunit;

namespace HRM.Api.UnitTests;

public sealed class TalentScoringTests
{
    private static readonly ITalentScoringService Engine = new TalentScoringService();

    private static ScoringConfiguration Config(bool reweightMissing = true, bool reweightNa = true, decimal low = 60m, decimal high = 80m, int minSources = 1)
    {
        var criteria = new List<ScoringCriterion>();
        var id = 1;
        foreach (var c in TalentDefaults.DefaultPerformanceCriteria) criteria.Add(new(id++, c.Code, c.Dimension, c.WeightPercent, c.IsMandatory));
        foreach (var c in TalentDefaults.DefaultPotentialCriteria) criteria.Add(new(id++, c.Code, c.Dimension, c.WeightPercent, c.IsMandatory));
        var sources = new List<ScoringSourceWeight>
        {
            new(TalentEvaluatorSources.DirectSupervisor, 100m, 100m)
        };
        return new ScoringConfiguration(criteria, sources, low, high, 5, minSources, reweightNa, reweightMissing);
    }

    private static List<ScoringRating> Uniform(ScoringConfiguration cfg, decimal perf, decimal pot, string source = TalentEvaluatorSources.DirectSupervisor) =>
        cfg.Criteria.Select(c => new ScoringRating(c.CriterionId, source, 1, TalentRatingStates.Rated, c.Dimension == TalentDimensions.Performance ? perf : pot)).ToList();

    [Fact]
    public void Default_weights_total_100_for_both_dimensions()
    {
        Assert.Equal(100m, TalentDefaults.DefaultPerformanceCriteria.Sum(c => c.WeightPercent));
        Assert.Equal(100m, TalentDefaults.DefaultPotentialCriteria.Sum(c => c.WeightPercent));
        Engine.ValidateWeights(Config());
    }

    [Theory]
    [InlineData(1, 1, 1)] [InlineData(3, 1, 2)] [InlineData(5, 1, 3)]
    [InlineData(1, 3, 4)] [InlineData(3, 3, 5)] [InlineData(5, 3, 6)]
    [InlineData(1, 5, 7)] [InlineData(3, 5, 8)] [InlineData(5, 5, 9)]
    public void All_nine_matrix_combinations_are_reachable(int perfRating, int potRating, int expectedBox)
    {
        // Ratings 1 => 20% (Low), 3 => 60% (Medium, exact threshold), 5 => 100% (High)
        var cfg = Config();
        var result = Engine.Calculate(cfg, Uniform(cfg, perfRating, potRating));
        Assert.True(result.CanFinalise);
        Assert.Equal(expectedBox, result.BoxNumber);
    }

    [Fact]
    public void Exact_60_and_80_percent_boundaries_are_inclusive_lower_bounds()
    {
        Assert.Equal(TalentBands.Low, Engine.Classify(59.9999m, 60m, 80m));
        Assert.Equal(TalentBands.Medium, Engine.Classify(60m, 60m, 80m));
        Assert.Equal(TalentBands.Medium, Engine.Classify(79.9999m, 60m, 80m));
        Assert.Equal(TalentBands.High, Engine.Classify(80m, 60m, 80m));
        var cfg = Config();
        Assert.Equal(80m, Engine.Calculate(cfg, Uniform(cfg, 4, 4)).Performance.ScorePercent);
    }

    [Fact]
    public void Min_and_max_scores()
    {
        var cfg = Config();
        Assert.Equal(20m, Engine.Calculate(cfg, Uniform(cfg, 1, 1)).Performance.ScorePercent);
        Assert.Equal(100m, Engine.Calculate(cfg, Uniform(cfg, 5, 5)).Potential.ScorePercent);
    }

    [Fact]
    public void Spec_example_84_and_72_gives_box_6()
    {
        var cfg = Config();
        // 84% = rating 4.2 across all performance criteria, 72% = 3.6 across potential
        var result = Engine.Calculate(cfg, Uniform(cfg, 4.2m, 3.6m));
        Assert.Equal(84m, result.Performance.ScorePercent);
        Assert.Equal(72m, result.Potential.ScorePercent);
        Assert.Equal(6, result.BoxNumber);
        Assert.Equal("BOX_6", result.BoxCode);
    }

    [Fact]
    public void Classification_uses_unrounded_score()
    {
        var cfg = Config();
        var result = Engine.Calculate(cfg, Uniform(cfg, 3.9999m, 3.9999m)); // 79.998% displays as 80.00 but must stay Medium
        Assert.Equal(TalentBands.Medium, result.Performance.Band);
        Assert.Equal(80.00m, Math.Round(result.Performance.ScorePercent!.Value, 2));
    }

    [Fact]
    public void Invalid_weights_are_rejected()
    {
        var cfg = Config();
        var bad = cfg with { Criteria = cfg.Criteria.Select((c, i) => i == 0 ? c with { WeightPercent = 25m } : c).ToList() };
        Assert.Throws<TalentScoringException>(() => Engine.Calculate(bad, []));
    }

    [Fact]
    public void Missing_mandatory_criteria_blocks_finalisation_and_never_scores_zero()
    {
        var cfg = Config();
        var ratings = Uniform(cfg, 5, 5).Where(r => r.CriterionId != 1).ToList(); // drop KPI (mandatory)
        var result = Engine.Calculate(cfg, ratings);
        Assert.False(result.CanFinalise);
        Assert.True(result.IsInsufficientEvidence);
        Assert.Contains("PERF_KPI", result.Performance.MissingMandatoryCriteria);
        Assert.Equal(100m, result.Performance.ScorePercent); // missing criterion excluded, not zero
        Assert.True(result.Performance.CompletenessPercent < 100m);
        Assert.Null(result.BoxNumber);
    }

    [Fact]
    public void Not_applicable_is_excluded_not_zero()
    {
        var cfg = Config();
        var ratings = Uniform(cfg, 5, 5);
        ratings[5] = new ScoringRating(ratings[5].CriterionId, TalentEvaluatorSources.DirectSupervisor, 1, TalentRatingStates.NotApplicable, null);
        var result = Engine.Calculate(cfg, ratings);
        Assert.Equal(100m, result.Performance.ScorePercent);
        Assert.True(result.CanFinalise);
    }

    [Fact]
    public void Insufficient_evidence_state_is_not_zero_and_blocks_finalisation()
    {
        var cfg = Config();
        var ratings = Uniform(cfg, 5, 5);
        ratings[0] = new ScoringRating(1, TalentEvaluatorSources.DirectSupervisor, 1, TalentRatingStates.InsufficientEvidence, null);
        var result = Engine.Calculate(cfg, ratings);
        Assert.False(result.CanFinalise);
        Assert.Equal(TalentRatingStates.InsufficientEvidence, result.Performance.Criteria.First(c => c.CriterionId == 1).State);
    }

    [Fact]
    public void No_ratings_at_all_is_unclassified()
    {
        var result = Engine.Calculate(Config(), []);
        Assert.Null(result.Performance.ScorePercent);
        Assert.Equal(TalentBands.Unclassified, result.Performance.Band);
        Assert.True(result.IsInsufficientEvidence);
    }

    [Fact]
    public void Duplicate_submissions_from_same_evaluator_do_not_double_count()
    {
        var cfg = Config();
        var ratings = Uniform(cfg, 3, 3);
        ratings.AddRange(Uniform(cfg, 5, 5)); // same evaluator resubmits: last wins
        var result = Engine.Calculate(cfg, ratings);
        Assert.Equal(100m, result.Performance.ScorePercent);
    }

    [Fact]
    public void Multiple_sources_are_source_weighted_first_then_criterion_weighted()
    {
        var criteria = TalentDefaults.DefaultPerformanceCriteria.Select((c, i) => new ScoringCriterion(i + 1, c.Code, c.Dimension, c.WeightPercent, true)).Concat(
            TalentDefaults.DefaultPotentialCriteria.Select((c, i) => new ScoringCriterion(100 + i, c.Code, c.Dimension, c.WeightPercent, true))).ToList();
        var sources = new List<ScoringSourceWeight>
        {
            new(TalentEvaluatorSources.SystemEvidence, 40m, 20m),
            new(TalentEvaluatorSources.DirectSupervisor, 35m, 35m),
            new(TalentEvaluatorSources.HeadOfDepartment, 15m, 25m),
            new(TalentEvaluatorSources.PeerEvaluator, 10m, 20m, true, 1)
        };
        var cfg = ScoringConfiguration.Default(criteria, sources);
        var ratings = new List<ScoringRating>();
        foreach (var c in criteria)
        {
            ratings.Add(new(c.CriterionId, TalentEvaluatorSources.SystemEvidence, 0, TalentRatingStates.Rated, 5));
            ratings.Add(new(c.CriterionId, TalentEvaluatorSources.DirectSupervisor, 1, TalentRatingStates.Rated, 3));
            ratings.Add(new(c.CriterionId, TalentEvaluatorSources.HeadOfDepartment, 2, TalentRatingStates.Rated, 3));
            ratings.Add(new(c.CriterionId, TalentEvaluatorSources.PeerEvaluator, 3, TalentRatingStates.Rated, 3));
        }
        // perf: (40*5 + 35*3 + 15*3 + 10*3)/100 = 3.8 => 76%
        Assert.Equal(76m, Engine.Calculate(cfg, ratings).Performance.ScorePercent);
    }

    [Fact]
    public void Missing_source_is_reweighted_when_allowed_and_blocks_when_not()
    {
        var criteria = TalentDefaults.DefaultPerformanceCriteria.Select((c, i) => new ScoringCriterion(i + 1, c.Code, c.Dimension, c.WeightPercent, true)).Concat(
            TalentDefaults.DefaultPotentialCriteria.Select((c, i) => new ScoringCriterion(100 + i, c.Code, c.Dimension, c.WeightPercent, true))).ToList();
        var sources = new List<ScoringSourceWeight> { new(TalentEvaluatorSources.SystemEvidence, 50m, 50m), new(TalentEvaluatorSources.DirectSupervisor, 50m, 50m) };
        var ratings = criteria.Select(c => new ScoringRating(c.CriterionId, TalentEvaluatorSources.DirectSupervisor, 1, TalentRatingStates.Rated, 4)).ToList();
        var allowed = ScoringConfiguration.Default(criteria, sources);
        Assert.Equal(80m, Engine.Calculate(allowed, ratings).Performance.ScorePercent);
        Assert.True(Engine.Calculate(allowed, ratings).CanFinalise);
        var strict = allowed with { AllowMissingSourceReweighting = false };
        Assert.False(Engine.Calculate(strict, ratings).CanFinalise);
    }

    [Fact]
    public void Self_assessment_does_not_affect_numerical_score()
    {
        var cfg = Config();
        var ratings = Uniform(cfg, 3, 3);
        ratings.AddRange(Uniform(cfg, 5, 5, TalentEvaluatorSources.SelfAssessment).Select(r => r with { EvaluatorKey = 9 }));
        Assert.Equal(60m, Engine.Calculate(cfg, ratings).Performance.ScorePercent);
    }

    [Fact]
    public void Minimum_peer_respondents_protect_anonymity()
    {
        var criteria = TalentDefaults.DefaultPerformanceCriteria.Select((c, i) => new ScoringCriterion(i + 1, c.Code, c.Dimension, c.WeightPercent, true)).Concat(
            TalentDefaults.DefaultPotentialCriteria.Select((c, i) => new ScoringCriterion(100 + i, c.Code, c.Dimension, c.WeightPercent, true))).ToList();
        var sources = new List<ScoringSourceWeight> { new(TalentEvaluatorSources.PeerEvaluator, 100m, 100m, true, 3) };
        var cfg = ScoringConfiguration.Default(criteria, sources);
        var ratings = criteria.Select(c => new ScoringRating(c.CriterionId, TalentEvaluatorSources.PeerEvaluator, 1, TalentRatingStates.Rated, 5)).ToList();
        var result = Engine.Calculate(cfg, ratings);
        Assert.False(result.CanFinalise);
        Assert.Contains(TalentEvaluatorSources.PeerEvaluator, result.Performance.InsufficientSources);
    }

    [Fact]
    public void Out_of_range_rating_is_rejected()
    {
        var cfg = Config();
        Assert.Throws<TalentScoringException>(() => Engine.Calculate(cfg, [new(1, TalentEvaluatorSources.DirectSupervisor, 1, TalentRatingStates.Rated, 6m)]));
    }

    [Fact]
    public void Threshold_configuration_version_changes_reclassify_deterministically()
    {
        var v1 = Config(low: 60m, high: 80m);
        var v2 = Config(low: 50m, high: 70m);
        Assert.Equal(TalentBands.Medium, Engine.Calculate(v1, Uniform(v1, 3.5m, 3.5m)).Performance.Band);
        Assert.Equal(TalentBands.High, Engine.Calculate(v2, Uniform(v2, 3.5m, 3.5m)).Performance.Band);
    }

    [Fact]
    public void Calculation_is_deterministic()
    {
        var cfg = Config();
        var ratings = Uniform(cfg, 3.7m, 4.1m);
        Assert.Equal(Engine.Calculate(cfg, ratings).Performance.ScorePercent, Engine.Calculate(cfg, ratings).Performance.ScorePercent);
    }
}
