using HRM.Integrations.Contracts;

namespace HRM.Integrations.Rest;

public sealed class GenericRestProvider : IIntegrationProvider
{
    public string ProviderCode => IntegrationProviderCodes.GenericRest;

    public IntegrationProviderDescriptor Descriptor => new(
        ProviderCode,
        "Generic Enterprise REST / OpenAPI",
        "HTTP",
        "Standards-based HTTPS JSON REST connector for external ERP, finance, and accounting systems.",
        [IntegrationCapabilities.EmployeeMasterData, IntegrationCapabilities.CostCentres, IntegrationCapabilities.PayrollPosting, IntegrationCapabilities.Attendance, IntegrationCapabilities.Budget]);

    public Task<IntegrationConnectionResult> TestConnectionAsync(IntegrationConnectionContext context, CancellationToken cancellationToken = default)
        => Task.FromResult(new IntegrationConnectionResult
        {
            IsSuccess = context.Connection.UseSimulator,
            IsSimulated = context.Connection.UseSimulator,
            Status = context.Connection.UseSimulator ? "Connected (Simulated)" : "EndpointNotConfigured",
            Message = context.Connection.UseSimulator
                ? "[SIMULATOR] Generic REST read-only health check succeeded."
                : "Configure a verified HTTPS endpoint and secret reference to test live connectivity.",
            DiscoveredCapabilities = Descriptor.SupportedCapabilities
        });

    public Task<IntegrationExecutionResult> ExecuteAsync(IntegrationExecutionContext context, CancellationToken cancellationToken = default)
        => Task.FromResult(new IntegrationExecutionResult
        {
            IsSuccess = context.Connection.UseSimulator,
            IsSimulated = context.Connection.UseSimulator,
            ExternalTransactionId = context.Connection.UseSimulator ? $"SIM-REST-{Guid.NewGuid():N}"[..20] : null,
            ErrorMessage = context.Connection.UseSimulator ? null : "Live REST endpoint credentials not configured."
        });
}
