using HRM.WorkManagement.Application;
using HRM.WorkManagement.Contracts.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace HRM.WorkManagement.Infrastructure;

public static class WorkManagementServiceCollectionExtensions
{
    public static IServiceCollection AddPeopleAxisWorkManagement(this IServiceCollection services)
    {
        services.AddSingleton<IWorkManagementService, WorkManagementService>();
        return services;
    }
}
