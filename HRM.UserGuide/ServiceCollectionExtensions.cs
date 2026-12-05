using HRM.UserGuide.Data;
using Microsoft.Extensions.DependencyInjection;

namespace HRM.UserGuide;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddHrmUserGuide(this IServiceCollection services)
    {
        services.AddSingleton<IUserGuideCatalog, UserGuideCatalog>();
        return services;
    }
}
