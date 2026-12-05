using System.Collections.Concurrent;
using HRM.Integrations.Contracts;

namespace HRM.Integrations.Infrastructure;

/// <summary>
/// Thread-safe durable queue manager supporting priority ordering, worker leasing,
/// idempotent enqueueing, exponential backoff with jitter, and dead-lettering.
/// </summary>
public sealed class DurableIntegrationQueueService : IIntegrationQueueService
{
    private readonly object _lock = new();
    private readonly ConcurrentDictionary<int, IntegrationJobDto> _jobs = new();
    private readonly ConcurrentDictionary<string, int> _idempotencyIndex = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<int, IntegrationDeadLetterDto> _deadLetters = new();
    private int _nextJobId = 1;
    private int _nextDeadLetterId = 1;

    public Task<IntegrationJobDto> EnqueueAsync(IntegrationJobDto job, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(job);
        lock (_lock)
        {
            if (!string.IsNullOrWhiteSpace(job.IdempotencyKey) &&
                _idempotencyIndex.TryGetValue($"{job.OrganisationId}:{job.IdempotencyKey}", out var existingId) &&
                _jobs.TryGetValue(existingId, out var existing))
            {
                return Task.FromResult(existing);
            }

            job.IntegrationJobId = _nextJobId++;
            job.Status = IntegrationJobStatus.Queued;
            job.RequestedDateUtc = DateTime.UtcNow;
            if (string.IsNullOrWhiteSpace(job.CorrelationId))
                job.CorrelationId = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(job.IdempotencyKey))
                job.IdempotencyKey = $"job-{job.OrganisationId}-{job.IntegrationJobId}";

            _jobs[job.IntegrationJobId] = job;
            _idempotencyIndex[$"{job.OrganisationId}:{job.IdempotencyKey}"] = job.IntegrationJobId;
            return Task.FromResult(job);
        }
    }

    public Task<IntegrationJobDto?> TryLeaseNextAsync(string workerId, TimeSpan leaseDuration, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var now = DateTime.UtcNow;
            var candidate = _jobs.Values
                .Where(j =>
                    (j.Status == IntegrationJobStatus.Queued && (!j.NextRetryDateUtc.HasValue || j.NextRetryDateUtc.Value <= now)) ||
                    (j.Status == IntegrationJobStatus.Processing && j.LeaseExpiresAtUtc.HasValue && j.LeaseExpiresAtUtc.Value <= now))
                .OrderBy(j => j.Priority)
                .ThenBy(j => j.RequestedDateUtc)
                .FirstOrDefault();

            if (candidate is null) return Task.FromResult<IntegrationJobDto?>(null);

            candidate.Status = IntegrationJobStatus.Processing;
            candidate.StartedDateUtc ??= now;
            candidate.LeaseOwner = workerId;
            candidate.LeaseExpiresAtUtc = now.Add(leaseDuration);
            return Task.FromResult<IntegrationJobDto?>(candidate);
        }
    }

    public Task CompleteJobAsync(int jobId, IntegrationJobStatus status, int succeeded, int failed, string? errorSummary, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_jobs.TryGetValue(jobId, out var job))
            {
                job.Status = status;
                job.SuccessfulRecords = succeeded;
                job.FailedRecords = failed;
                job.ErrorSummary = errorSummary;
                job.CompletedDateUtc = DateTime.UtcNow;
                job.LeaseOwner = null;
                job.LeaseExpiresAtUtc = null;
            }
        }
        return Task.CompletedTask;
    }

    public Task ScheduleRetryOrDeadLetterAsync(int jobId, IntegrationFailureCategory category, string errorMessage, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (!_jobs.TryGetValue(jobId, out var job)) return Task.CompletedTask;

            // Never blindly retry uncertain financial outcomes or permanent business/mapping errors.
            if (category == IntegrationFailureCategory.UncertainOutcome)
            {
                job.Status = IntegrationJobStatus.AwaitingVerification;
                job.ErrorSummary = errorMessage;
                job.LeaseOwner = null;
                job.LeaseExpiresAtUtc = null;
                return Task.CompletedTask;
            }

            var isTransient = category is IntegrationFailureCategory.Connection or IntegrationFailureCategory.RateLimit;
            if (!isTransient || job.RetryCount >= job.MaxRetries)
            {
                job.Status = IntegrationJobStatus.DeadLettered;
                job.ErrorSummary = errorMessage;
                job.CompletedDateUtc = DateTime.UtcNow;
                job.LeaseOwner = null;
                job.LeaseExpiresAtUtc = null;

                var dlId = _nextDeadLetterId++;
                _deadLetters[dlId] = new IntegrationDeadLetterDto
                {
                    DeadLetterId = dlId,
                    OrganisationId = job.OrganisationId,
                    IntegrationJobId = job.IntegrationJobId,
                    IdempotencyKey = job.IdempotencyKey,
                    FailureCategory = category,
                    ErrorSummary = errorMessage,
                    CreatedAtUtc = DateTime.UtcNow
                };
                return Task.CompletedTask;
            }

            job.RetryCount++;
            var baseDelaySeconds = Math.Pow(2, job.RetryCount) * 5;
            var jitterSeconds = Random.Shared.Next(1, 5);
            job.Status = IntegrationJobStatus.Queued;
            job.NextRetryDateUtc = DateTime.UtcNow.AddSeconds(baseDelaySeconds + jitterSeconds);
            job.ErrorSummary = errorMessage;
            job.LeaseOwner = null;
            job.LeaseExpiresAtUtc = null;
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<IntegrationJobDto>> ListJobsAsync(int organisationId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<IntegrationJobDto> list = _jobs.Values
            .Where(j => j.OrganisationId == organisationId)
            .OrderByDescending(j => j.RequestedDateUtc)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<IntegrationJobDto?> GetJobAsync(int organisationId, int jobId, CancellationToken cancellationToken = default)
    {
        if (_jobs.TryGetValue(jobId, out var job) && job.OrganisationId == organisationId)
            return Task.FromResult<IntegrationJobDto?>(job);
        return Task.FromResult<IntegrationJobDto?>(null);
    }

    public Task<bool> CancelJobAsync(int organisationId, int jobId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_jobs.TryGetValue(jobId, out var job) &&
                job.OrganisationId == organisationId &&
                job.Status is IntegrationJobStatus.Queued or IntegrationJobStatus.AwaitingVerification)
            {
                job.Status = IntegrationJobStatus.Cancelled;
                job.CompletedDateUtc = DateTime.UtcNow;
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }
    }

    public Task<IReadOnlyList<IntegrationDeadLetterDto>> ListDeadLettersAsync(int organisationId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<IntegrationDeadLetterDto> list = _deadLetters.Values
            .Where(d => d.OrganisationId == organisationId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .ToList();
        return Task.FromResult(list);
    }
}
