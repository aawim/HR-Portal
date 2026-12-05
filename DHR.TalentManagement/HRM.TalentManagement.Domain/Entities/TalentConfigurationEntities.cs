using HRM.TalentManagement.Domain.Constants;

namespace HRM.TalentManagement.Domain.Entities;

public abstract class TalentAuditableEntity
{
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public int? CreatedByUserId { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public int? UpdatedByUserId { get; set; }
    public bool IsValid { get; set; } = true;
    public int ConcurrencyVersion { get; set; } = 1;
    public int? OperationLogId { get; set; }
}

/// <summary>Physical table: TL_AssessmentFrameworks</summary>
public class TalentAssessmentFramework : TalentAuditableEntity
{
    public int AssessmentFrameworkId { get; set; }
    public int OrganisationId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? PresetKey { get; set; }
    public bool IsDefaultForOrganisation { get; set; }
    public bool IsActive { get; set; } = true;

    // Applicability scoping (nullable = applies to all in organisation unless overridden by a more specific framework)
    public int? ApplicableJobFamilyId { get; set; }
    public string? ApplicableJobFamilyName { get; set; }
    public string? ApplicableGradeCode { get; set; }
    public byte? ApplicableSkillLevel { get; set; }
    public int? ApplicableOrganisationStructureId { get; set; }
    public string? ApplicableEmployeeCategory { get; set; }
    public int? ApplicableJobTypeId { get; set; }
    public int? ApplicablePositionClassificationId { get; set; }

    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public int ActiveVersionNumber { get; set; } = 1;

    public ICollection<TalentAssessmentFrameworkVersion> Versions { get; set; } = new List<TalentAssessmentFrameworkVersion>();
}

/// <summary>Physical table: TL_AssessmentFrameworkVersions</summary>
public class TalentAssessmentFrameworkVersion : TalentAuditableEntity
{
    public int AssessmentFrameworkVersionId { get; set; }
    public int AssessmentFrameworkId { get; set; }
    public int OrganisationId { get; set; }
    public int VersionNumber { get; set; } = 1;
    public string Status { get; set; } = "Active"; // Draft, Active, Superseded, Archived
    public decimal LowUpperThreshold { get; set; } = TalentDefaults.DefaultLowUpperThreshold;   // < 60% => Low
    public decimal HighLowerThreshold { get; set; } = TalentDefaults.DefaultHighLowerThreshold; // >= 80% => High
    public int MaxRatingValue { get; set; } = TalentDefaults.DefaultMaxRating;
    public int MinimumEvaluatorSources { get; set; } = 1;
    public int MinimumPeerRespondents { get; set; } = TalentDefaults.DefaultMinPeerRespondents;
    public decimal ExtremeLowRatingThreshold { get; set; } = 1.0m;
    public decimal ExtremeHighRatingThreshold { get; set; } = 5.0m;
    public bool RequireEvidenceForExtremeRatings { get; set; } = true;
    public bool RequireCommentsForExtremeRatings { get; set; } = true;
    public bool AllowNotApplicableReweighting { get; set; } = true;
    public bool AllowMissingSourceReweighting { get; set; } = true;
    public DateTime PublishedAtUtc { get; set; } = DateTime.UtcNow;
    public string? VersionNotes { get; set; }

    public TalentAssessmentFramework? Framework { get; set; }
    public ICollection<TalentAssessmentCriterion> Criteria { get; set; } = new List<TalentAssessmentCriterion>();
    public ICollection<TalentAssessmentCriterionWeight> CriterionWeights { get; set; } = new List<TalentAssessmentCriterionWeight>();
    public ICollection<TalentAssessmentRatingScale> RatingScales { get; set; } = new List<TalentAssessmentRatingScale>();
    public ICollection<TalentAssessmentSourceWeight> SourceWeights { get; set; } = new List<TalentAssessmentSourceWeight>();
}

/// <summary>Physical table: TL_AssessmentCriteria</summary>
public class TalentAssessmentCriterion : TalentAuditableEntity
{
    public int AssessmentCriterionId { get; set; }
    public int AssessmentFrameworkVersionId { get; set; }
    public int OrganisationId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Dimension { get; set; } = TalentDimensions.Performance; // Performance | Potential
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsMandatory { get; set; } = true;
    public bool MandatoryEvidence { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }

    public TalentAssessmentFrameworkVersion? FrameworkVersion { get; set; }
    public ICollection<TalentAssessmentRatingDescription> RatingDescriptions { get; set; } = new List<TalentAssessmentRatingDescription>();
}

/// <summary>Physical table: TL_AssessmentCriterionWeights</summary>
public class TalentAssessmentCriterionWeight : TalentAuditableEntity
{
    public int AssessmentCriterionWeightId { get; set; }
    public int AssessmentFrameworkVersionId { get; set; }
    public int AssessmentCriterionId { get; set; }
    public string Dimension { get; set; } = TalentDimensions.Performance;
    public decimal WeightPercent { get; set; }
    public bool IsActive { get; set; } = true;

    public TalentAssessmentFrameworkVersion? FrameworkVersion { get; set; }
    public TalentAssessmentCriterion? Criterion { get; set; }
}

/// <summary>Physical table: TL_AssessmentRatingScales</summary>
public class TalentAssessmentRatingScale : TalentAuditableEntity
{
    public int AssessmentRatingScaleId { get; set; }
    public int AssessmentFrameworkVersionId { get; set; }
    public int RatingValue { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool RequiresJustification { get; set; }
    public bool RequiresEvidence { get; set; }

    public TalentAssessmentFrameworkVersion? FrameworkVersion { get; set; }
}

/// <summary>Physical table: TL_AssessmentRatingDescriptions</summary>
public class TalentAssessmentRatingDescription : TalentAuditableEntity
{
    public int AssessmentRatingDescriptionId { get; set; }
    public int AssessmentCriterionId { get; set; }
    public int RatingValue { get; set; }
    public string BehavioralAnchor { get; set; } = string.Empty;

    public TalentAssessmentCriterion? Criterion { get; set; }
}

/// <summary>Physical table: TL_AssessmentSourceWeights</summary>
public class TalentAssessmentSourceWeight : TalentAuditableEntity
{
    public int AssessmentSourceWeightId { get; set; }
    public int AssessmentFrameworkVersionId { get; set; }
    public string SourceType { get; set; } = TalentEvaluatorSources.DirectSupervisor;
    public decimal PerformanceWeightPercent { get; set; }
    public decimal PotentialWeightPercent { get; set; }
    public bool IncludeInNumericalScore { get; set; } = true;
    public bool IsConfidentialSource { get; set; }
    public int MinimumRespondentCount { get; set; } = 1;

    public TalentAssessmentFrameworkVersion? FrameworkVersion { get; set; }
}

/// <summary>Physical table: TL_MatrixConfigurations</summary>
public class TalentMatrixConfiguration : TalentAuditableEntity
{
    public int MatrixConfigurationId { get; set; }
    public int OrganisationId { get; set; }
    public string Name { get; set; } = "Enterprise 9-Box Talent Matrix";
    public int VersionNumber { get; set; } = 1;
    public decimal PerformanceLowUpperThreshold { get; set; } = TalentDefaults.DefaultLowUpperThreshold;
    public decimal PerformanceHighLowerThreshold { get; set; } = TalentDefaults.DefaultHighLowerThreshold;
    public decimal PotentialLowUpperThreshold { get; set; } = TalentDefaults.DefaultLowUpperThreshold;
    public decimal PotentialHighLowerThreshold { get; set; } = TalentDefaults.DefaultHighLowerThreshold;
    public bool IsActive { get; set; } = true;

    public ICollection<TalentMatrixCategory> Categories { get; set; } = new List<TalentMatrixCategory>();
}

/// <summary>Physical table: TL_MatrixCategories</summary>
public class TalentMatrixCategory : TalentAuditableEntity
{
    public int MatrixCategoryId { get; set; }
    public int MatrixConfigurationId { get; set; }
    public int OrganisationId { get; set; }
    public int BoxNumber { get; set; } // 1..9
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PerformanceBand { get; set; } = TalentBands.Medium;
    public string PotentialBand { get; set; } = TalentBands.Medium;
    public string ColorHex { get; set; } = "#06b6d4";
    public string BadgeClass { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string RecommendedActionsJson { get; set; } = "[]";

    public TalentMatrixConfiguration? MatrixConfiguration { get; set; }
}
