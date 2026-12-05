using HRM.Integrations.Contracts;
using HRM.Integrations.Core;
using HRM.Integrations.Infrastructure;
using HRM.Integrations.SAP;
using Xunit;

namespace HRM.Integrations.SecurityTests;

public sealed class IntegrationSecurityTests
{
    [Theory]
    [InlineData("http://sap.example.com/odata")]
    [InlineData("https://localhost:8443/api")]
    [InlineData("https://127.0.0.1/sap")]
    [InlineData("https://169.254.169.254/latest/meta-data/")]
    [InlineData("https://10.0.0.15/sap")]
    [InlineData("https://192.168.1.50/sap")]
    [InlineData("https://metadata.google.internal/computeMetadata/v1/")]
    public void EndpointValidator_BlocksSsrfAndNonHttpsEndpoints(string unsafeUrl)
    {
        var validator = new EndpointSecurityValidator();
        Assert.False(validator.ValidateEndpoint(unsafeUrl, IntegrationEnvironmentType.Production, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void EndpointValidator_AllowsValidHttpsEnterpriseEndpoint()
    {
        var validator = new EndpointSecurityValidator();
        Assert.True(validator.ValidateEndpoint("https://my-tenant-api.s4hana.ondemand.com/sap/opu/odata", IntegrationEnvironmentType.Production, out var error));
        Assert.Null(error);
    }

    [Fact]
    public async Task SecretService_EnforcesOrganisationIsolationAndRedactsLogs()
    {
        var secrets = new IntegrationSecretService();
        var secretRef = await secrets.StoreSecretAsync(organisationId: 10, "sap-oauth", "super-secret-value");

        var org10Val = await secrets.ResolveSecretAsync(10, secretRef);
        var org20Val = await secrets.ResolveSecretAsync(20, secretRef);

        Assert.Equal("super-secret-value", org10Val);
        Assert.Null(org20Val);

        var redacted = secrets.RedactSensitiveText("Authorization: Bearer eyJhbGciOi.payload.sig client_secret=mySecret123 iban=MV123456");
        Assert.DoesNotContain("eyJhbGciOi", redacted);
        Assert.DoesNotContain("mySecret123", redacted);
        Assert.DoesNotContain("MV123456", redacted);
    }

    [Fact]
    public async Task PayrollApproval_EnforcesSeparationOfDutiesAndOrgIsolation()
    {
        var sim = new SapSimulatorEngine();
        var hub = new IntegrationHubService(
            new IntegrationProviderResolver([new SapS4HanaCloudProvider(sim)]),
            new EndpointSecurityValidator(),
            new IntegrationSecretService(),
            new DurableIntegrationQueueService());

        var conn = await hub.SaveConnectionAsync(1, new IntegrationConnectionDto
        {
            ConnectionName = "SAP Test",
            ProviderCode = IntegrationProviderCodes.SapS4HanaCloud,
            EnvironmentType = IntegrationEnvironmentType.Test,
            UseSimulator = true
        }, "secret", actorUserId: 10);

        hub.SaveGlMapping(1, new PayrollGLMappingDto { IntegrationConnectionId = conn.IntegrationConnectionId, PayrollComponentCode = "SAL", CompanyCode = "1000", ChartOfAccounts = "YCOA", DebitGLAccount = "500000", CreditGLAccount = "200000", IsApprovedByFinance = true, EffectiveFrom = new DateTime(2025, 1, 1) });

        var batch = await hub.PrepareBatchAsync(new PayrollJournalPreviewRequest
        {
            PayrollRunId = 1,
            OrganisationId = 1,
            IntegrationConnectionId = conn.IntegrationConnectionId,
            IsPayrollFinalised = true,
            CompanyCode = "1000",
            FiscalYear = 2026,
            PostingPeriod = 12,
            Items = [new() { ComponentCode = "SAL", ComponentName = "Salary", Amount = 5000m }]
        }, actorUserId: 10);

        // Preparer (user 10) cannot approve their own batch
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => hub.ApproveBatchAsync(1, batch.PayrollIntegrationBatchId, approverUserId: 10));

        // Another organisation (org 2) cannot access or approve org 1's batch
        await Assert.ThrowsAsync<KeyNotFoundException>(() => hub.ApproveBatchAsync(2, batch.PayrollIntegrationBatchId, approverUserId: 20));
    }

    [Fact]
    public void SapSimulator_StrictlyRefusesProductionEnvironment()
    {
        var sim = new SapSimulatorEngine();
        var prodConn = new IntegrationConnectionDto
        {
            ProviderCode = IntegrationProviderCodes.SapS4HanaCloud,
            EnvironmentType = IntegrationEnvironmentType.Production,
            UseSimulator = true
        };

        Assert.Throws<InvalidOperationException>(() => sim.SimulateTestConnection(prodConn));
    }
}
