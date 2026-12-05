using HRM.IdentityAccess.Authorization;
using HRM.IdentityAccess.Contracts.Interfaces;
using HRM.IdentityAccess.Delegation;
using Microsoft.Extensions.DependencyInjection;

namespace HRM.IdentityAccess.DependencyInjection;

public static class IdentityAccessServiceCollectionExtensions
{
    public static IServiceCollection AddPeopleAxisIdentityAccess(this IServiceCollection services)
    {
        services.AddSingleton<IamDataStore>();
        services.AddSingleton<IPermissionEvaluator, EnterprisePermissionEvaluator>();
        services.AddSingleton<IIamAdministrationService, IamAdministrationService>();
        return services;
    }
}
