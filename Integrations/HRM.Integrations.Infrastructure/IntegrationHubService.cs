using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HRM.Integrations.Contracts;

namespace HRM.Integrations.Infrastructure;

/// <summary>
/// Central organisation-isolated Integration Hub service managing connections, definitions,
/// GL mappings, cost centres, immutable payroll financial posting batches, reconciliation,
/// conflicts, and audit logs.
/// </summary>
public sealed class IntegrationHubService : IPayrollIntegrationOrchestrator, IIntegrationAuditService
{
    private readonly IIntegrationProviderResolver _providerResolver;
    private readonly IEndpointSecurityValidator _endpointValidator;
    private readonly IIntegrationSecretService _secretService;
    private readonly IIntegrationQueueService _queueService;

    private readonly ConcurrentDictionary<int, IntegrationConnectionDto> _connections = new();
    private readonly ConcurrentDictionary<int, IntegrationDefinitionDto> _definitions = new();
    private readonly ConcurrentDictionary<int, IntegrationMappingDto> _mappings = new();
    private readonly ConcurrentDictionary<int, FinanceCostCentreDto> _costCentres = new();
    private readonly ConcurrentDictionary<int, PayrollGLMappingDto> _glMappings = new();
    private readonly ConcurrentDictionary<int, PayrollIntegrationBatchDto> _batches = new();
    private readonly ConcurrentDictionary<string, int> _batchIdempotencyIndex = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<int, IntegrationReconciliationDto> _reconciliations = new();
    private readonly ConcurrentDictionary<int, IntegrationConflictDto> _conflicts = new();
    private readonly ConcurrentBag<(DateTime OccurredAtUtc, int OrganisationId, int? ActorUserId, string ActionCode, string TargetEntity, string Details)> _auditLogs = new();

    private int _nextConnectionId = 1;
    private int _nextDefinitionId = 1;
    private int _nextMappingId = 1;
    private int _nextCostCentreId = 1;
    private int _nextGlMappingId = 1;
    private int _nextBatchId = 1;
    private int _nextReconciliationId = 1;

    public IntegrationHubService(
        IIntegrationProviderResolver providerResolver,
        IEndpointSecurityValidator endpointValidator,
        IIntegrationSecretService secretService,
        IIntegrationQueueService queueService)
    {
        _providerResolver = providerResolver;
        _endpointValidator = endpointValidator;
        _secretService = secretService;
        _queueService = queueService;
    }

    public Task RecordAsync(int organisationId, int? actorUserId, string actionCode, string targetEntity, string details, CancellationToken cancellationToken = default)
    {
        var safeDetails = _secretService.RedactSensitiveText(details);
        _auditLogs.Add((DateTime.UtcNow, organisationId, actorUserId, actionCode, targetEntity, safeDetails));
        return Task.CompletedTask;
    }

    public IReadOnlyList<(DateTime OccurredAtUtc, int OrganisationId, int? ActorUserId, string ActionCode, string TargetEntity, string Details)> ListAuditLogs(int organisationId)
        => _auditLogs.Where(a => a.OrganisationId == organisationId).OrderByDescending(a => a.OccurredAtUtc).ToList();

    // -------------------------------------------------------------------------
    // Connections (strictly organisation-scoped)
    // -------------------------------------------------------------------------
    public async Task<IntegrationConnectionDto> SaveConnectionAsync(
        int organisationId,
        IntegrationConnectionDto dto,
        string? plainTextSecret,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (organisationId <= 0) throw new ArgumentOutOfRangeException(nameof(organisationId));
        ArgumentNullException.ThrowIfNull(dto);

        if (!dto.UseSimulator && !_endpointValidator.ValidateEndpoint(dto.BaseUrl, dto.EnvironmentType, out var urlError))
        {
            throw new InvalidOperationException(urlError);
        }

        // Prevent accidental production credentials in non-production environments
        if (dto.EnvironmentType != IntegrationEnvironmentType.Production &&
            !string.IsNullOrWhiteSpace(dto.SecretReference) &&
            dto.SecretReference.Contains("prod", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Production secret references cannot be bound to non-production integration connections.");
        }

        dto.OrganisationId = organisationId;
        if (dto.IntegrationConnectionId <= 0)
        {
            dto.IntegrationConnectionId = Interlocked.Increment(ref _nextConnectionId);
        }
        else if (_connections.TryGetValue(dto.IntegrationConnectionId, out var existing) && existing.OrganisationId != organisationId)
        {
            throw new UnauthorizedAccessException("Cannot modify an integration connection belonging to another organisation.");
        }

        if (!string.IsNullOrWhiteSpace(plainTextSecret))
        {
            dto.SecretReference = await _secretService.StoreSecretAsync(
                organisationId,
                $"conn-{dto.IntegrationConnectionId}-{dto.EnvironmentType.ToString().ToLowerInvariant()}",
                plainTextSecret,
                cancellationToken);
        }

        _connections[dto.IntegrationConnectionId] = dto;
        await RecordAsync(organisationId, actorUserId, "INTEGRATION_CONNECTION_SAVED", $"Connection:{dto.IntegrationConnectionId}",
            $"Saved {dto.ProviderCode} connection '{dto.ConnectionName}' ({dto.EnvironmentType}).", cancellationToken);
        return dto;
    }

    public IReadOnlyList<IntegrationConnectionDto> ListConnections(int organisationId)
        => _connections.Values.Where(c => c.OrganisationId == organisationId).OrderBy(c => c.ConnectionName).ToList();

    public IntegrationConnectionDto? GetConnection(int organisationId, int connectionId)
        => _connections.TryGetValue(connectionId, out var c) && c.OrganisationId == organisationId ? c : null;

    public async Task<IntegrationConnectionResult> TestConnectionAsync(int organisationId, int connectionId, int actorUserId, CancellationToken cancellationToken = default)
    {
        var conn = GetConnection(organisationId, connectionId)
            ?? throw new KeyNotFoundException("Integration connection not found for this organisation.");

        var provider = _providerResolver.Resolve(conn.ProviderCode)
            ?? throw new InvalidOperationException($"Provider '{conn.ProviderCode}' is not registered.");

        var resolvedSecret = await _secretService.ResolveSecretAsync(organisationId, conn.SecretReference, cancellationToken);
        var result = await provider.TestConnectionAsync(new IntegrationConnectionContext
        {
            Connection = conn,
            ReadOnlyTest = true,
            ResolvedSecretValue = resolvedSecret
        }, cancellationToken);

        conn.LastConnectionTestDateUtc = DateTime.UtcNow;
        if (result.IsSuccess)
        {
            conn.IsVerified = true;
            conn.LastSuccessfulConnectionDateUtc = conn.LastConnectionTestDateUtc;
        }

        await RecordAsync(organisationId, actorUserId, "INTEGRATION_CONNECTION_TESTED", $"Connection:{connectionId}",
            $"Read-only test result: {result.Status} ({result.Message})", cancellationToken);
        return result;
    }

    // -------------------------------------------------------------------------
    // Definitions, Mappings, Cost Centres & GL Account Mappings
    // -------------------------------------------------------------------------
    public IntegrationDefinitionDto SaveDefinition(int organisationId, IntegrationDefinitionDto dto)
    {
        dto.OrganisationId = organisationId;
        if (dto.IntegrationDefinitionId <= 0) dto.IntegrationDefinitionId = Interlocked.Increment(ref _nextDefinitionId);
        _definitions[dto.IntegrationDefinitionId] = dto;
        return dto;
    }

    public IReadOnlyList<IntegrationDefinitionDto> ListDefinitions(int organisationId)
        => _definitions.Values.Where(d => d.OrganisationId == organisationId).OrderBy(d => d.IntegrationName).ToList();

    public IntegrationMappingDto SaveMapping(int organisationId, IntegrationMappingDto dto)
    {
        dto.OrganisationId = organisationId;
        if (dto.IntegrationMappingId <= 0) dto.IntegrationMappingId = Interlocked.Increment(ref _nextMappingId);
        _mappings[dto.IntegrationMappingId] = dto;
        return dto;
    }

    public IReadOnlyList<IntegrationMappingDto> ListMappings(int organisationId)
        => _mappings.Values.Where(m => m.OrganisationId == organisationId).OrderByDescending(m => m.MappingVersion).ToList();

    public FinanceCostCentreDto SaveCostCentre(int organisationId, FinanceCostCentreDto dto)
    {
        dto.OrganisationId = organisationId;
        if (dto.CostCentreId <= 0) dto.CostCentreId = Interlocked.Increment(ref _nextCostCentreId);
        _costCentres[dto.CostCentreId] = dto;
        return dto;
    }

    public IReadOnlyList<FinanceCostCentreDto> ListCostCentres(int organisationId)
        => _costCentres.Values.Where(c => c.OrganisationId == organisationId).OrderBy(c => c.CostCentreCode).ToList();

    public PayrollGLMappingDto SaveGlMapping(int organisationId, PayrollGLMappingDto dto)
    {
        dto.OrganisationId = organisationId;
        if (dto.PayrollGLMappingId <= 0) dto.PayrollGLMappingId = Interlocked.Increment(ref _nextGlMappingId);
        _glMappings[dto.PayrollGLMappingId] = dto;
        return dto;
    }

    public IReadOnlyList<PayrollGLMappingDto> ListGlMappings(int organisationId, int? connectionId = null)
        => _glMappings.Values
            .Where(g => g.OrganisationId == organisationId && (!connectionId.HasValue || g.IntegrationConnectionId == connectionId.Value))
            .OrderBy(g => g.PayrollComponentCode)
            .ToList();

    // -------------------------------------------------------------------------
    // Payroll Financial Posting Orchestrator
    // -------------------------------------------------------------------------
    public Task<PayrollIntegrationBatchDto> PreviewJournalAsync(PayrollJournalPreviewRequest request, int actorUserId, CancellationToken cancellationToken = default)
    {
        var batch = BuildJournalBatch(request, actorUserId, assignId: false);
        return Task.FromResult(batch);
    }

    public async Task<PayrollIntegrationBatchDto> PrepareBatchAsync(PayrollJournalPreviewRequest request, int actorUserId, CancellationToken cancellationToken = default)
    {
        if (!request.IsPayrollFinalised)
        {
            throw new InvalidOperationException("Only approved and finalised payroll runs may be prepared for SAP financial posting.");
        }

        var batch = BuildJournalBatch(request, actorUserId, assignId: true);
        if (batch.ValidationErrors.Count > 0 || !batch.IsBalanced)
        {
            batch.PostingStatus = PayrollIntegrationStatus.VALIDATION_FAILED;
            _batches[batch.PayrollIntegrationBatchId] = batch;
            return batch;
        }

        // Deterministic idempotency check prevents duplicate batches for the same approved snapshot.
        if (_batchIdempotencyIndex.TryGetValue(batch.IdempotencyKey, out var existingBatchId) &&
            _batches.TryGetValue(existingBatchId, out var existingBatch))
        {
            return existingBatch;
        }

        batch.PostingStatus = PayrollIntegrationStatus.READY_FOR_APPROVAL;
        _batches[batch.PayrollIntegrationBatchId] = batch;
        _batchIdempotencyIndex[batch.IdempotencyKey] = batch.PayrollIntegrationBatchId;

        await RecordAsync(request.OrganisationId, actorUserId, "PAYROLL_BATCH_PREPARED", $"PayrollBatch:{batch.PayrollIntegrationBatchId}",
            $"Prepared balanced journal ({batch.CurrencyCode} {batch.TotalDebit:N2}) for PayrollRun #{request.PayrollRunId}.", cancellationToken);
        return batch;
    }

    public async Task<PayrollIntegrationBatchDto> ApproveBatchAsync(int organisationId, int batchId, int approverUserId, CancellationToken cancellationToken = default)
    {
        var batch = RequireBatch(organisationId, batchId);

        if (batch.PostingStatus != PayrollIntegrationStatus.READY_FOR_APPROVAL)
            throw new InvalidOperationException($"Batch #{batchId} is in status {batch.PostingStatus} and cannot be approved.");

        // Enforce separation of duties: preparer cannot approve their own financial posting.
        if (batch.PreparedByUserId == approverUserId)
            throw new UnauthorizedAccessException("Separation of duties violation: the user who prepared a payroll posting batch cannot approve the same batch.");

        if (!batch.IsBalanced || batch.ValidationErrors.Count > 0)
            throw new InvalidOperationException("Cannot approve an unbalanced or invalid payroll journal batch.");

        batch.ApprovedByUserId = approverUserId;
        batch.ApprovedDateUtc = DateTime.UtcNow;
        batch.PostingStatus = PayrollIntegrationStatus.APPROVED;

        await RecordAsync(organisationId, approverUserId, "PAYROLL_BATCH_APPROVED", $"PayrollBatch:{batchId}",
            $"Approved payroll financial posting batch #{batchId} ({batch.CurrencyCode} {batch.TotalDebit:N2}).", cancellationToken);
        return batch;
    }

    public async Task<PayrollIntegrationBatchDto> SubmitBatchAsync(int organisationId, int batchId, int actorUserId, CancellationToken cancellationToken = default)
    {
        var batch = RequireBatch(organisationId, batchId);

        // Idempotent replay protection: never re-post an already posted or confirmed batch.
        if (batch.PostingStatus is PayrollIntegrationStatus.POSTED or PayrollIntegrationStatus.RECONCILED)
            return batch;

        if (batch.PostingStatus != PayrollIntegrationStatus.APPROVED || !batch.ApprovedByUserId.HasValue)
            throw new InvalidOperationException("Payroll batch must be validated and approved by finance before submission to SAP.");

        var conn = GetConnection(organisationId, batch.IntegrationConnectionId)
            ?? throw new KeyNotFoundException("Integration connection not found for this organisation.");

        var provider = _providerResolver.Resolve(conn.ProviderCode)
            ?? throw new InvalidOperationException($"Provider '{conn.ProviderCode}' is not registered.");

        if (provider is not IPayrollPostingConnector postingConnector)
            throw new InvalidOperationException($"Provider '{conn.ProviderCode}' does not support payroll financial posting.");

        var secret = await _secretService.ResolveSecretAsync(organisationId, conn.SecretReference, cancellationToken);
        batch.PostingStatus = PayrollIntegrationStatus.PROCESSING;

        var result = await postingConnector.PostJournalBatchAsync(
            new IntegrationConnectionContext { Connection = conn, ReadOnlyTest = false, ResolvedSecretValue = secret },
            batch,
            cancellationToken);

        batch.IsSimulated = result.IsSimulated;
        if (result.IsUncertainOutcome)
        {
            // Lost response: mark as AWAITING_CONFIRMATION — never blindly retry financial postings.
            batch.PostingStatus = PayrollIntegrationStatus.AWAITING_CONFIRMATION;
            batch.ExternalDocumentReference = batch.IdempotencyKey;
        }
        else if (result.IsSuccess)
        {
            batch.PostingStatus = PayrollIntegrationStatus.POSTED;
            batch.PostedDateUtc = DateTime.UtcNow;
            batch.ExternalDocumentNumber = result.ExternalDocumentNumber;
            batch.ExternalDocumentReference = result.ExternalTransactionId;
            batch.Documents.Add(new PayrollIntegrationDocumentDto
            {
                DocumentId = batch.Documents.Count + 1,
                PayrollIntegrationBatchId = batch.PayrollIntegrationBatchId,
                CompanyCode = batch.CompanyCode,
                FiscalYear = batch.FiscalYear,
                SapAccountingDocumentNumber = result.ExternalDocumentNumber ?? "",
                ExternalTransactionReference = result.ExternalTransactionId ?? batch.IdempotencyKey,
                PostingDate = batch.PostingDate,
                DocumentAmount = batch.TotalDebit,
                DocumentCurrency = batch.CurrencyCode,
                ConfirmationStatus = result.IsSimulated ? "SimulatedConfirmed" : "Confirmed",
                IsSimulated = result.IsSimulated
            });
        }
        else
        {
            batch.PostingStatus = PayrollIntegrationStatus.FAILED;
            batch.ValidationErrors.Add($"{result.ErrorCode}: {result.ErrorMessage}");
        }

        await RecordAsync(organisationId, actorUserId, "PAYROLL_BATCH_SUBMITTED", $"PayrollBatch:{batchId}",
            $"Status={batch.PostingStatus}, Doc={batch.ExternalDocumentNumber}, Simulated={batch.IsSimulated}.", cancellationToken);
        return batch;
    }

    public async Task<PayrollIntegrationBatchDto> VerifyBatchAsync(int organisationId, int batchId, int actorUserId, CancellationToken cancellationToken = default)
    {
        var batch = RequireBatch(organisationId, batchId);
        var conn = GetConnection(organisationId, batch.IntegrationConnectionId)
            ?? throw new KeyNotFoundException("Integration connection not found.");

        if (_providerResolver.Resolve(conn.ProviderCode) is not IPayrollPostingConnector postingConnector)
            throw new InvalidOperationException("Provider does not support posting verification.");

        var secret = await _secretService.ResolveSecretAsync(organisationId, conn.SecretReference, cancellationToken);
        var verifyResult = await postingConnector.VerifyDocumentByReferenceAsync(
            new IntegrationConnectionContext { Connection = conn, ReadOnlyTest = true, ResolvedSecretValue = secret },
            batch.IdempotencyKey,
            cancellationToken);

        if (verifyResult.IsSuccess && !string.IsNullOrWhiteSpace(verifyResult.ExternalDocumentNumber))
        {
            batch.PostingStatus = PayrollIntegrationStatus.POSTED;
            batch.ExternalDocumentNumber = verifyResult.ExternalDocumentNumber;
            batch.ExternalDocumentReference = verifyResult.ExternalTransactionId;
            batch.PostedDateUtc ??= DateTime.UtcNow;
            if (!batch.Documents.Any(d => d.SapAccountingDocumentNumber == verifyResult.ExternalDocumentNumber))
            {
                batch.Documents.Add(new PayrollIntegrationDocumentDto
                {
                    DocumentId = batch.Documents.Count + 1,
                    PayrollIntegrationBatchId = batch.PayrollIntegrationBatchId,
                    CompanyCode = batch.CompanyCode,
                    FiscalYear = batch.FiscalYear,
                    SapAccountingDocumentNumber = verifyResult.ExternalDocumentNumber,
                    ExternalTransactionReference = verifyResult.ExternalTransactionId ?? batch.IdempotencyKey,
                    PostingDate = batch.PostingDate,
                    DocumentAmount = batch.TotalDebit,
                    DocumentCurrency = batch.CurrencyCode,
                    ConfirmationStatus = "VerifiedAfterRecovery",
                    IsSimulated = verifyResult.IsSimulated
                });
            }
        }

        await RecordAsync(organisationId, actorUserId, "PAYROLL_BATCH_VERIFIED", $"PayrollBatch:{batchId}",
            $"Verification result: {batch.PostingStatus}, Doc={batch.ExternalDocumentNumber}.", cancellationToken);
        return batch;
    }

    public async Task<IntegrationReconciliationDto> ReconcileBatchAsync(int organisationId, int batchId, int actorUserId, CancellationToken cancellationToken = default)
    {
        var batch = RequireBatch(organisationId, batchId);
        var targetTotal = batch.Documents.Sum(d => d.DocumentAmount);
        var classification = batch.Documents.Count == 0
            ? ReconciliationClassification.MISSING_IN_TARGET
            : batch.TotalDebit == targetTotal
                ? ReconciliationClassification.MATCHED
                : ReconciliationClassification.AMOUNT_MISMATCH;

        var rec = new IntegrationReconciliationDto
        {
            IntegrationReconciliationId = Interlocked.Increment(ref _nextReconciliationId),
            OrganisationId = organisationId,
            PayrollIntegrationBatchId = batchId,
            SourceRecordCount = batch.Lines.Count,
            TargetRecordCount = batch.Documents.Count,
            SourceTotal = batch.TotalDebit,
            TargetTotal = targetTotal,
            CurrencyCode = batch.CurrencyCode,
            Classification = classification,
            ReviewedByUserId = actorUserId,
            Comments = classification == ReconciliationClassification.MATCHED
                ? "DHR payroll totals match SAP confirmed document totals."
                : $"Reconciliation exception: {classification}."
        };

        _reconciliations[rec.IntegrationReconciliationId] = rec;
        if (classification == ReconciliationClassification.MATCHED)
        {
            batch.PostingStatus = PayrollIntegrationStatus.RECONCILED;
        }
        else
        {
            batch.PostingStatus = PayrollIntegrationStatus.RECONCILIATION_REQUIRED;
        }

        await RecordAsync(organisationId, actorUserId, "PAYROLL_BATCH_RECONCILED", $"PayrollBatch:{batchId}",
            $"Classification={classification}, Diff={rec.DifferenceAmount:N2} {rec.CurrencyCode}.", cancellationToken);
        return rec;
    }

    public async Task<PayrollIntegrationBatchDto> RequestReversalAsync(int organisationId, int batchId, string reason, int actorUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reversal reason is required.", nameof(reason));
        var batch = RequireBatch(organisationId, batchId);

        if (batch.PostingStatus is not (PayrollIntegrationStatus.POSTED or PayrollIntegrationStatus.RECONCILED))
            throw new InvalidOperationException("Only posted or reconciled payroll batches can be reversed.");

        batch.PostingStatus = PayrollIntegrationStatus.REVERSED;
        foreach (var doc in batch.Documents)
        {
            doc.ReversalReference = $"REV-{doc.SapAccountingDocumentNumber}";
        }

        await RecordAsync(organisationId, actorUserId, "PAYROLL_BATCH_REVERSED", $"PayrollBatch:{batchId}",
            $"Reversal recorded. Reason: {reason}", cancellationToken);
        return batch;
    }

    public Task<IReadOnlyList<PayrollIntegrationBatchDto>> ListBatchesAsync(int organisationId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PayrollIntegrationBatchDto> list = _batches.Values
            .Where(b => b.OrganisationId == organisationId)
            .OrderByDescending(b => b.CreatedDateUtc)
            .ToList();
        return Task.FromResult(list);
    }

    public IReadOnlyList<IntegrationReconciliationDto> ListReconciliations(int organisationId)
        => _reconciliations.Values.Where(r => r.OrganisationId == organisationId).OrderByDescending(r => r.ReconciliationDateUtc).ToList();

    public IReadOnlyList<IntegrationConflictDto> ListConflicts(int organisationId)
        => _conflicts.Values.Where(c => c.OrganisationId == organisationId).OrderByDescending(c => c.DetectedAtUtc).ToList();

    public async Task<IntegrationHealthSummaryDto> GetHealthSummaryAsync(int organisationId, CancellationToken cancellationToken = default)
    {
        var conns = ListConnections(organisationId);
        var defs = ListDefinitions(organisationId);
        var jobs = await _queueService.ListJobsAsync(organisationId, cancellationToken);
        var deadLetters = await _queueService.ListDeadLettersAsync(organisationId, cancellationToken);
        var batches = await ListBatchesAsync(organisationId, cancellationToken);
        var recs = ListReconciliations(organisationId);

        return new IntegrationHealthSummaryDto
        {
            ConfiguredIntegrations = defs.Count,
            ActiveConnections = conns.Count(c => c.IsActive),
            HealthyConnections = conns.Count(c => c.IsActive && c.IsVerified),
            FailedConnections = conns.Count(c => c.IsActive && c.LastConnectionTestDateUtc.HasValue && !c.IsVerified),
            QueuedJobs = jobs.Count(j => j.Status == IntegrationJobStatus.Queued),
            RunningJobs = jobs.Count(j => j.Status == IntegrationJobStatus.Processing),
            SuccessfulJobs = jobs.Count(j => j.Status == IntegrationJobStatus.Succeeded),
            FailedJobs = jobs.Count(j => j.Status is IntegrationJobStatus.Failed or IntegrationJobStatus.DeadLettered),
            PendingFinancialPostings = batches.Count(b => b.PostingStatus is PayrollIntegrationStatus.READY_FOR_APPROVAL or PayrollIntegrationStatus.APPROVED or PayrollIntegrationStatus.AWAITING_CONFIRMATION),
            PostedPayrollBatches = batches.Count(b => b.PostingStatus is PayrollIntegrationStatus.POSTED or PayrollIntegrationStatus.RECONCILED),
            UnreconciledTransactions = recs.Count(r => r.Classification != ReconciliationClassification.MATCHED),
            DeadLetterCount = deadLetters.Count(d => !d.IsResolved)
        };
    }

    private PayrollIntegrationBatchDto BuildJournalBatch(PayrollJournalPreviewRequest request, int actorUserId, bool assignId)
    {
        var precision = Math.Clamp(request.CurrencyPrecision, 0, 4);
        var batch = new PayrollIntegrationBatchDto
        {
            PayrollIntegrationBatchId = assignId ? Interlocked.Increment(ref _nextBatchId) : 0,
            PayrollRunId = request.PayrollRunId,
            OrganisationId = request.OrganisationId,
            IntegrationConnectionId = request.IntegrationConnectionId,
            CompanyCode = request.CompanyCode.Trim(),
            FiscalYear = request.FiscalYear,
            PostingPeriod = request.PostingPeriod,
            DocumentDate = request.DocumentDate.Date,
            PostingDate = request.PostingDate.Date,
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            PostingPurpose = request.PostingPurpose,
            PreparedByUserId = actorUserId
        };

        if (!request.IsPayrollFinalised)
            batch.ValidationErrors.Add("Draft payroll runs cannot generate financial postings.");

        var glLookup = ListGlMappings(request.OrganisationId, request.IntegrationConnectionId)
            .Where(g => g.IsActive && g.EffectiveFrom.Date <= request.PostingDate.Date && (!g.EffectiveTo.HasValue || g.EffectiveTo.Value.Date >= request.PostingDate.Date))
            .ToDictionary(g => g.PayrollComponentCode, StringComparer.OrdinalIgnoreCase);

        var activeCostCentres = ListCostCentres(request.OrganisationId)
            .Where(c => c.IsActive && c.EffectiveFrom.Date <= request.PostingDate.Date && (!c.EffectiveTo.HasValue || c.EffectiveTo.Value.Date >= request.PostingDate.Date))
            .Select(c => c.CostCentreCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        int lineNo = 1;
        foreach (var item in request.Items)
        {
            var rounded = Math.Round(item.Amount, precision, MidpointRounding.AwayFromZero);
            if (rounded == 0m) continue;

            if (!glLookup.TryGetValue(item.ComponentCode, out var mapping))
            {
                batch.ValidationErrors.Add($"Missing active GL mapping for payroll component '{item.ComponentCode}'.");
                continue;
            }

            if (!mapping.IsApprovedByFinance)
            {
                batch.ValidationErrors.Add($"GL mapping for component '{item.ComponentCode}' has not been approved by finance.");
                continue;
            }

            if (mapping.CostCentreRequired)
            {
                if (string.IsNullOrWhiteSpace(item.CostCentreCode))
                {
                    batch.ValidationErrors.Add($"Cost centre is required for component '{item.ComponentCode}'.");
                    continue;
                }
                if (activeCostCentres.Count > 0 && !activeCostCentres.Contains(item.CostCentreCode.Trim()))
                {
                    batch.ValidationErrors.Add($"Cost centre '{item.CostCentreCode}' is inactive or expired on {request.PostingDate:yyyy-MM-dd}.");
                    continue;
                }
            }

            if (!string.IsNullOrWhiteSpace(mapping.DebitGLAccount))
            {
                batch.Lines.Add(new PayrollIntegrationBatchLineDto
                {
                    LineNumber = lineNo++,
                    PayrollComponentCode = item.ComponentCode,
                    GLAccount = mapping.DebitGLAccount.Trim(),
                    CostCentreCode = mapping.CostCentreRequired ? item.CostCentreCode?.Trim() : null,
                    DebitAmount = rounded,
                    CreditAmount = 0m,
                    CurrencyCode = batch.CurrencyCode,
                    ExternalPersonnelNumber = item.ExternalPersonnelNumber,
                    LineDescription = $"{item.ComponentName} ({request.PostingPurpose})"
                });
            }

            if (!string.IsNullOrWhiteSpace(mapping.CreditGLAccount))
            {
                batch.Lines.Add(new PayrollIntegrationBatchLineDto
                {
                    LineNumber = lineNo++,
                    PayrollComponentCode = item.ComponentCode,
                    GLAccount = mapping.CreditGLAccount.Trim(),
                    CostCentreCode = null,
                    DebitAmount = 0m,
                    CreditAmount = rounded,
                    CurrencyCode = batch.CurrencyCode,
                    ExternalPersonnelNumber = item.ExternalPersonnelNumber,
                    LineDescription = $"{item.ComponentName} Payable ({request.PostingPurpose})"
                });
            }
        }

        batch.TotalDebit = Math.Round(batch.Lines.Sum(l => l.DebitAmount), precision, MidpointRounding.AwayFromZero);
        batch.TotalCredit = Math.Round(batch.Lines.Sum(l => l.CreditAmount), precision, MidpointRounding.AwayFromZero);

        if (batch.TotalDebit != batch.TotalCredit)
        {
            batch.ValidationErrors.Add($"Journal does not balance: Debit {batch.TotalDebit:N2} != Credit {batch.TotalCredit:N2}.");
        }

        var canonicalJson = JsonSerializer.Serialize(new
        {
            batch.OrganisationId,
            batch.IntegrationConnectionId,
            batch.PayrollRunId,
            batch.CompanyCode,
            batch.FiscalYear,
            batch.PostingPeriod,
            batch.CurrencyCode,
            batch.PostingPurpose,
            batch.TotalDebit,
            batch.TotalCredit,
            Lines = batch.Lines.Select(l => new { l.GLAccount, l.CostCentreCode, l.DebitAmount, l.CreditAmount })
        });
        batch.SnapshotHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalJson))).ToLowerInvariant();
        batch.IdempotencyKey = $"ORG:{batch.OrganisationId}|CONN:{batch.IntegrationConnectionId}|RUN:{batch.PayrollRunId}|PURPOSE:{batch.PostingPurpose}|SNAP:{batch.SnapshotHash[..16]}";
        return batch;
    }

    private PayrollIntegrationBatchDto RequireBatch(int organisationId, int batchId)
    {
        if (_batches.TryGetValue(batchId, out var batch) && batch.OrganisationId == organisationId)
            return batch;
        throw new KeyNotFoundException($"Payroll integration batch #{batchId} not found for this organisation.");
    }
}
