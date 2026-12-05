using HRM.Integrations.Contracts;

namespace HRM.Integrations.Core;

public sealed class IntegrationProviderResolver : IIntegrationProviderResolver
{
    private readonly Dictionary<string, IIntegrationProvider> _providers;

    public IntegrationProviderResolver(IEnumerable<IIntegrationProvider> providers)
    {
        _providers = providers.ToDictionary(p => p.ProviderCode, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<IntegrationProviderDescriptor> ListProviders()
        => _providers.Values.Select(p => p.Descriptor).OrderBy(d => d.ProviderName).ToList();

    public IIntegrationProvider? Resolve(string providerCode)
        => string.IsNullOrWhiteSpace(providerCode) ? null : _providers.GetValueOrDefault(providerCode.Trim());
}
