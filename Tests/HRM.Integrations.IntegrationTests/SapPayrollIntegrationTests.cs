using HRM.Integrations.Contracts;
using HRM.Integrations.Core;
using HRM.Integrations.Infrastructure;
using HRM.Integrations.SAP;
using Xunit;

namespace HRM.Integrations.IntegrationTests;

public sealed class SapPayrollIntegrationTests
{
    private static (IntegrationHubService Hub, SapSimulatorEngine Simulator, int ConnectionId) CreateTestHub()
    {
        var sim = new SapSimulatorEngine();
        var resolver = new IntegrationProviderResolver([new SapS4HanaCloudProvider(sim)]);
        var validator = new EndpointSecurityValidator();
        var secrets = new IntegrationSecretService();
        var queue = new DurableIntegrationQueueService();
        var hub = new IntegrationHubService(resolver, validator, secrets, queue);

        var conn = hub.SaveConnectionAsync(1, new IntegrationConnectionDto
        {
            ConnectionName = "SAP S/4HANA Sandbox",
            ProviderCode = IntegrationProviderCodes.SapS4HanaCloud,
            EnvironmentType = IntegrationEnvironmentType.Test,
            BaseUrl = "https://sandbox.s4hana.example.com",
            SapCompanyCode = "1000",
            UseSimulator = true
        }, "sim-client-secret", actorUserId: 10).GetAwaiter().GetResult();

        hub.SaveCostCentre(1, new FinanceCostCentreDto { CostCentreCode = "CC-1000", CostCentreName = "Corporate", ExternalCostCentreCode = "0000001000", CompanyCode = "1000", EffectiveFrom = new DateTime(2025, 1, 1), IsActive = true });
        hub.SaveGlMapping(1, new PayrollGLMappingDto { IntegrationConnectionId = conn.IntegrationConnectionId, PayrollComponentCode = "BASIC", CompanyCode = "1000", ChartOfAccounts = "YCOA", DebitGLAccount = "510000", CostCentreRequired = true, IsApprovedByFinance = true, EffectiveFrom = new DateTime(2025, 1, 1) });
        hub.SaveGlMapping(1, new PayrollGLMappingDto { IntegrationConnectionId = conn.IntegrationConnectionId, PayrollComponentCode = "ALLOW", CompanyCode = "1000", ChartOfAccounts = "YCOA", DebitGLAccount = "510100", CostCentreRequired = true, IsApprovedByFinance = true, EffectiveFrom = new DateTime(2025, 1, 1) });
        hub.SaveGlMapping(1, new PayrollGLMappingDto { IntegrationConnectionId = conn.IntegrationConnectionId, PayrollComponentCode = "OT", CompanyCode = "1000", ChartOfAccounts = "YCOA", DebitGLAccount = "510200", CostCentreRequired = true, IsApprovedByFinance = true, EffectiveFrom = new DateTime(2025, 1, 1) });
        hub.SaveGlMapping(1, new PayrollGLMappingDto { IntegrationConnectionId = conn.IntegrationConnectionId, PayrollComponentCode = "EMP_PENSION_EXP", CompanyCode = "1000", ChartOfAccounts = "YCOA", DebitGLAccount = "510300", CreditGLAccount = "210300", CostCentreRequired = true, IsApprovedByFinance = true, EffectiveFrom = new DateTime(2025, 1, 1) });
        hub.SaveGlMapping(1, new PayrollGLMappingDto { IntegrationConnectionId = conn.IntegrationConnectionId, PayrollComponentCode = "EE_PENSION", CompanyCode = "1000", ChartOfAccounts = "YCOA", CreditGLAccount = "210200", CostCentreRequired = false, IsApprovedByFinance = true, EffectiveFrom = new DateTime(2025, 1, 1) });
        hub.SaveGlMapping(1, new PayrollGLMappingDto { IntegrationConnectionId = conn.IntegrationConnectionId, PayrollComponentCode = "LOAN", CompanyCode = "1000", ChartOfAccounts = "YCOA", CreditGLAccount = "210400", CostCentreRequired = false, IsApprovedByFinance = true, EffectiveFrom = new DateTime(2025, 1, 1) });
        hub.SaveGlMapping(1, new PayrollGLMappingDto { IntegrationConnectionId = conn.IntegrationConnectionId, PayrollComponentCode = "NET_PAY", CompanyCode = "1000", ChartOfAccounts = "YCOA", CreditGLAccount = "210100", CostCentreRequired = false, IsApprovedByFinance = true, EffectiveFrom = new DateTime(2025, 1, 1) });

        return (hub, sim, conn.IntegrationConnectionId);
    }

    private static PayrollJournalPreviewRequest CreateBalancedPayrollRequest(int connectionId, int runId = 500) => new()
    {
        PayrollRunId = runId,
        OrganisationId = 1,
        IntegrationConnectionId = connectionId,
        IsPayrollFinalised = true,
        CompanyCode = "1000",
        FiscalYear = 2026,
        PostingPeriod = 12,
        CurrencyCode = "USD",
        Items =
        [
            new() { ComponentCode = "BASIC", ComponentName = "Basic Salary", Amount = 1000000m, CostCentreCode = "CC-1000" },
            new() { ComponentCode = "ALLOW", ComponentName = "Allowances", Amount = 300000m, CostCentreCode = "CC-1000" },
            new() { ComponentCode = "OT", ComponentName = "Overtime", Amount = 50000m, CostCentreCode = "CC-1000" },
            new() { ComponentCode = "EMP_PENSION_EXP", ComponentName = "Employer Pension", Amount = 70000m, CostCentreCode = "CC-1000" },
            new() { ComponentCode = "EE_PENSION", ComponentName = "Employee Pension", Amount = 70000m },
            new() { ComponentCode = "LOAN", ComponentName = "Loan Deduction", Amount = 30000m },
            new() { ComponentCode = "NET_PAY", ComponentName = "Net Salary Payable", Amount = 1250000m }
        ]
    };

    [Fact]
    public async Task PayrollPostingLifecycle_EndToEnd_BalancesPostsAndReconciles()
    {
        var (hub, _, connId) = CreateTestHub();
        var req = CreateBalancedPayrollRequest(connId);

        var batch = await hub.PrepareBatchAsync(req, actorUserId: 10);
        Assert.True(batch.IsBalanced);
        Assert.Equal(1420000m, batch.TotalDebit);
        Assert.Equal(1420000m, batch.TotalCredit);
        Assert.Equal(PayrollIntegrationStatus.READY_FOR_APPROVAL, batch.PostingStatus);

        var approved = await hub.ApproveBatchAsync(1, batch.PayrollIntegrationBatchId, approverUserId: 20);
        Assert.Equal(PayrollIntegrationStatus.APPROVED, approved.PostingStatus);

        var posted = await hub.SubmitBatchAsync(1, batch.PayrollIntegrationBatchId, actorUserId: 20);
        Assert.Equal(PayrollIntegrationStatus.POSTED, posted.PostingStatus);
        Assert.True(posted.IsSimulated);
        Assert.StartsWith("SIM-SAP-2026-", posted.ExternalDocumentNumber);

        // Idempotent replay must return the same posted batch and never create a duplicate SAP document
        var replayed = await hub.SubmitBatchAsync(1, batch.PayrollIntegrationBatchId, actorUserId: 20);
        Assert.Equal(posted.ExternalDocumentNumber, replayed.ExternalDocumentNumber);
        Assert.Single(replayed.Documents);

        var rec = await hub.ReconcileBatchAsync(1, batch.PayrollIntegrationBatchId, actorUserId: 30);
        Assert.Equal(ReconciliationClassification.MATCHED, rec.Classification);
        Assert.Equal(PayrollIntegrationStatus.RECONCILED, posted.PostingStatus);
    }

    [Fact]
    public async Task LostSapResponse_TransitionsToAwaitingConfirmationAndRecoversWithoutDuplicate()
    {
        var (hub, sim, connId) = CreateTestHub();
        sim.NextScenario = SapSimulatorScenario.LostResponseAfterPosting;

        var batch = await hub.PrepareBatchAsync(CreateBalancedPayrollRequest(connId, runId: 501), actorUserId: 10);
        await hub.ApproveBatchAsync(1, batch.PayrollIntegrationBatchId, approverUserId: 20);

        var uncertain = await hub.SubmitBatchAsync(1, batch.PayrollIntegrationBatchId, actorUserId: 20);
        Assert.Equal(PayrollIntegrationStatus.AWAITING_CONFIRMATION, uncertain.PostingStatus);
        Assert.Null(uncertain.ExternalDocumentNumber);

        var verified = await hub.VerifyBatchAsync(1, batch.PayrollIntegrationBatchId, actorUserId: 20);
        Assert.Equal(PayrollIntegrationStatus.POSTED, verified.PostingStatus);
        Assert.StartsWith("SIM-SAP-2026-", verified.ExternalDocumentNumber);
    }

    [Fact]
    public async Task DraftPayroll_And_ClosedPeriod_AreProperlyBlocked()
    {
        var (hub, sim, connId) = CreateTestHub();
        var draftReq = CreateBalancedPayrollRequest(connId, runId: 502);
        draftReq.IsPayrollFinalised = false;

        await Assert.ThrowsAsync<InvalidOperationException>(() => hub.PrepareBatchAsync(draftReq, actorUserId: 10));

        sim.NextScenario = SapSimulatorScenario.ClosedFinancialPeriod;
        var batch = await hub.PrepareBatchAsync(CreateBalancedPayrollRequest(connId, runId: 503), actorUserId: 10);
        await hub.ApproveBatchAsync(1, batch.PayrollIntegrationBatchId, approverUserId: 20);
        var failed = await hub.SubmitBatchAsync(1, batch.PayrollIntegrationBatchId, actorUserId: 20);

        Assert.Equal(PayrollIntegrationStatus.FAILED, failed.PostingStatus);
        Assert.Contains(failed.ValidationErrors, e => e.Contains("F5_201"));
    }
}
