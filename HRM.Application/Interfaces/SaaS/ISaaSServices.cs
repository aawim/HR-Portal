using HRM.Core.DTOs.SaaS;

namespace HRM.Application.Interfaces.SaaS;

/// <summary>
/// Server-enforced feature entitlement engine requiring BOTH subscription entitlement and user permission.
/// </summary>
public interface IFeatureEntitlementService
{
    Task<FeatureEntitlementResult> EvaluateAsync(
        int tenantId,
        string featureKey,
        bool userHasPermission,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, FeatureEntitlementResult>> EvaluateAllAsync(
        int tenantId,
        Func<string, bool> permissionEvaluator,
        CancellationToken cancellationToken = default);
}

public interface ISubscriptionService
{
    Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<SubscriptionPlanDto> SavePlanAsync(SubscriptionPlanDto plan, int actorUserId, CancellationToken cancellationToken = default);
    Task<TenantSubscriptionDto?> GetTenantSubscriptionAsync(int tenantId, CancellationToken cancellationToken = default);
    Task<TenantSubscriptionDto> AssignOrChangePlanAsync(
        int tenantId,
        string planCode,
        BillingCycle billingCycle,
        int licensedSeats,
        decimal discountPercent,
        string? promoCode,
        bool startAsTrial,
        int actorUserId,
        CancellationToken cancellationToken = default);
    Task<TenantSubscriptionDto> UpdateStatusAsync(
        int tenantId,
        SubscriptionStatus newStatus,
        string reason,
        int actorUserId,
        CancellationToken cancellationToken = default);
    decimal CalculateMonthlyRecurringAmount(
        SubscriptionPlanDto plan,
        BillingCycle cycle,
        int licensedSeats,
        decimal discountPercent);
}

public interface IUsageMeteringService
{
    Task RecordUsageAsync(int tenantId, string metricKey, decimal quantity, string? referenceKey = null, CancellationToken cancellationToken = default);
    Task<decimal> GetPeriodUsageAsync(int tenantId, string metricKey, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
}

public interface ITenantLimitService
{
    Task<TenantLimitCheckResult> CheckEmployeeLimitAsync(int tenantId, int currentActiveEmployees, CancellationToken cancellationToken = default);
    Task<TenantLimitCheckResult> CheckOrganisationLimitAsync(int tenantId, int currentOrganisationCount, CancellationToken cancellationToken = default);
}

/// <summary>
/// Provider-independent commercial payment gateway abstraction.
/// Never stores raw card details; supports hosted checkout, manual bank transfer, and HMAC webhook verification.
/// </summary>
public interface IPaymentGateway
{
    string ProviderKey { get; }
    string DisplayName { get; }
    bool IsConfigured { get; }

    Task<CheckoutSessionResult> CreateCheckoutSessionAsync(CheckoutSessionRequest request, CancellationToken cancellationToken = default);
    bool VerifyWebhookSignature(string payload, string signatureHeader, string sharedSecret);
    Task<PaymentWebhookResult> ProcessWebhookAsync(string payload, string signatureHeader, string sharedSecret, CancellationToken cancellationToken = default);
}

public interface ITenantOnboardingService
{
    Task<TenantOnboardingSessionDto> StartOrResumeAsync(Guid? sessionId, string? adminEmail, CancellationToken cancellationToken = default);
    Task<TenantOnboardingSessionDto> SaveStepAsync(TenantOnboardingSessionDto session, CancellationToken cancellationToken = default);
    Task<TenantOnboardingSessionDto> ActivateTenantAsync(
        Guid sessionId,
        bool paymentVerifiedOrManuallyApproved,
        int actorUserId,
        CancellationToken cancellationToken = default);
}

public interface IPlatformAdminService
{
    Task<PlatformDashboardMetricsDto> GetDashboardMetricsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantDto>> ListTenantsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InvoiceDto>> ListInvoicesAsync(int? tenantId = null, CancellationToken cancellationToken = default);
    Task<InvoiceDto> CreateManualInvoiceAsync(int tenantId, decimal amount, string currencyCode, int dueDays, int actorUserId, CancellationToken cancellationToken = default);
    Task<InvoiceDto> MarkInvoicePaidAsync(int invoiceId, string bankTransferReference, int actorUserId, CancellationToken cancellationToken = default);
    Task<PlatformSupportAccessGrantDto> GrantSupportAccessAsync(int tenantId, int platformAdminUserId, string reason, int durationMinutes, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlatformSupportAccessGrantDto>> ListSupportAccessGrantsAsync(int? tenantId = null, CancellationToken cancellationToken = default);
    Task<bool> HasActiveSupportAccessAsync(int tenantId, int platformAdminUserId, CancellationToken cancellationToken = default);
}

public interface ICommercialAuthProviderRegistry
{
    IReadOnlyList<AuthProviderDescriptor> GetProviders();
}
