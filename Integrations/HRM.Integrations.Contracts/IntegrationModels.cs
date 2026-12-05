namespace HRM.Integrations.Contracts;

public sealed record IntegrationProviderDescriptor(
    string ProviderCode,
    string ProviderName,
    string ProviderType,
    string Description,
    IReadOnlyList<string> SupportedCapabilities,
    bool IsActive = true);

public sealed class IntegrationConnectionDto
{
    public int IntegrationConnectionId { get; set; }
    public int? TenantId { get; set; }
    public int OrganisationId { get; set; }
    public string ProviderCode { get; set; } = IntegrationProviderCodes.SapS4HanaCloud;
    public string ConnectionName { get; set; } = "";
    public IntegrationEnvironmentType EnvironmentType { get; set; } = IntegrationEnvironmentType.Test;
    public string BaseUrl { get; set; } = "";
    public IntegrationAuthType AuthenticationType { get; set; } = IntegrationAuthType.OAuth2ClientCredentials;
    /// <summary>Opaque secret vault/store key. Plain-text secrets are never returned.</summary>
    public string SecretReference { get; set; } = "";
    public string? SapSystemId { get; set; }
    public string? SapClient { get; set; }
    public string? SapCompanyCode { get; set; }
    public string? SapLogicalSystem { get; set; }
    public int TimeoutSeconds { get; set; } = 30;
    public int BatchSize { get; set; } = 100;
    public bool UseSimulator { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; }
    public DateTime? LastConnectionTestDateUtc { get; set; }
    public DateTime? LastSuccessfulConnectionDateUtc { get; set; }
    public string? ConfigurationJson { get; set; }
}

public sealed class IntegrationConnectionContext
{
    public required IntegrationConnectionDto Connection { get; init; }
    public bool ReadOnlyTest { get; init; } = true;
    public string? ResolvedSecretValue { get; init; }
}

public sealed class IntegrationConnectionResult
{
    public bool IsSuccess { get; set; }
    public bool IsSimulated { get; set; }
    public string Status { get; set; } = "";
    public string Message { get; set; } = "";
    public IReadOnlyList<string> DiscoveredCapabilities { get; set; } = [];
    public long LatencyMs { get; set; }
    public DateTime TestedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class IntegrationExecutionContext
{
    public required IntegrationConnectionDto Connection { get; init; }
    public required string OperationType { get; init; }
    public required string CorrelationId { get; init; }
    public required string IdempotencyKey { get; init; }
    public object? Payload { get; init; }
    public string? ResolvedSecretValue { get; init; }
    public bool DryRun { get; init; }
}

public sealed class IntegrationExecutionResult
{
    public bool IsSuccess { get; set; }
    public bool IsSimulated { get; set; }
    public bool IsUncertainOutcome { get; set; }
    public IntegrationFailureCategory FailureCategory { get; set; }
    public string? ExternalTransactionId { get; set; }
    public string? ExternalDocumentNumber { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public Dictionary<string, string> Metadata { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class IntegrationDefinitionDto
{
    public int IntegrationDefinitionId { get; set; }
    public int OrganisationId { get; set; }
    public int IntegrationConnectionId { get; set; }
    public string IntegrationCode { get; set; } = "";
    public string IntegrationName { get; set; } = "";
    public string EntityType { get; set; } = "Employee";
    public IntegrationDirection Direction { get; set; } = IntegrationDirection.Outbound;
    public string TriggerType { get; set; } = "Scheduled";
    public string? ScheduleExpression { get; set; }
    public string ConflictResolutionPolicy { get; set; } = "FieldOwnershipManualReview";
    public bool ApprovalRequired { get; set; }
    public int BatchSize { get; set; } = 100;
    public bool IsActive { get; set; } = true;
}

public sealed class IntegrationExternalReferenceDto
{
    public int IntegrationExternalReferenceId { get; set; }
    public int? TenantId { get; set; }
    public int OrganisationId { get; set; }
    public int IntegrationConnectionId { get; set; }
    public string EntityType { get; set; } = "Employee";
    public string InternalEntityId { get; set; } = "";
    public string ExternalEntityId { get; set; } = "";
    public string ExternalEntityType { get; set; } = "PERNR";
    public string? ExternalSystemCode { get; set; }
    public string? ExternalCompanyCode { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public DateTime LastSynchronisedDateUtc { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}

public sealed class IntegrationMappingDto
{
    public int IntegrationMappingId { get; set; }
    public int OrganisationId { get; set; }
    public int IntegrationDefinitionId { get; set; }
    public string MappingName { get; set; } = "";
    public int MappingVersion { get; set; } = 1;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public bool IsPublished { get; set; }
    public List<IntegrationMappingFieldDto> Fields { get; set; } = [];
}

public sealed class IntegrationMappingFieldDto
{
    public int IntegrationMappingFieldId { get; set; }
    public string SourceField { get; set; } = "";
    public string TargetField { get; set; } = "";
    public string DataType { get; set; } = "string";
    public MappingTransformationType TransformationType { get; set; } = MappingTransformationType.Direct;
    public string? TransformationConfiguration { get; set; }
    public string? DefaultValue { get; set; }
    public bool IsRequired { get; set; }
    public bool IsSensitive { get; set; }
    public int Sequence { get; set; }
}

public sealed class IntegrationJobDto
{
    public int IntegrationJobId { get; set; }
    public int OrganisationId { get; set; }
    public int IntegrationDefinitionId { get; set; }
    public string ProviderCode { get; set; } = "";
    public string OperationType { get; set; } = "";
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString("N");
    public string IdempotencyKey { get; set; } = "";
    public string TriggerType { get; set; } = "Manual";
    public int RequestedByUserId { get; set; }
    public IntegrationJobStatus Status { get; set; } = IntegrationJobStatus.Queued;
    public int Priority { get; set; } = 5;
    public DateTime RequestedDateUtc { get; set; } = DateTime.UtcNow;
    public DateTime? StartedDateUtc { get; set; }
    public DateTime? CompletedDateUtc { get; set; }
    public int TotalRecords { get; set; }
    public int SuccessfulRecords { get; set; }
    public int FailedRecords { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; } = 3;
    public DateTime? NextRetryDateUtc { get; set; }
    public string? LeaseOwner { get; set; }
    public DateTime? LeaseExpiresAtUtc { get; set; }
    public string? ErrorSummary { get; set; }
    public List<IntegrationJobItemDto> Items { get; set; } = [];
}

public sealed class IntegrationJobItemDto
{
    public int IntegrationJobItemId { get; set; }
    public int IntegrationJobId { get; set; }
    public string InternalEntityId { get; set; } = "";
    public string? ExternalEntityId { get; set; }
    public string OperationType { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
    public IntegrationJobStatus Status { get; set; } = IntegrationJobStatus.Queued;
    public int AttemptCount { get; set; }
    public string? ExternalTransactionId { get; set; }
    public string? ExternalDocumentNumber { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? ProcessedDateUtc { get; set; }
}

public sealed class FinanceCostCentreDto
{
    public int CostCentreId { get; set; }
    public int OrganisationId { get; set; }
    public string CostCentreCode { get; set; } = "";
    public string CostCentreName { get; set; } = "";
    public string ExternalCostCentreCode { get; set; } = "";
    public string CompanyCode { get; set; } = "";
    public string ControllingArea { get; set; } = "";
    public int? ParentCostCentreId { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class JobCostCentreAllocationDto
{
    public int JobCostCentreAllocationId { get; set; }
    public int JobId { get; set; }
    public int CostCentreId { get; set; }
    public string CostCentreCode { get; set; } = "";
    public decimal AllocationPercentage { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PayrollGLMappingDto
{
    public int PayrollGLMappingId { get; set; }
    public int OrganisationId { get; set; }
    public int IntegrationConnectionId { get; set; }
    public string PayrollComponentCode { get; set; } = "";
    public string PayrollComponentName { get; set; } = "";
    public string PayrollComponentType { get; set; } = "Earning"; // Earning | Deduction | EmployerContribution | NetPayClearing
    public string CompanyCode { get; set; } = "";
    public string ChartOfAccounts { get; set; } = "";
    public string? DebitGLAccount { get; set; }
    public string? CreditGLAccount { get; set; }
    public bool CostCentreRequired { get; set; }
    public bool IsApprovedByFinance { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PayrollComponentAmountInput
{
    public string ComponentCode { get; set; } = "";
    public string ComponentName { get; set; } = "";
    public decimal Amount { get; set; }
    public string? CostCentreCode { get; set; }
    public string? ExternalPersonnelNumber { get; set; }
}

public sealed class PayrollJournalPreviewRequest
{
    public int PayrollRunId { get; set; }
    public int OrganisationId { get; set; }
    public int IntegrationConnectionId { get; set; }
    public bool IsPayrollFinalised { get; set; }
    public string CompanyCode { get; set; } = "";
    public int FiscalYear { get; set; }
    public int PostingPeriod { get; set; }
    public DateTime DocumentDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime PostingDate { get; set; } = DateTime.UtcNow.Date;
    public string CurrencyCode { get; set; } = "USD";
    public int CurrencyPrecision { get; set; } = 2;
    public string PostingPurpose { get; set; } = "RegularPayroll"; // RegularPayroll | Adjustment | Supplementary | Reversal
    public List<PayrollComponentAmountInput> Items { get; set; } = [];
}

public sealed class PayrollIntegrationBatchDto
{
    public int PayrollIntegrationBatchId { get; set; }
    public int PayrollRunId { get; set; }
    public int OrganisationId { get; set; }
    public int IntegrationConnectionId { get; set; }
    public string CompanyCode { get; set; } = "";
    public int FiscalYear { get; set; }
    public int PostingPeriod { get; set; }
    public DateTime DocumentDate { get; set; }
    public DateTime PostingDate { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public string PostingPurpose { get; set; } = "RegularPayroll";
    public string SnapshotHash { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public decimal Difference => TotalDebit - TotalCredit;
    public bool IsBalanced => TotalDebit == TotalCredit && TotalDebit > 0m;
    public PayrollIntegrationStatus PostingStatus { get; set; } = PayrollIntegrationStatus.PENDING_VALIDATION;
    public int PreparedByUserId { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedDateUtc { get; set; }
    public DateTime CreatedDateUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PostedDateUtc { get; set; }
    public bool IsSimulated { get; set; }
    public string? ExternalDocumentNumber { get; set; }
    public string? ExternalDocumentReference { get; set; }
    public List<string> ValidationErrors { get; set; } = [];
    public List<PayrollIntegrationBatchLineDto> Lines { get; set; } = [];
    public List<PayrollIntegrationDocumentDto> Documents { get; set; } = [];
}

public sealed class PayrollIntegrationBatchLineDto
{
    public int LineNumber { get; set; }
    public string PayrollComponentCode { get; set; } = "";
    public string GLAccount { get; set; } = "";
    public string? CostCentreCode { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public string? ExternalPersonnelNumber { get; set; }
    public string LineDescription { get; set; } = "";
}

public sealed class PayrollIntegrationDocumentDto
{
    public int DocumentId { get; set; }
    public int PayrollIntegrationBatchId { get; set; }
    public string CompanyCode { get; set; } = "";
    public int FiscalYear { get; set; }
    public string SapAccountingDocumentNumber { get; set; } = "";
    public string ExternalTransactionReference { get; set; } = "";
    public string DocumentType { get; set; } = "SA";
    public DateTime PostingDate { get; set; }
    public decimal DocumentAmount { get; set; }
    public string DocumentCurrency { get; set; } = "USD";
    public string? ReversalReference { get; set; }
    public string ConfirmationStatus { get; set; } = "Confirmed";
    public bool IsSimulated { get; set; }
}

public sealed class IntegrationReconciliationDto
{
    public int IntegrationReconciliationId { get; set; }
    public int OrganisationId { get; set; }
    public int? IntegrationJobId { get; set; }
    public int? PayrollIntegrationBatchId { get; set; }
    public int SourceRecordCount { get; set; }
    public int TargetRecordCount { get; set; }
    public decimal SourceTotal { get; set; }
    public decimal TargetTotal { get; set; }
    public decimal DifferenceAmount => SourceTotal - TargetTotal;
    public string CurrencyCode { get; set; } = "USD";
    public ReconciliationClassification Classification { get; set; }
    public DateTime ReconciliationDateUtc { get; set; } = DateTime.UtcNow;
    public int? ReviewedByUserId { get; set; }
    public string? Comments { get; set; }
}

public sealed class IntegrationConflictDto
{
    public int ConflictId { get; set; }
    public int OrganisationId { get; set; }
    public string EntityType { get; set; } = "";
    public string InternalEntityId { get; set; } = "";
    public string FieldName { get; set; } = "";
    public string? SourceValue { get; set; }
    public string? TargetValue { get; set; }
    public string FieldOwner { get; set; } = "DHR";
    public bool IsResolved { get; set; }
    public string? ResolutionDecision { get; set; }
    public DateTime DetectedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class IntegrationDeadLetterDto
{
    public int DeadLetterId { get; set; }
    public int OrganisationId { get; set; }
    public int IntegrationJobId { get; set; }
    public string IdempotencyKey { get; set; } = "";
    public IntegrationFailureCategory FailureCategory { get; set; }
    public string ErrorSummary { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsResolved { get; set; }
}

public sealed class IntegrationHealthSummaryDto
{
    public int ConfiguredIntegrations { get; set; }
    public int ActiveConnections { get; set; }
    public int HealthyConnections { get; set; }
    public int FailedConnections { get; set; }
    public int QueuedJobs { get; set; }
    public int RunningJobs { get; set; }
    public int SuccessfulJobs { get; set; }
    public int FailedJobs { get; set; }
    public int PendingFinancialPostings { get; set; }
    public int PostedPayrollBatches { get; set; }
    public int UnreconciledTransactions { get; set; }
    public int DeadLetterCount { get; set; }
}

public sealed record SapNumberMigrationCandidate(int JobId, int IndividualId, int OrganisationId, string? LegacySapNumber, bool IsActiveJob);

public sealed class SapNumberMigrationReport
{
    public int ValidMappingsCount { get; set; }
    public List<IntegrationExternalReferenceDto> ValidMappings { get; set; } = [];
    public List<string> DuplicateFlags { get; set; } = [];
    public List<string> MissingFlags { get; set; } = [];
    public List<string> AmbiguousFlags { get; set; } = [];
}
