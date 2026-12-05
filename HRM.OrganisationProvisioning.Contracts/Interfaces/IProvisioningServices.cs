namespace HRM.OrganisationProvisioning.Contracts.Interfaces;

public interface IProvisioningHandler
{
    TemplateCategory SupportedCategory { get; }
    string ConfigurationType { get; }

    Task<ProvisioningValidationResult> ValidateAsync(ProvisioningContext context, GlobalTemplateDto template, GlobalTemplateVersionDto version, CancellationToken cancellationToken = default);
    Task<ProvisioningJobItemDto> ProvisionAsync(ProvisioningContext context, GlobalTemplateDto template, GlobalTemplateVersionDto version, CancellationToken cancellationToken = default);
    Task<bool> RollbackItemAsync(long organisationId, ProvisioningJobItemDto item, CancellationToken cancellationToken = default);
}

public interface IOrganisationProvisioningService
{
    // Platform Administration: Industries, Operating Models, Global Templates, Solution Packs
    IReadOnlyList<IndustryDto> ListIndustries();
    IndustryDto UpsertIndustry(long actorUserId, IndustryDto industry);
    IReadOnlyList<OperatingModelDto> ListOperatingModels();

    IReadOnlyList<GlobalTemplateDto> ListGlobalTemplates(TemplateCategory? category = null, string? industryCode = null, string? search = null);
    GlobalTemplateDto CreateGlobalTemplate(long actorUserId, GlobalTemplateDto template, Dictionary<string, string> initialSettings);
    GlobalTemplateVersionDto CreateNewGlobalTemplateDraftVersion(long actorUserId, long globalTemplateId, Dictionary<string, string> updatedSettings, string releaseNotes);
    GlobalTemplateVersionDto PublishGlobalTemplateVersion(long actorUserId, long globalTemplateId, int versionNumber);

    IReadOnlyList<SolutionPackDto> ListSolutionPacks(string? industryCode = null);
    SolutionPackDto SaveSolutionPack(long actorUserId, SolutionPackDto pack);
    ProvisioningValidationResult ValidateSolutionPack(long solutionPackId);
    SolutionPackDto PublishSolutionPack(long actorUserId, long solutionPackId);

    // Provisioning Engine: Preview, Validate, Execute (Idempotent), Retry, Rollback
    Task<ProvisioningPreviewResult> PreviewProvisioningAsync(ProvisioningContext context, CancellationToken cancellationToken = default);
    Task<ProvisioningJobDto> ExecuteProvisioningAsync(ProvisioningContext context, CancellationToken cancellationToken = default);
    ProvisioningJobDto? GetProvisioningJob(long organisationId, long jobId);
    IReadOnlyList<ProvisioningJobDto> ListProvisioningJobs(long? organisationId = null);
    Task<ProvisioningJobDto> RetryFailedItemsAsync(long actorUserId, long organisationId, long jobId, CancellationToken cancellationToken = default);
    Task<ProvisioningRollbackResult> RollbackProvisioningJobAsync(long actorUserId, long organisationId, long jobId, CancellationToken cancellationToken = default);

    // Organisation Template Centre: Local Templates, Import, Customise, 3-Way Compare & Selective Upgrade
    IReadOnlyList<OrganisationTemplateDto> ListOrganisationTemplates(long organisationId, TemplateCategory? category = null);
    OrganisationTemplateDto ImportGlobalTemplate(long actorUserId, long organisationId, string globalTemplateCode, string? customLocalName = null, Dictionary<string, string>? customSettings = null);
    OrganisationTemplateDto CustomiseOrganisationTemplate(long actorUserId, long organisationId, long localTemplateId, string newName, Dictionary<string, string> updatedSettings);
    void MarkTemplateOperationallyReferenced(long organisationId, long localTemplateId, int assignedEmployeeCount = 1);
    ThreeWayComparisonDto CompareTemplateWithLatestGlobal(long organisationId, long localTemplateId);
    OrganisationTemplateDto ApplySelectiveUpgrade(long actorUserId, long organisationId, long localTemplateId, IEnumerable<string> settingKeysToAdopt);

    // Rotation Templates
    IReadOnlyList<RotationTemplateDto> ListRotationTemplates(long organisationId);
    RotationTemplateDto SaveRotationTemplate(long actorUserId, long organisationId, RotationTemplateDto rotation);

    // Default Work Arrangement Policies & Simulation
    IReadOnlyList<DefaultAssignmentPolicyDto> ListAssignmentPolicies(long organisationId);
    DefaultAssignmentPolicyDto SaveAssignmentPolicy(long actorUserId, long organisationId, DefaultAssignmentPolicyDto policy);
    IReadOnlyList<PolicySimulationResultDto> SimulateAssignmentPolicies(long organisationId, IEnumerable<PolicySimulationEmployeeDto> employees);

    // Onboarding Wizard Drafts & Dashboards
    OnboardingDraftDto GetOrCreateOnboardingDraft(long organisationId);
    OnboardingDraftDto SaveOnboardingDraft(OnboardingDraftDto draft);
    PlatformProvisioningDashboardDto GetPlatformDashboard();
    TemplateCentreDashboardDto GetTemplateCentreDashboard(long organisationId);
}
