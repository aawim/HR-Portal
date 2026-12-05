using System.Security.Cryptography;
using System.Text;
using HRM.Application.Services.SaaS;
using HRM.Core.Constants;
using HRM.Core.DTOs.SaaS;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Xunit;

namespace HRM.Api.UnitTests.SaaS;

public sealed class PeopleAxisSaaSTests
{
    private static PeopleAxisSaaSService CreateService(BrandingOptions? options = null)
    {
        var opts = new StaticOptionsMonitor<BrandingOptions>(options ?? new BrandingOptions());
        var theme = new ThemeService();
        return new PeopleAxisSaaSService(opts, theme);
    }

    [Fact]
    public async Task Branding_TenantIsolation_DoesNotLeakAcrossTenants()
    {
        var service = CreateService();

        await service.SaveTenantBrandingAsync(101, new TenantBrandingOptions
        {
            TenantId = 999, // Attempted spoofed tenant ID must be ignored
            DisplayName = "Coral Resorts Group",
            PrimaryColor = "#0D9488",
            LogoUrl = "https://cdn.coral.example/logo.svg"
        }, actorUserId: 1);

        var tenant101 = await service.ResolveForTenantAsync(101);
        var tenant202 = await service.ResolveForTenantAsync(202);

        Assert.True(tenant101.IsTenantBranded);
        Assert.Equal("Coral Resorts Group", tenant101.DisplayName);
        Assert.Equal("#0D9488", tenant101.PrimaryColor);

        Assert.False(tenant202.IsTenantBranded);
        Assert.Equal("PeopleAxis", tenant202.DisplayName);
        Assert.Equal("#2563EB", tenant202.PrimaryColor);
    }

    [Fact]
    public async Task Branding_RejectsUnsafeUrlsAndInvalidHexColors()
    {
        var service = CreateService();

        var resolved = await service.SaveTenantBrandingAsync(102, new TenantBrandingOptions
        {
            DisplayName = "Test Org",
            PrimaryColor = "javascript:alert(1)",
            LogoUrl = "javascript:alert(1)"
        }, actorUserId: 1);

        Assert.Equal("#2563EB", resolved.PrimaryColor);
        Assert.Equal("/brand/peopleaxis-logo.svg", resolved.LogoUrl);
    }

    [Fact]
    public async Task FeatureEntitlement_RequiresBothSubscriptionAndUserPermission()
    {
        var service = CreateService();
        await service.AssignOrChangePlanAsync(10, "essentials", BillingCycle.Monthly, 50, 0m, null, startAsTrial: false, actorUserId: 1);

        // Included in Essentials + user has permission -> Entitled
        var attendanceAllowed = await service.EvaluateAsync(10, FeatureKeys.TimeAttendance, userHasPermission: true);
        Assert.True(attendanceAllowed.IsEntitled);

        // Included in Essentials + user lacks permission -> Denied
        var attendanceNoPerm = await service.EvaluateAsync(10, FeatureKeys.TimeAttendance, userHasPermission: false);
        Assert.False(attendanceNoPerm.IsEntitled);
        Assert.True(attendanceNoPerm.IsSubscriptionEnabled);
        Assert.False(attendanceNoPerm.HasUserPermission);

        // Payroll not included in Essentials -> Denied + suggests Professional upgrade
        var payrollDenied = await service.EvaluateAsync(10, FeatureKeys.PayrollProcessing, userHasPermission: true);
        Assert.False(payrollDenied.IsEntitled);
        Assert.False(payrollDenied.IsSubscriptionEnabled);
        Assert.Equal("professional", payrollDenied.RequiredPlanCode);
    }

    [Fact]
    public async Task SubscriptionExpiry_EntersReadOnlyModeWithoutDeletingData()
    {
        var service = CreateService();
        await service.AssignOrChangePlanAsync(20, "business", BillingCycle.Monthly, 100, 0m, null, startAsTrial: false, actorUserId: 1);
        await service.UpdateStatusAsync(20, SubscriptionStatus.Expired, "Invoice unpaid past grace period", actorUserId: 1);

        var sub = await service.GetTenantSubscriptionAsync(20);
        Assert.NotNull(sub);
        Assert.True(sub!.IsReadOnlyDueToExpiry);

        var eval = await service.EvaluateAsync(20, FeatureKeys.CoreEmployees, userHasPermission: true);
        Assert.False(eval.IsEntitled);
        Assert.True(eval.IsReadOnlyMode);
        Assert.Contains("preserved", eval.DenialReason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SubscriptionLimits_And_BillingCalculations_AreAccurate()
    {
        var service = CreateService();
        var plans = await service.GetPlansAsync();
        var pro = plans.Single(p => p.PlanCode == "professional");

        // 100 seats * $8/mo with 10% discount = $720.00 MRR
        var mrr = service.CalculateMonthlyRecurringAmount(pro, BillingCycle.Monthly, 100, 10m);
        Assert.Equal(720.00m, mrr);

        await service.AssignOrChangePlanAsync(30, "essentials", BillingCycle.Monthly, 25, 0m, null, startAsTrial: false, actorUserId: 1);
        var within = await service.CheckEmployeeLimitAsync(30, 24);
        var exceeded = await service.CheckEmployeeLimitAsync(30, 25);
        var orgExceeded = await service.CheckOrganisationLimitAsync(30, 1);

        Assert.True(within.IsWithinLimit);
        Assert.False(exceeded.IsWithinLimit);
        Assert.False(orgExceeded.IsWithinLimit);
    }

    [Fact]
    public async Task Onboarding_ResumableAndEnforcesActivationRules()
    {
        var service = CreateService();
        var session = await service.StartOrResumeAsync(null, "owner@acme.example");
        session.CompanyName = "Acme Hospitality";
        session.SelectedPlanCode = "business";
        session.EstimatedEmployees = 80;
        session.CurrentStep = 6;
        await service.SaveStepAsync(session);

        var resumed = await service.StartOrResumeAsync(session.SessionId, null);
        Assert.Equal(6, resumed.CurrentStep);
        Assert.Equal("Acme Hospitality", resumed.CompanyName);

        var activated = await service.ActivateTenantAsync(session.SessionId, paymentVerifiedOrManuallyApproved: true, actorUserId: 1);
        Assert.Equal("Activated", activated.Status);
        Assert.NotNull(activated.ProvisionedTenantId);

        var metrics = await service.GetDashboardMetricsAsync();
        Assert.Equal(1, metrics.TotalTenants);
        Assert.Equal(1, metrics.ActiveSubscriptions);
        Assert.True(metrics.MonthlyRecurringRevenue > 0m);
        Assert.Equal(metrics.MonthlyRecurringRevenue * 12m, metrics.AnnualRecurringRevenue);
    }

    [Fact]
    public async Task PlatformAdmin_SupportAccessGrants_AreTimeLimitedAndAudited()
    {
        var service = CreateService();
        Assert.False(await service.HasActiveSupportAccessAsync(tenantId: 50, platformAdminUserId: 7));

        var grant = await service.GrantSupportAccessAsync(50, 7, "Investigating payroll reconciliation ticket #441", 60);
        Assert.True(grant.IsCurrentlyActive);
        Assert.True(await service.HasActiveSupportAccessAsync(50, 7));
        Assert.False(await service.HasActiveSupportAccessAsync(51, 7)); // Isolated to tenant 50
    }

    [Fact]
    public void PaymentGateway_VerifiesHmacSha256WebhookSignatures()
    {
        var gateway = new ManualInvoicePaymentGateway();
        const string payload = "{\"event\":\"invoice.paid\",\"invoice\":\"PA-202612-5001\"}";
        const string secret = "test-webhook-signing-secret";

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var validSig = "sha256=" + Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();

        Assert.True(gateway.VerifyWebhookSignature(payload, validSig, secret));
        Assert.False(gateway.VerifyWebhookSignature(payload, "sha256=deadbeef", secret));
        Assert.False(gateway.VerifyWebhookSignature(payload + "tampered", validSig, secret));
    }

    [Fact]
    public void CommercialAuthRegistry_TreatsEfaasAsOptionalConfigurableProvider()
    {
        var configWithoutEfaas = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Branding:EnableEfaasIdentityProvider"] = "false",
                ["Authentication:LocalAccounts:Enabled"] = "true"
            })
            .Build();

        var registry = new CommercialAuthProviderRegistry(configWithoutEfaas);
        var providers = registry.GetProviders();

        Assert.Contains(providers, p => p.ProviderKey == "local" && p.IsConfigured);
        Assert.Contains(providers, p => p.ProviderKey == "oidc");
        Assert.Contains(providers, p => p.ProviderKey == "entra");
        Assert.DoesNotContain(providers, p => p.ProviderKey == "efaas");
    }

    private sealed class StaticOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
