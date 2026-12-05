using HRM.Models;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HRM.Api.UnitTests;

public sealed class TalentModelTests
{
    [Fact]
    public void All_talent_entities_map_to_TL_prefixed_tables_with_keys()
    {
        using var db = new QueryFactory().CreateDbContext();
        var talent = db.Model.GetEntityTypes().Where(e => e.ClrType.Namespace == typeof(TalentAssessment).Namespace).ToList();
        Assert.True(talent.Count >= 28);
        foreach (var e in talent)
        {
            Assert.StartsWith("TL_", e.GetTableName());
            Assert.NotNull(e.FindPrimaryKey());
        }
    }

    [Fact]
    public void Duplicate_assessments_and_active_placements_are_prevented_by_unique_indexes()
    {
        using var db = new QueryFactory().CreateDbContext();
        var assessment = db.Model.FindEntityType(typeof(TalentAssessment))!;
        Assert.Contains(assessment.GetIndexes(), i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(["AssessmentCycleId", "IndividualId", "JobId"]));
        var placement = db.Model.FindEntityType(typeof(TalentMatrixPlacement))!;
        var idx = placement.GetIndexes().Single(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(["AssessmentCycleId", "IndividualId", "JobId"]));
        Assert.Contains("IsActive", idx.GetFilter());
    }

    [Fact]
    public void Scores_keep_unrounded_precision_and_original_ratings_are_separate_from_adjustments()
    {
        using var db = new QueryFactory().CreateDbContext();
        Assert.Equal(6, db.Model.FindEntityType(typeof(TalentAssessment))!.FindProperty("PerformanceScorePercent")!.GetScale());
        Assert.NotNull(db.Model.FindEntityType(typeof(TalentCalibrationAdjustment))!.FindProperty("OriginalValue"));
        Assert.NotNull(db.Model.FindEntityType(typeof(TalentAssessmentScoreSnapshot))!.FindProperty("IsCalibrated"));
    }
}
