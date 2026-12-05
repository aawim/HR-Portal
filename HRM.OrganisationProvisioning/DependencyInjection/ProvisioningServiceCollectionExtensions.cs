using HRM.OrganisationProvisioning.Contracts.Interfaces;
using HRM.OrganisationProvisioning.Provisioning;
using HRM.OrganisationProvisioning.ProvisioningHandlers;
using Microsoft.Extensions.DependencyInjection;

namespace HRM.OrganisationProvisioning.DependencyInjection;

public static class ProvisioningServiceCollectionExtensions
{
    public static IServiceCollection AddPeopleAxisOrganisationProvisioning(this IServiceCollection services)
    {
        services.AddSingleton<ProvisioningDataStore>();
        services.AddSingleton<IProvisioningHandler, WorkTemplateProvisioningHandler>();
        services.AddSingleton<IProvisioningHandler, DutyTemplateProvisioningHandler>();
        services.AddSingleton<IProvisioningHandler, RotationTemplateProvisioningHandler>();
        services.AddSingleton<IProvisioningHandler, AttendancePolicyProvisioningHandler>();
        services.AddSingleton<IProvisioningHandler, WorkflowTemplateProvisioningHandler>();
        services.AddSingleton<IProvisioningHandler, PayrollConfigurationProvisioningHandler>();
        services.AddSingleton<IProvisioningHandler, LeaveConfigurationProvisioningHandler>();
        services.AddSingleton<IProvisioningHandler, RoleTemplateProvisioningHandler>();
        services.AddSingleton<IOrganisationProvisioningService, OrganisationProvisioningService>();
        return services;
    }
}
