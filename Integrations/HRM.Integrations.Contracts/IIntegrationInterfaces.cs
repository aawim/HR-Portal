namespace HRM.Integrations.Contracts;

public interface IIntegrationProvider
{
    string ProviderCode { get; }
    IntegrationProviderDescriptor Descriptor { get; }

    Task<IntegrationConnectionResult> TestConnectionAsync(
        IntegrationConnectionContext context,
        CancellationToken cancellationToken = default);

    Task<IntegrationExecutionResult> ExecuteAsync(
        IntegrationExecutionContext context,
        CancellationToken cancellationToken = default);
}

public interface IEmployeeMasterDataConnector
{
    Task<IntegrationExecutionResult> SynchroniseEmployeesAsync(IntegrationExecutionContext context, CancellationToken cancellationToken = default);
}

public interface IOrganisationStructureConnector
{
    Task<IntegrationExecutionResult> SynchroniseOrganisationStructureAsync(IntegrationExecutionContext context, CancellationToken cancellationToken = default);
}

public interface ICostCentreConnector
{
    Task<IReadOnlyList<FinanceCostCentreDto>> FetchCostCentresAsync(IntegrationConnectionContext context, CancellationToken cancellationToken = default);
}

public interface IGeneralLedgerConnector
{
    Task<IntegrationExecutionResult> ValidateGlAccountsAsync(IntegrationExecutionContext context, CancellationToken cancellationToken = default);
}

public interface IPayrollPostingConnector
{
    Task<IntegrationExecutionResult> PostJournalBatchAsync(IntegrationConnectionContext connectionContext, PayrollIntegrationBatchDto batch, CancellationToken cancellationToken = default);
    Task<IntegrationExecutionResult> VerifyDocumentByReferenceAsync(IntegrationConnectionContext connectionContext, string externalReference, CancellationToken cancellationToken = default);
}

public interface IAttendanceConnector
{
    Task<IntegrationExecutionResult> ExportApprovedAttendanceAsync(IntegrationExecutionContext context, CancellationToken cancellationToken = default);
}

public interface IAssetConnector
{
    Task<IntegrationExecutionResult> SynchroniseAssetCustodyAsync(IntegrationExecutionContext context, CancellationToken cancellationToken = default);
}

public interface IBudgetConnector
{
    Task<IntegrationExecutionResult> ImportBudgetSnapshotAsync(IntegrationExecutionContext context, CancellationToken cancellationToken = default);
}

public interface IPaymentStatusConnector
{
    Task<IntegrationExecutionResult> CheckPaymentSettlementStatusAsync(IntegrationExecutionContext context, CancellationToken cancellationToken = default);
}

public interface IReconciliationConnector
{
    Task<IntegrationReconciliationDto> ReconcileBatchAsync(IntegrationConnectionContext connectionContext, PayrollIntegrationBatchDto batch, CancellationToken cancellationToken = default);
}

public interface IIntegrationProviderResolver
{
    IReadOnlyList<IntegrationProviderDescriptor> ListProviders();
    IIntegrationProvider? Resolve(string providerCode);
}

public interface IIntegrationMappingService
{
    Dictionary<string, object?> ApplyMapping(IntegrationMappingDto mapping, IReadOnlyDictionary<string, object?> sourceRecord, out List<string> errors);
}

public interface IIntegrationSecretService
{
    Task<string> StoreSecretAsync(int organisationId, string secretKey, string plainTextSecret, CancellationToken cancellationToken = default);
    Task<string?> ResolveSecretAsync(int organisationId, string secretReference, CancellationToken cancellationToken = default);
    string RedactSensitiveText(string input);
}

public interface IEndpointSecurityValidator
{
    bool ValidateEndpoint(string url, IntegrationEnvironmentType environmentType, out string? errorMessage);
}

public interface IIntegrationAuditService
{
    Task RecordAsync(int organisationId, int? actorUserId, string actionCode, string targetEntity, string details, CancellationToken cancellationToken = default);
}

public interface IIntegrationQueueService
{
    Task<IntegrationJobDto> EnqueueAsync(IntegrationJobDto job, CancellationToken cancellationToken = default);
    Task<IntegrationJobDto?> TryLeaseNextAsync(string workerId, TimeSpan leaseDuration, CancellationToken cancellationToken = default);
    Task CompleteJobAsync(int jobId, IntegrationJobStatus status, int succeeded, int failed, string? errorSummary, CancellationToken cancellationToken = default);
    Task ScheduleRetryOrDeadLetterAsync(int jobId, IntegrationFailureCategory category, string errorMessage, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IntegrationJobDto>> ListJobsAsync(int organisationId, CancellationToken cancellationToken = default);
    Task<IntegrationJobDto?> GetJobAsync(int organisationId, int jobId, CancellationToken cancellationToken = default);
    Task<bool> CancelJobAsync(int organisationId, int jobId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IntegrationDeadLetterDto>> ListDeadLettersAsync(int organisationId, CancellationToken cancellationToken = default);
}

public interface IPayrollIntegrationOrchestrator
{
    Task<PayrollIntegrationBatchDto> PreviewJournalAsync(PayrollJournalPreviewRequest request, int actorUserId, CancellationToken cancellationToken = default);
    Task<PayrollIntegrationBatchDto> PrepareBatchAsync(PayrollJournalPreviewRequest request, int actorUserId, CancellationToken cancellationToken = default);
    Task<PayrollIntegrationBatchDto> ApproveBatchAsync(int organisationId, int batchId, int approverUserId, CancellationToken cancellationToken = default);
    Task<PayrollIntegrationBatchDto> SubmitBatchAsync(int organisationId, int batchId, int actorUserId, CancellationToken cancellationToken = default);
    Task<PayrollIntegrationBatchDto> VerifyBatchAsync(int organisationId, int batchId, int actorUserId, CancellationToken cancellationToken = default);
    Task<IntegrationReconciliationDto> ReconcileBatchAsync(int organisationId, int batchId, int actorUserId, CancellationToken cancellationToken = default);
    Task<PayrollIntegrationBatchDto> RequestReversalAsync(int organisationId, int batchId, string reason, int actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayrollIntegrationBatchDto>> ListBatchesAsync(int organisationId, CancellationToken cancellationToken = default);
}
