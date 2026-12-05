using HRM.Integrations.Contracts;
using HRM.Integrations.Core;
using HRM.Integrations.FileTransfer;
using HRM.Integrations.Infrastructure;
using HRM.Integrations.Rest;
using HRM.Integrations.SAP;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<SapSimulatorEngine>();
builder.Services.AddSingleton<IIntegrationProvider, SapS4HanaCloudProvider>();
builder.Services.AddSingleton<IIntegrationProvider, SapS4HanaOnPremiseProvider>();
builder.Services.AddSingleton<IIntegrationProvider, SapEccProvider>();
builder.Services.AddSingleton<IIntegrationProvider, SapSuccessFactorsProvider>();
builder.Services.AddSingleton<IIntegrationProvider, SapIntegrationSuiteProvider>();
builder.Services.AddSingleton<IIntegrationProvider, GenericRestProvider>();
builder.Services.AddSingleton<IIntegrationProvider, SecureFileTransferProvider>();
builder.Services.AddSingleton<IIntegrationProviderResolver, IntegrationProviderResolver>();
builder.Services.AddSingleton<IIntegrationMappingService, AllowlistedMappingEngine>();
builder.Services.AddSingleton<IEndpointSecurityValidator, EndpointSecurityValidator>();
builder.Services.AddSingleton<IIntegrationSecretService, IntegrationSecretService>();
builder.Services.AddSingleton<IIntegrationQueueService, DurableIntegrationQueueService>();
builder.Services.AddSingleton<IntegrationHubService>();
builder.Services.AddSingleton<IPayrollIntegrationOrchestrator>(sp => sp.GetRequiredService<IntegrationHubService>());
builder.Services.AddSingleton<IIntegrationAuditService>(sp => sp.GetRequiredService<IntegrationHubService>());
builder.Services.AddHostedService<IntegrationWorker>();

var host = builder.Build();
host.Run();
