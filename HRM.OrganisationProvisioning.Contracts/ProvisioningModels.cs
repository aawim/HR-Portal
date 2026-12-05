namespace HRM.OrganisationProvisioning.Contracts;

public sealed class IndustryDto
{
    public long IndustryId { get; set; }
    public long? ParentIndustryId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> SupportedOperatingModels { get; set; } = [];
    public List<string> RecommendedPackCodes { get; set; } = [];
    public bool IsActive { get; set; } = true;
}

public sealed class OperatingModelDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Supports24x7 { get; set; }
    public bool SupportsShifts { get; set; }
    public bool SupportsFlexible { get; set; }
}

public sealed class GlobalTemplateDto
{
    public long GlobalTemplateId { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TemplateCategory Category { get; set; }
    public List<string> ApplicableIndustryCodes { get; set; } = [];
    public List<string> ApplicableOperatingModels { get; set; } = [];
    public string? RequiredFeatureKey { get; set; }
    public bool RequiresConfirmation { get; set; }
    public bool IsSystemProtected { get; set; } = true;
    public int CurrentPublishedVersion { get; set; } = 1;
    public List<GlobalTemplateVersionDto> Versions { get; set; } = [];
}

public sealed class GlobalTemplateVersionDto
{
    public long VersionId { get; set; }
    public long GlobalTemplateId { get; set; }
    public int VersionNumber { get; set; } = 1;
    public TemplateLifecycleStatus Status { get; set; } = TemplateLifecycleStatus.Published;
    public string ReleaseNotes { get; set; } = string.Empty;
    public string ContentChecksum { get; set; } = string.Empty;
    public Dictionary<string, string> Settings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> DependencyTemplateCodes { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAtUtc { get; set; }
}

public sealed class SolutionPackDto
{
    public long SolutionPackId { get; set; }
    public string PackCode { get; set; } = string.Empty;
    public string PackName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PrimaryIndustryCode { get; set; } = string.Empty;
    public string PackType { get; set; } = "PrimaryIndustry"; // PrimaryIndustry | OperatingModel | AddOn | Regional
    public int CurrentVersion { get; set; } = 1;
    public TemplateLifecycleStatus Status { get; set; } = TemplateLifecycleStatus.Published;
    public string? RequiredFeatureKey { get; set; }
    public int CommercialPriority { get; set; } = 10;
    public bool IsRecommended { get; set; } = true;
    public List<SolutionPackItemDto> Items { get; set; } = [];
}

public sealed class SolutionPackItemDto
{
    public long PackItemId { get; set; }
    public string GlobalTemplateCode { get; set; } = string.Empty;
    public int TemplateVersion { get; set; } = 1;
    public TemplateCategory Category { get; set; }
    public int ExecutionOrder { get; set; }
    public bool IsRequired { get; set; }
    public bool IsRecommended { get; set; } = true;
    public bool RequiresConfirmation { get; set; }
    public bool DefaultSelected { get; set; } = true;
}

public sealed class OrganisationTemplateDto
{
    public long LocalTemplateId { get; set; }
    public long OrganisationId { get; set; }
    public long? GlobalTemplateId { get; set; }
    public string? GlobalTemplateCode { get; set; }
    public int? AdoptedVersionNumber { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public TemplateCategory Category { get; set; }
    public string SourceType { get; set; } = "IndustryPack"; // IndustryPack | GlobalTemplate | OrganisationCustom | ClonedTemplate
    public CustomisationStatus CustomisationStatus { get; set; } = CustomisationStatus.Unmodified;
    public Dictionary<string, string> AdoptedSourceSettings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> CurrentLocalSettings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool IsOperationallyReferenced { get; set; }
    public bool PendingConfirmation { get; set; }
    public int AssignedEmployeeCount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ThreeWayFieldDiffDto
{
    public string SettingKey { get; set; } = string.Empty;
    public string DisplayLabel { get; set; } = string.Empty;
    public string OriginalValue { get; set; } = string.Empty;
    public string LocalValue { get; set; } = string.Empty;
    public string NewGlobalValue { get; set; } = string.Empty;
    public bool IsLocallyCustomised { get; set; }
    public bool AdoptNewGlobal { get; set; }
}

public sealed class ThreeWayComparisonDto
{
    public long LocalTemplateId { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public int AdoptedVersion { get; set; }
    public int LatestGlobalVersion { get; set; }
    public List<ThreeWayFieldDiffDto> Fields { get; set; } = [];
}

public sealed class RotationDaySlotDto
{
    public int DayIndex { get; set; }
    public string ShiftCode { get; set; } = "O"; // M | E | N | D | A | O
    public string ShiftLabel { get; set; } = "Off";
    public decimal Hours { get; set; }
}

public sealed class RotationTemplateDto
{
    public long RotationTemplateId { get; set; }
    public long OrganisationId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string IndustryHint { get; set; } = string.Empty;
    public DateOnly AnchorDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.Date);
    public List<RotationDaySlotDto> Slots { get; set; } = [];
    public bool IsActive { get; set; } = true;
}

public sealed class PolicyConditionDto
{
    public string Field { get; set; } = "Department"; // Department | Branch | Division | JobFamily | Position | EmployeeCategory | EmploymentType | Team
    public string Operator { get; set; } = "Equals"; // Equals | In
    public string Value { get; set; } = string.Empty;
}

public sealed class DefaultAssignmentPolicyDto
{
    public long PolicyId { get; set; }
    public long OrganisationId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<PolicyConditionDto> Conditions { get; set; } = [];
    public string? WorkTemplateCode { get; set; }
    public string? RotationTemplateCode { get; set; }
    public string ArrangementLabel { get; set; } = string.Empty;
    public AssignmentMode AssignmentMode { get; set; } = AssignmentMode.DraftRoster;
    public int Priority { get; set; } = 100;
    public DateOnly EffectiveFrom { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.Date);
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PolicySimulationEmployeeDto
{
    public long EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
    public string JobFamily { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string EmployeeCategory { get; set; } = string.Empty;
    public bool HasApprovedIndividualArrangement { get; set; }
    public string? ExistingArrangement { get; set; }
}

public sealed class PolicySimulationResultDto
{
    public long EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string? RecommendedArrangement { get; set; }
    public string? MatchedPolicyName { get; set; }
    public AssignmentMode? RecommendedMode { get; set; }
    public bool HasConflict { get; set; }
    public bool PreservedIndividualOverride { get; set; }
    public List<string> Explanation { get; set; } = [];
}

public sealed class ProvisioningContext
{
    public long OrganisationId { get; set; }
    public long ActorUserId { get; set; }
    public string IdempotencyKey { get; set; } = Guid.NewGuid().ToString("N");
    public List<string> PackCodes { get; set; } = [];
    public List<string> SelectedTemplateCodes { get; set; } = [];
    public Dictionary<string, Dictionary<string, string>> LocalSettingOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> ConfirmedTemplateCodes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public ConflictResolutionStrategy DefaultConflictStrategy { get; set; } = ConflictResolutionStrategy.ReuseExisting;
    public bool IsDemoEnvironment { get; set; }
}

public sealed class ProvisioningConflictDto
{
    public string TemplateCode { get; set; } = string.Empty;
    public string ConflictType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ConflictResolutionStrategy SuggestedResolution { get; set; } = ConflictResolutionStrategy.ReuseExisting;
}

public sealed class ProvisioningValidationResult
{
    public bool IsValid { get; set; } = true;
    public List<string> Errors { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
    public List<ProvisioningConflictDto> Conflicts { get; set; } = [];
    public List<string> SkippedUnlicensedItems { get; set; } = [];
    public List<string> ItemsRequiringConfirmation { get; set; } = [];
}

public sealed class ProvisioningPreviewResult
{
    public long OrganisationId { get; set; }
    public List<string> ResolvedPackCodes { get; set; } = [];
    public int DeduplicatedTemplateCount { get; set; }
    public Dictionary<string, int> CountsByCategory { get; set; } = new();
    public List<string> NewTemplateCodes { get; set; } = [];
    public List<string> ReusedTemplateCodes { get; set; } = [];
    public List<string> SkippedUnlicensedCodes { get; set; } = [];
    public List<string> ConfirmationRequiredCodes { get; set; } = [];
    public ProvisioningValidationResult Validation { get; set; } = new();
}

public sealed class ProvisioningJobItemDto
{
    public long JobItemId { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public TemplateCategory Category { get; set; }
    public string HandlerType { get; set; } = string.Empty;
    public ProvisioningItemStatus Status { get; set; } = ProvisioningItemStatus.Pending;
    public long? CreatedLocalEntityId { get; set; }
    public string? Message { get; set; }
}

public sealed class ProvisioningJobDto
{
    public long JobId { get; set; }
    public long OrganisationId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public List<string> PackCodes { get; set; } = [];
    public long RequestedByUserId { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public ProvisioningJobStatus Status { get; set; } = ProvisioningJobStatus.Provisioning;
    public int TotalItems { get; set; }
    public int CompletedItems { get; set; }
    public int SkippedItems { get; set; }
    public int FailedItems { get; set; }
    public int PendingConfirmationItems { get; set; }
    public int ProgressPercentage => TotalItems == 0 ? 100 : (int)Math.Round((double)(CompletedItems + SkippedItems + PendingConfirmationItems) * 100 / TotalItems);
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString("N");
    public List<ProvisioningJobItemDto> Items { get; set; } = [];
}

public sealed class ProvisioningRollbackResult
{
    public long JobId { get; set; }
    public bool Succeeded { get; set; }
    public int RemovedUnusedCount { get; set; }
    public int PreservedReferencedCount { get; set; }
    public List<string> PreservedReasons { get; set; } = [];
}

public sealed class OnboardingDraftDto
{
    public long OrganisationId { get; set; }
    public int CurrentStep { get; set; } = 1;
    public string OrganisationName { get; set; } = string.Empty;
    public string PrimaryIndustryCode { get; set; } = "HEALTHCARE";
    public List<string> SelectedOperatingModels { get; set; } = ["CONTINUOUS_24X7"];
    public List<string> SelectedPackCodes { get; set; } = ["HEALTHCARE_ESSENTIALS"];
    public List<string> SelectedTemplateCodes { get; set; } = [];
    public Dictionary<string, Dictionary<string, string>> CustomisedSettings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed record PlatformProvisioningDashboardDto(
    int PublishedSolutionPacks,
    int GlobalTemplates,
    int ActiveIndustries,
    int OrganisationsUsingPacks,
    int TotalProvisioningJobs,
    int FailedProvisioningJobs);

public sealed record TemplateCentreDashboardDto(
    long OrganisationId,
    int AdoptedPacks,
    int OrganisationTemplates,
    int AvailableGlobalTemplates,
    int AvailableUpdates,
    int PendingConfirmations);
