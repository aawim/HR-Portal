namespace HRM.OrganisationProvisioning.Contracts;

public enum TemplateCategory
{
    WorkTemplate = 1,
    RotationTemplate = 2,
    DutyTemplate = 3,
    AttendancePolicy = 4,
    RoleTemplate = 5,
    ApprovalWorkflow = 6,
    PayrollComponent = 7,
    LeaveCategory = 8,
    Checklist = 9,
    OrganisationStructure = 10
}

public enum TemplateLifecycleStatus
{
    Draft = 1,
    UnderReview = 2,
    Approved = 3,
    Published = 4,
    Superseded = 5,
    Retired = 6
}

public enum CustomisationStatus
{
    Unmodified = 1,
    Customised = 2,
    UpdateAvailable = 3,
    DeprecatedSource = 4
}

public enum AssignmentMode
{
    SuggestOnly = 1,
    AutoAssign = 2,
    DraftRoster = 3
}

public enum ProvisioningJobStatus
{
    Draft = 1,
    PendingConfiguration = 2,
    Validating = 3,
    ReadyForProvisioning = 4,
    Provisioning = 5,
    PartiallyProvisioned = 6,
    ProvisioningFailed = 7,
    PendingPolicyConfirmation = 8,
    Ready = 9,
    RolledBack = 10
}

public enum ProvisioningItemStatus
{
    Pending = 1,
    Completed = 2,
    Skipped = 3,
    Failed = 4,
    PendingConfirmation = 5,
    RolledBack = 6
}

public enum ConflictResolutionStrategy
{
    ReuseExisting = 1,
    CreateSeparate = 2,
    SkipItem = 3,
    MergeSupportedChanges = 4,
    ReplaceUnused = 5,
    RequestAdminReview = 6
}
