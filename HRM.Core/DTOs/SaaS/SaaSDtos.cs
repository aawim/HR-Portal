namespace HRM.Core.DTOs.SaaS;

public enum SubscriptionStatus
{
    Trial = 1,
    Active = 2,
    PastDue = 3,
    GracePeriod = 4,
    Suspended = 5,
    Cancelled = 6,
    Expired = 7
}

public enum BillingCycle
{
    Monthly = 1,
    Annual = 2
}

public enum PricingModel
{
    PerEmployee = 1,
    FlatRate = 2,
    Tiered = 3,
    UsageBased = 4
}

public enum InvoiceStatus
{
    Draft = 1,
    Issued = 2,
    Paid = 3,
    PartiallyPaid = 4,
    Overdue = 5,
    Voided = 6,
    Refunded = 7
}

public sealed class TenantDto
{
    public int TenantId { get; set; }
    public string TenantCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string CountryCode { get; set; } = "MV";
    public string JurisdictionProfile { get; set; } = "StandardCommercial";
    public string TimeZoneId { get; set; } = "Indian/Maldives";
    public string CurrencyCode { get; set; } = "USD";
    public string Status { get; set; } = "Active";
    public int OrganisationCount { get; set; }
    public int ActiveEmployeeCount { get; set; }
    public string? CurrentPlanCode { get; set; }
    public string? CurrentPlanName { get; set; }
    public SubscriptionStatus? SubscriptionStatus { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class SubscriptionPlanDto
{
    public int PlanId { get; set; }
    public string PlanCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public PricingModel PricingModel { get; set; } = PricingModel.PerEmployee;
    public decimal MonthlyBasePrice { get; set; }
    public decimal AnnualBasePrice { get; set; }
    public decimal PerEmployeeMonthlyPrice { get; set; }
    public decimal PerEmployeeAnnualPrice { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public int MaxEmployees { get; set; }
    public int MaxOrganisations { get; set; }
    public int TrialDays { get; set; } = 14;
    public int GracePeriodDays { get; set; } = 7;
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    public List<PlanFeatureDto> Features { get; set; } = [];
}

public sealed class PlanFeatureDto
{
    public string FeatureKey { get; set; } = "";
    public bool IsEnabled { get; set; } = true;
    public int? LimitValue { get; set; }
    public bool IsAddOn { get; set; }
    public decimal? AddOnMonthlyPrice { get; set; }
}

public sealed class TenantSubscriptionDto
{
    public int SubscriptionId { get; set; }
    public int TenantId { get; set; }
    public int PlanId { get; set; }
    public string PlanCode { get; set; } = "";
    public string PlanName { get; set; } = "";
    public SubscriptionStatus Status { get; set; }
    public BillingCycle BillingCycle { get; set; }
    public int LicensedSeats { get; set; }
    public decimal DiscountPercent { get; set; }
    public string? PromoCode { get; set; }
    public decimal MonthlyRecurringAmount { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public DateTime StartDateUtc { get; set; }
    public DateTime? TrialEndsAtUtc { get; set; }
    public DateTime? CurrentPeriodEndUtc { get; set; }
    public DateTime? GracePeriodEndsAtUtc { get; set; }
    public bool AutoRenew { get; set; } = true;
    public bool IsReadOnlyDueToExpiry => Status is SubscriptionStatus.Expired or SubscriptionStatus.Suspended;
}

public sealed class FeatureEntitlementResult
{
    public string FeatureKey { get; set; } = "";
    public bool IsEntitled { get; set; }
    public bool IsSubscriptionEnabled { get; set; }
    public bool HasUserPermission { get; set; }
    public bool IsReadOnlyMode { get; set; }
    public string? DenialReason { get; set; }
    public string? RequiredPlanCode { get; set; }
}

public sealed class TenantLimitCheckResult
{
    public string LimitName { get; set; } = "";
    public int CurrentUsage { get; set; }
    public int AllowedLimit { get; set; }
    public bool IsWithinLimit => AllowedLimit <= 0 || CurrentUsage < AllowedLimit;
    public string? Message { get; set; }
}

public sealed class UsageRecordDto
{
    public long UsageRecordId { get; set; }
    public int TenantId { get; set; }
    public string MetricKey { get; set; } = "";
    public decimal Quantity { get; set; }
    public DateTime RecordedAtUtc { get; set; }
    public string? ReferenceKey { get; set; }
}

public sealed class InvoiceDto
{
    public int InvoiceId { get; set; }
    public int TenantId { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public InvoiceStatus Status { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal AmountPaid { get; set; }
    public DateTime IssuedAtUtc { get; set; }
    public DateTime DueAtUtc { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public string PaymentMethod { get; set; } = "ManualBankTransfer";
}

public sealed class CheckoutSessionRequest
{
    public int TenantId { get; set; }
    public int InvoiceId { get; set; }
    public string ProviderKey { get; set; } = "manual-invoice";
    public string ReturnUrl { get; set; } = "";
    public string CancelUrl { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
}

public sealed class CheckoutSessionResult
{
    public bool Accepted { get; set; }
    public string ProviderKey { get; set; } = "";
    public string? ExternalReference { get; set; }
    public string? HostedCheckoutUrl { get; set; }
    public string Status { get; set; } = "PendingManualVerification";
    public string Message { get; set; } = "";
}

public sealed class PaymentWebhookResult
{
    public bool Verified { get; set; }
    public bool IdempotentDuplicate { get; set; }
    public string? ExternalEventId { get; set; }
    public string? InvoiceNumber { get; set; }
    public string Message { get; set; } = "";
}

public sealed class TenantOnboardingSessionDto
{
    public Guid SessionId { get; set; }
    public string CompanyName { get; set; } = "";
    public string AdminEmail { get; set; } = "";
    public string CountryCode { get; set; } = "MV";
    public string JurisdictionProfile { get; set; } = "StandardCommercial";
    public string SelectedPlanCode { get; set; } = "essentials";
    public BillingCycle BillingCycle { get; set; } = BillingCycle.Monthly;
    public int EstimatedEmployees { get; set; } = 25;
    public string TimeZoneId { get; set; } = "Indian/Maldives";
    public string CurrencyCode { get; set; } = "USD";
    public string WorkingWeekPattern { get; set; } = "Sun-Thu";
    public int CurrentStep { get; set; } = 1;
    public int TotalSteps { get; set; } = 14;
    public string Status { get; set; } = "InProgress"; // InProgress | AwaitingPaymentApproval | Activated
    public string? PayloadJson { get; set; }
    public int? ProvisionedTenantId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class PlatformDashboardMetricsDto
{
    public int TotalTenants { get; set; }
    public int ActiveSubscriptions { get; set; }
    public int TrialSubscriptions { get; set; }
    public int SuspendedTenants { get; set; }
    public decimal MonthlyRecurringRevenue { get; set; }
    public decimal AnnualRecurringRevenue { get; set; }
    public int ActiveLicensedEmployees { get; set; }
    public decimal ChurnRatePercent { get; set; }
    public int OutstandingInvoicesCount { get; set; }
    public decimal OutstandingInvoicesAmount { get; set; }
    public int NewTenantsLast30Days { get; set; }
    public string ReportingCurrency { get; set; } = "USD";
}

public sealed class PlatformSupportAccessGrantDto
{
    public int GrantId { get; set; }
    public int TenantId { get; set; }
    public string TenantName { get; set; } = "";
    public int PlatformAdminUserId { get; set; }
    public string Reason { get; set; } = "";
    public DateTime GrantedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public bool IsRevoked { get; set; }
    public bool IsCurrentlyActive => !IsRevoked && DateTime.UtcNow <= ExpiresAtUtc;
}

public sealed record AuthProviderDescriptor(
    string ProviderKey,
    string DisplayName,
    string Protocol,
    bool IsConfigured,
    bool IsOptionalRegionalProvider,
    string Description);
