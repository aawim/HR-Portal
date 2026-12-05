using HRM.Components;
using HRM.UI.Authentication;
using HRM.UI.Services.Transport;
using Microsoft.AspNetCore.Authentication;
using HRM.Hosting;
using HRM.ErrorLogs.Extensions;
using HRM.UserGuide;

var builder = WebApplication.CreateBuilder(args);
RuntimeRequirements.RequireCurrent(builder.Environment);
var origins = BackendOrigins.FromConfiguration(builder.Configuration, !builder.Environment.IsDevelopment());
builder.Services.AddProtectedHostKeys(builder.Configuration, builder.Environment, "HRM.UI");
builder.Services.AddTrustedProxyHeaders(builder.Configuration, origins.Public);
builder.Services.AddSingleton(origins);
builder.Services.AddSingleton<BackendSessionStore>();
builder.Services.AddHttpClient("backend", client => { client.BaseAddress = origins.Api; client.Timeout = TimeSpan.FromSeconds(60); })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        UseCookies = false,
        AllowAutoRedirect = false,
        AutomaticDecompression = System.Net.DecompressionMethods.All
    });
builder.Services.AddAuthentication(BackendAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, BackendAuthenticationHandler>(BackendAuthenticationHandler.SchemeName, _ => { });
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options => { options.Cookie.HttpOnly = true; options.Cookie.SecurePolicy = CookieSecurePolicy.Always; });
builder.Services.AddRazorComponents().AddInteractiveServerComponents(options =>
{
    options.DetailedErrors = builder.Environment.IsDevelopment();
});
builder.Services.AddCascadingAuthenticationState();
builder.Services.Configure<HRM.Core.DTOs.SaaS.BrandingOptions>(
    builder.Configuration.GetSection(HRM.Core.DTOs.SaaS.BrandingOptions.SectionName));
builder.Services.AddSingleton<HRM.Application.Interfaces.SaaS.IThemeService, HRM.Application.Services.SaaS.ThemeService>();
builder.Services.AddSingleton<HRM.Application.Services.SaaS.PeopleAxisSaaSService>();
builder.Services.AddSingleton<HRM.Application.Interfaces.SaaS.IBrandingService>(sp => sp.GetRequiredService<HRM.Application.Services.SaaS.PeopleAxisSaaSService>());
builder.Services.AddSingleton<HRM.Application.Interfaces.SaaS.ISubscriptionService>(sp => sp.GetRequiredService<HRM.Application.Services.SaaS.PeopleAxisSaaSService>());
builder.Services.AddSingleton<HRM.Application.Interfaces.SaaS.IFeatureEntitlementService>(sp => sp.GetRequiredService<HRM.Application.Services.SaaS.PeopleAxisSaaSService>());
builder.Services.AddSingleton<HRM.Application.Interfaces.SaaS.IUsageMeteringService>(sp => sp.GetRequiredService<HRM.Application.Services.SaaS.PeopleAxisSaaSService>());
builder.Services.AddSingleton<HRM.Application.Interfaces.SaaS.ITenantLimitService>(sp => sp.GetRequiredService<HRM.Application.Services.SaaS.PeopleAxisSaaSService>());
builder.Services.AddSingleton<HRM.Application.Interfaces.SaaS.ITenantOnboardingService>(sp => sp.GetRequiredService<HRM.Application.Services.SaaS.PeopleAxisSaaSService>());
builder.Services.AddSingleton<HRM.Application.Interfaces.SaaS.IPlatformAdminService>(sp => sp.GetRequiredService<HRM.Application.Services.SaaS.PeopleAxisSaaSService>());
builder.Services.AddSingleton<HRM.Application.Interfaces.SaaS.IPaymentGateway, HRM.Application.Services.SaaS.ManualInvoicePaymentGateway>();
builder.Services.AddSingleton<HRM.Application.Interfaces.SaaS.ICommercialAuthProviderRegistry, HRM.Application.Services.SaaS.CommercialAuthProviderRegistry>();
builder.Services.AddSingleton<HRM.Integrations.SAP.SapSimulatorEngine>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationProvider, HRM.Integrations.SAP.SapS4HanaCloudProvider>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationProvider, HRM.Integrations.SAP.SapS4HanaOnPremiseProvider>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationProvider, HRM.Integrations.SAP.SapEccProvider>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationProvider, HRM.Integrations.SAP.SapSuccessFactorsProvider>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationProvider, HRM.Integrations.SAP.SapIntegrationSuiteProvider>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationProvider, HRM.Integrations.Rest.GenericRestProvider>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationProvider, HRM.Integrations.FileTransfer.SecureFileTransferProvider>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationProviderResolver, HRM.Integrations.Core.IntegrationProviderResolver>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationMappingService, HRM.Integrations.Core.AllowlistedMappingEngine>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IEndpointSecurityValidator, HRM.Integrations.Core.EndpointSecurityValidator>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationSecretService, HRM.Integrations.Infrastructure.IntegrationSecretService>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationQueueService, HRM.Integrations.Infrastructure.DurableIntegrationQueueService>();
builder.Services.AddSingleton<HRM.Integrations.Infrastructure.IntegrationHubService>();
builder.Services.AddSingleton<HRM.Integrations.Contracts.IPayrollIntegrationOrchestrator>(sp => sp.GetRequiredService<HRM.Integrations.Infrastructure.IntegrationHubService>());
builder.Services.AddSingleton<HRM.Integrations.Contracts.IIntegrationAuditService>(sp => sp.GetRequiredService<HRM.Integrations.Infrastructure.IntegrationHubService>());
builder.Services.AddSingleton<HRM.Application.Services.EmploymentPolicies.EmploymentPolicyEngine>();
builder.Services.AddSingleton<HRM.Application.Interfaces.EmploymentPolicies.IEmploymentPolicyResolver>(sp => sp.GetRequiredService<HRM.Application.Services.EmploymentPolicies.EmploymentPolicyEngine>());
builder.Services.AddSingleton<HRM.Application.Interfaces.EmploymentPolicies.IEmploymentPolicyService>(sp => sp.GetRequiredService<HRM.Application.Services.EmploymentPolicies.EmploymentPolicyEngine>());
builder.Services.AddSingleton<HRM.Application.Interfaces.EmploymentPolicies.IEmploymentPolicyValidationService>(sp => sp.GetRequiredService<HRM.Application.Services.EmploymentPolicies.EmploymentPolicyEngine>());
builder.Services.AddSingleton<HRM.Application.Interfaces.EmploymentPolicies.IStatutoryComplianceService>(sp => sp.GetRequiredService<HRM.Application.Services.EmploymentPolicies.EmploymentPolicyEngine>());
builder.Services.AddSingleton<HRM.Application.Interfaces.EmploymentPolicies.IEmploymentPolicySimulationService>(sp => sp.GetRequiredService<HRM.Application.Services.EmploymentPolicies.EmploymentPolicyEngine>());
builder.Services.AddSingleton<HRM.Application.Interfaces.EmploymentPolicies.ICommercialEmploymentService, HRM.Application.Services.EmploymentPolicies.CommercialEmploymentService>();
builder.Services.AddSingleton<HRM.Application.Interfaces.MultiIndustry.IIndustryProfileService, HRM.Application.Services.MultiIndustry.IndustryProfileService>();
builder.Services.AddSingleton<HRM.Application.Services.MultiIndustry.CompensationInputLedgerService>();
builder.Services.AddSingleton<HRM.Application.Interfaces.MultiIndustry.ICompensationInputLedgerService>(sp => sp.GetRequiredService<HRM.Application.Services.MultiIndustry.CompensationInputLedgerService>());
builder.Services.AddSingleton<HRM.Application.Interfaces.MultiIndustry.IExpatriateWorkforceService>(sp => sp.GetRequiredService<HRM.Application.Services.MultiIndustry.CompensationInputLedgerService>());
builder.Services.AddSingleton<HRM.Application.Services.MultiIndustry.IndustryExtensionsService>();
builder.Services.AddSingleton<HRM.Application.Interfaces.MultiIndustry.IHospitalityWorkforceService>(sp => sp.GetRequiredService<HRM.Application.Services.MultiIndustry.IndustryExtensionsService>());
builder.Services.AddSingleton<HRM.Application.Interfaces.MultiIndustry.IAcademicWorkforceService>(sp => sp.GetRequiredService<HRM.Application.Services.MultiIndustry.IndustryExtensionsService>());
builder.Services.AddSingleton<HRM.Application.Interfaces.MultiIndustry.INgoAndRetailWorkforceService>(sp => sp.GetRequiredService<HRM.Application.Services.MultiIndustry.IndustryExtensionsService>());
builder.Services.AddHrmApiClients();
builder.Services.AddHrmErrorLogging("HRM.UI");
builder.Services.AddHrmUserGuide();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.UseTrustedProxyHeaders();
app.UseHrmErrorLogging("HRM.UI");
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Error"); app.UseHsts(); }
app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["Content-Security-Policy"] = "frame-ancestors 'self'; object-src 'none'; base-uri 'self'";
    await next();
});
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapBackendAuthentication();
app.MapHealthChecks("/health/live").AllowAnonymous();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(UserGuideAssemblyMarker).Assembly);
app.Run();
