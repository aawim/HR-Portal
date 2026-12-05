using HRM.Application.Contracts;
using HRM.Application.Contracts.Pages;
using HRM.Application.Transport;
using HRM.Services.Interfaces;
using HRM.UI.Authentication;

namespace HRM.UI.Services.Transport;

public static class ApiClientRegistration
{
    public static IServiceCollection AddHrmApiClients(this IServiceCollection services)
    {
        services.AddScoped<HRM.UI.Services.Payroll.PayrollOrganisationSelection>();
        services.AddScoped<HRM.UI.Services.Payroll.IPayrollAdjustmentApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(),
                provider.GetRequiredService<IHttpClientFactory>(),
                origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            return new HRM.UI.Services.Payroll.PayrollAdjustmentApiClient(
                new HttpClient(handler) { BaseAddress = origins.Api },
                provider.GetRequiredService<HRM.UI.Services.Payroll.PayrollOrganisationSelection>());
        });
        services.AddScoped<IApiOperationClient>(provider =>
        {
            var redirecting = 0;
            var payrollOrganisation = provider.GetRequiredService<HRM.UI.Services.Payroll.PayrollOrganisationSelection>();
            return new HttpApiOperationClient(new HttpClient(
                new CircuitBackendHandler(provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                    provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(),
                    provider.GetRequiredService<BackendOrigins>(), provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                    provider.GetRequiredService<ILogger<BackendSession>>()))
                { BaseAddress = provider.GetRequiredService<BackendOrigins>().Api },
                () =>
                {
                    if (Interlocked.Exchange(ref redirecting, 1) == 0)
                        provider.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>()
                            .NavigateTo("/Online/Auth/login", forceLoad: true);
                },
                contract => contract == typeof(IEnterprisePayroll) ? payrollOrganisation.OrganisationId : null);
        });
        var create = typeof(ApiContractProxy).GetMethod(nameof(ApiContractProxy.Create))!;
        foreach (var contract in ApplicationContractCatalog.All)
            services.AddScoped(contract, provider => create.MakeGenericMethod(contract).Invoke(null, [provider.GetRequiredService<IApiOperationClient>()])!);
        services.AddScoped<IUserContextService, EmployeeContextClient>();
        services.AddScoped<HRM.UI.Services.TalentApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            return new HRM.UI.Services.TalentApiClient(new HttpClient(handler) { BaseAddress = origins.Api });
        });
        services.AddScoped<HRM.UI.Services.EnterprisePlatformApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            return new HRM.UI.Services.EnterprisePlatformApiClient(new HttpClient(handler) { BaseAddress = origins.Api });
        });
        services.AddScoped<HRM.UI.Services.IdentityAccessApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            return new HRM.UI.Services.IdentityAccessApiClient(new HttpClient(handler) { BaseAddress = origins.Api });
        });
        services.AddScoped<HRM.UI.Services.OrganisationProvisioningApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            return new HRM.UI.Services.OrganisationProvisioningApiClient(new HttpClient(handler) { BaseAddress = origins.Api });
        });
        services.AddScoped<HRM.UI.Services.EnterpriseSettingsApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            return new HRM.UI.Services.EnterpriseSettingsApiClient(new HttpClient(handler) { BaseAddress = origins.Api });
        });
        services.AddScoped<HRM.UI.Services.WorkManagementApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            return new HRM.UI.Services.WorkManagementApiClient(new HttpClient(handler) { BaseAddress = origins.Api });
        });
        services.AddScoped<HRM.TalentManagement.Application.Abstractions.ITalentFrameworkService>(p => p.GetRequiredService<HRM.UI.Services.TalentApiClient>());
        services.AddScoped<HRM.TalentManagement.Application.Abstractions.ITalentCycleService>(p => p.GetRequiredService<HRM.UI.Services.TalentApiClient>());
        services.AddScoped<HRM.TalentManagement.Application.Abstractions.ITalentMatrixService>(p => p.GetRequiredService<HRM.UI.Services.TalentApiClient>());
        services.AddScoped<HRM.TalentManagement.Application.Abstractions.ITalentAnalyticsService>(p => p.GetRequiredService<HRM.UI.Services.TalentApiClient>());
        services.AddScoped<HRM.TalentManagement.Application.Abstractions.ITalentAssessmentService>(p => p.GetRequiredService<HRM.UI.Services.TalentApiClient>());
        services.AddScoped<HRM.TalentManagement.Application.Abstractions.ITalentCalibrationService>(p => p.GetRequiredService<HRM.UI.Services.TalentApiClient>());
        services.AddScoped<HRM.TalentManagement.Application.Abstractions.ITalentDevelopmentService>(p => p.GetRequiredService<HRM.UI.Services.TalentApiClient>());
        services.AddScoped<HRM.TalentManagement.Application.Abstractions.ITalentSuccessionService>(p => p.GetRequiredService<HRM.UI.Services.TalentApiClient>());
        services.AddScoped<HRM.TalentManagement.Application.Abstractions.ITalentInsightService>(p => p.GetRequiredService<HRM.UI.Services.TalentApiClient>());
        services.AddScoped<HRM.UI.Services.Recruitment.IRecruitmentApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(), provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins, provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(), provider.GetRequiredService<ILogger<BackendSession>>());
            var publicHttp = provider.GetRequiredService<IHttpClientFactory>().CreateClient();
            publicHttp.BaseAddress = origins.Api;
            return new HRM.UI.Services.Recruitment.RecruitmentApiClient(new HttpClient(handler) { BaseAddress = origins.Api }, publicHttp);
        });
        services.AddScoped<HRM.UI.Services.Positions.IPositionContractApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(), provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins, provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(), provider.GetRequiredService<ILogger<BackendSession>>());
            return new HRM.UI.Services.Positions.PositionContractApiClient(new HttpClient(handler) { BaseAddress = origins.Api });
        });
        services.AddScoped<HRM.UI.Services.Signatures.IDocumentSignatureApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(), provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins, provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(), provider.GetRequiredService<ILogger<BackendSession>>());
            var publicHttp = provider.GetRequiredService<IHttpClientFactory>().CreateClient();
            publicHttp.BaseAddress = origins.Api;
            return new HRM.UI.Services.Signatures.DocumentSignatureApiClient(new HttpClient(handler) { BaseAddress = origins.Api }, publicHttp);
        });
        services.AddScoped<HRM.UI.Services.Organisation.IOrganisationAnalyticsApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(), provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins, provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(), provider.GetRequiredService<ILogger<BackendSession>>());
            return new HRM.UI.Services.Organisation.OrganisationAnalyticsApiClient(new HttpClient(handler) { BaseAddress = origins.Api });
        });
        services.AddScoped<IUserService, UserProfileClient>();
        services.AddScoped<IGeographyService, GeographyClient>();
        services.AddScoped<HRM.Services.ToastService>();
        services.AddSingleton<HRM.UI.Services.HelpdeskAvailabilityNotifier>();
        services.AddSingleton<HRM.UI.Services.ChatTypingStateService>();
        services.AddScoped<HRM.UI.Services.WorkPlanning.IWorkforceScheduleApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(), provider.GetRequiredService<BackendSessionStore>(), provider.GetRequiredService<IHttpClientFactory>(), origins, provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(), provider.GetRequiredService<ILogger<BackendSession>>());
            return new HRM.UI.Services.WorkPlanning.WorkforceScheduleApiClient(new HttpClient(handler) { BaseAddress = origins.Api });
        });
        services.AddScoped<HRM.Services.State.LeaveApplicationState>();
        services.AddScoped<HRM.Services.Stores.LeaveStore>();
        services.AddScoped<HRM.Helpers.NavigationTrail>(p => new(p.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().Uri));
        services.AddScoped<HRM.Services.PortalContext>();
        services.AddScoped<HRM.UI.Services.Developer.DeveloperTestClockService>();
        services.AddScoped<HRM.UI.Services.Diagnostics.IErrorLogApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(),
                provider.GetRequiredService<IHttpClientFactory>(),
                origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            var client = new HttpClient(handler) { BaseAddress = origins.Api };
            return new HRM.UI.Services.Diagnostics.ErrorLogApiClient(
                client,
                provider.GetService<HRM.ErrorLogs.Services.IErrorLogService>(),
                provider.GetService<ILogger<HRM.UI.Services.Diagnostics.ErrorLogApiClient>>());
        });
        services.AddScoped<HRM.UI.Services.Audit.IAuditLogApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(),
                provider.GetRequiredService<IHttpClientFactory>(),
                origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            var client = new HttpClient(handler) { BaseAddress = origins.Api };
            return new HRM.UI.Services.Audit.AuditLogApiClient(client);
        });
        services.AddScoped<HRM.UI.Services.Activity.IActivityLogApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(),
                provider.GetRequiredService<IHttpClientFactory>(),
                origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            var client = new HttpClient(handler) { BaseAddress = origins.Api };
            return new HRM.UI.Services.Activity.ActivityLogApiClient(client);
        });
        services.AddScoped<HRM.UI.Services.Budget.BudgetApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(),
                provider.GetRequiredService<IHttpClientFactory>(),
                origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            var client = new HttpClient(handler) { BaseAddress = origins.Api };
            return new HRM.UI.Services.Budget.BudgetApiClient(client);
        });
        services.AddScoped<HRM.Application.Interfaces.Budget.IBudgetService>(p => p.GetRequiredService<HRM.UI.Services.Budget.BudgetApiClient>());
        services.AddScoped<HRM.UI.Services.AttendanceDeductions.AttendanceDeductionClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(),
                provider.GetRequiredService<IHttpClientFactory>(),
                origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            var client = new HttpClient(handler) { BaseAddress = origins.Api };
            return new HRM.UI.Services.AttendanceDeductions.AttendanceDeductionClient(client);
        });
        services.AddSingleton<HRM.Application.Features.GoodsLoans.IGoodsLoanScheduleCalculator, HRM.Application.Features.GoodsLoans.GoodsLoanScheduleCalculator>();
        services.AddScoped<HRM.UI.Services.GoodsLoans.GoodsLoanApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(),
                provider.GetRequiredService<IHttpClientFactory>(),
                origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            var client = new HttpClient(handler) { BaseAddress = origins.Api };
            return new HRM.UI.Services.GoodsLoans.GoodsLoanApiClient(client);
        });
        services.AddScoped<HRM.Application.Contracts.Pages.IGoodsLoanService>(p => p.GetRequiredService<HRM.UI.Services.GoodsLoans.GoodsLoanApiClient>());
        services.AddScoped<HRM.Application.Contracts.SuperAdmin.INumberFormattingApiClient>(provider =>
        {
            var origins = provider.GetRequiredService<BackendOrigins>();
            var handler = new CircuitBackendHandler(
                provider.GetRequiredService<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(),
                provider.GetRequiredService<BackendSessionStore>(),
                provider.GetRequiredService<IHttpClientFactory>(),
                origins,
                provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                provider.GetRequiredService<ILogger<BackendSession>>());
            var client = new HttpClient(handler) { BaseAddress = origins.Api };
            return new HRM.UI.Services.SuperAdmin.NumberFormattingApiClient(client);
        });
        return services;
    }
}

public sealed class EmployeeContextClient(ICurrentEmployeeSession session) : IUserContextService
{
    public HRM.DTOs.UserContext.UserContextDto? Current { get; private set; }
    public async Task<HRM.DTOs.UserContext.UserContextDto?> GetCurrentAsync() => Current = await session.GetAsync();
    public async Task<HRM.DTOs.UserContext.UserContextDto?> GetAsync(int userId)
    {
        var current = await GetCurrentAsync();
        if (current is not null && current.UserId != userId) throw new UnauthorizedAccessException();
        return current;
    }
    public Task<HRM.DTOs.UserContext.UserContextDto?> RefreshAsync(int userId) => GetAsync(userId);
    public Task InvalidateAsync(int userId) { if (Current?.UserId == userId) Current = null; return Task.CompletedTask; }
}

public sealed class UserProfileClient(HRM.Services.Contracts.UserServiceContracts.IOperations users) : IUserService
{
    public Task<HRM.DTOs.UserContext.UserProfileDto?> GetMyProfileAsync() => users.GetMyProfileAsync();
    public Task<HRM.DTOs.UserContext.UserProfileDto?> GetByIdAsync(int userId) => users.GetByIdAsync(userId);
    public Task<HRM.DTOs.UserContext.UserProfileDto?> GetByUsernameAsync(string username) => users.GetByUsernameAsync(username);
    public Task<HRM.DTOs.UserContext.UserProfileDto?> GetByBusinessEntityAsync(int id) => users.GetByBusinessEntityAsync(id);
    public Task<bool> UpdateUserAsync(HRM.DTOs.UserContext.UserProfileDto profile) => users.UpdateUserAsync(profile);
}
