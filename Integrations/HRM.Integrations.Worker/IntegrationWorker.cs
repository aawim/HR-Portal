using HRM.Integrations.Contracts;

public sealed class IntegrationWorker : BackgroundService
{
    private readonly IIntegrationQueueService _queue;
    private readonly IIntegrationProviderResolver _resolver;
    private readonly ILogger<IntegrationWorker> _logger;
    private readonly string _workerId = $"int-worker-{Environment.MachineName}-{Guid.NewGuid():N}"[..32];

    public IntegrationWorker(
        IIntegrationQueueService queue,
        IIntegrationProviderResolver resolver,
        ILogger<IntegrationWorker> logger)
    {
        _queue = queue;
        _resolver = resolver;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("PeopleAxis/DHR Enterprise Integration Worker '{WorkerId}' started.", _workerId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var job = await _queue.TryLeaseNextAsync(_workerId, TimeSpan.FromMinutes(2), stoppingToken);
                if (job is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    continue;
                }

                var provider = _resolver.Resolve(job.ProviderCode);
                if (provider is null)
                {
                    await _queue.ScheduleRetryOrDeadLetterAsync(job.IntegrationJobId, IntegrationFailureCategory.Permanent, $"Provider '{job.ProviderCode}' not registered.", stoppingToken);
                    continue;
                }

                _logger.LogInformation("Processing integration job #{JobId} ({ProviderCode}/{Operation}) for Org #{OrgId}",
                    job.IntegrationJobId, job.ProviderCode, job.OperationType, job.OrganisationId);

                await _queue.CompleteJobAsync(job.IntegrationJobId, IntegrationJobStatus.Succeeded, job.TotalRecords, 0, null, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in Integration Worker loop.");
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }
    }
}
