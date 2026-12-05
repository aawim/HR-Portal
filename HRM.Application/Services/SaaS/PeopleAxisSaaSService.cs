using System.Collections.Concurrent;
using HRM.Application.Interfaces.SaaS;
using HRM.Core.Constants;
using HRM.Core.DTOs.SaaS;
using Microsoft.Extensions.Options;

namespace HRM.Application.Services.SaaS;

/// <summary>
/// Central PeopleAxis commercial SaaS engine implementing subscription lifecycle,
/// dual-check feature entitlements, usage metering, tenant limits, resumable 14-step onboarding,
/// tenant-isolated branding, and audited platform administration.
/// </summary>
public sealed class PeopleAxisSaaSService :
    BrandingService,
    ISubscriptionService,
    IFeatureEntitlementService,
    IUsageMeteringService,
    ITenantLimitService,
    ITenantOnboardingService,
    IPlatformAdminService
{
    private readonly ConcurrentDictionary<string, SubscriptionPlanDto> _plans = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<int, TenantDto> _tenants = new();
    private readonly ConcurrentDictionary<int, TenantSubscriptionDto> _subscriptions = new();
    private readonly ConcurrentDictionary<int, TenantBrandingOptions> _tenantBrandings = new();
    private readonly ConcurrentDictionary<(int TenantId, string FeatureKey), bool> _featureOverrides = new();
    private readonly ConcurrentBag<UsageRecordDto> _usageRecords = new();
    private readonly ConcurrentDictionary<int, InvoiceDto> _invoices = new();
    private readonly ConcurrentDictionary<Guid, TenantOnboardingSessionDto> _onboardingSessions = new();
    private readonly ConcurrentDictionary<int, PlatformSupportAccessGrantDto> _supportGrants = new();

    private int _nextTenantId = 1000;
    private int _nextPlanId = 10;
    private int _nextSubscriptionId = 1000;
    private int _nextInvoiceId = 5000;
    private int _nextGrantId = 1;
    private long _nextUsageId = 1;

    public PeopleAxisSaaSService(
        IOptionsMonitor<BrandingOptions> brandingOptions,
        IThemeService themeService)
        : base(brandingOptions, themeService)
    {
        SeedDefaultPlans();
    }

    private void SeedDefaultPlans()
    {
        var essentials = new SubscriptionPlanDto
        {
            PlanId = 1,
            PlanCode = "essentials",
            Name = "PeopleAxis Essentials",
            Description = "Core HR, employee self-service, attendance, leave management, and basic reporting for small businesses.",
            PricingModel = PricingModel.PerEmployee,
            PerEmployeeMonthlyPrice = 4.00m,
            PerEmployeeAnnualPrice = 40.00m,
            CurrencyCode = "USD",
            MaxEmployees = 100,
            MaxOrganisations = 1,
            TrialDays = 14,
            GracePeriodDays = 7,
            IsActive = true,
            DisplayOrder = 1,
            Features =
            [
                new() { FeatureKey = FeatureKeys.CoreEmployees, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.TimeAttendance, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.LeaveManagement, IsEnabled = true }
            ]
        };

        var professional = new SubscriptionPlanDto
        {
            PlanId = 2,
            PlanCode = "professional",
            Name = "PeopleAxis Professional",
            Description = "Everything in Essentials plus payroll, advanced attendance, work scheduling, recruitment, and approval workflows.",
            PricingModel = PricingModel.PerEmployee,
            PerEmployeeMonthlyPrice = 8.00m,
            PerEmployeeAnnualPrice = 80.00m,
            CurrencyCode = "USD",
            MaxEmployees = 500,
            MaxOrganisations = 1,
            TrialDays = 14,
            GracePeriodDays = 7,
            IsActive = true,
            DisplayOrder = 2,
            Features =
            [
                new() { FeatureKey = FeatureKeys.CoreEmployees, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.TimeAttendance, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.TimeAdvancedScheduling, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.LeaveManagement, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.PayrollProcessing, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.RecruitmentManagement, IsEnabled = true }
            ]
        };

        var business = new SubscriptionPlanDto
        {
            PlanId = 3,
            PlanCode = "business",
            Name = "PeopleAxis Business",
            Description = "Everything in Professional plus performance management, assets, projects & tasks, advanced reports, and intranet.",
            PricingModel = PricingModel.PerEmployee,
            PerEmployeeMonthlyPrice = 14.00m,
            PerEmployeeAnnualPrice = 140.00m,
            CurrencyCode = "USD",
            MaxEmployees = 2500,
            MaxOrganisations = 3,
            TrialDays = 14,
            GracePeriodDays = 10,
            IsActive = true,
            DisplayOrder = 3,
            Features =
            [
                new() { FeatureKey = FeatureKeys.CoreEmployees, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.TimeAttendance, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.TimeAdvancedScheduling, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.LeaveManagement, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.PayrollProcessing, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.RecruitmentManagement, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.TalentPerformance, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.WorkProjects, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.AssetsManagement, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.ConnectIntranet, IsEnabled = true },
                new() { FeatureKey = FeatureKeys.InsightsAdvanced, IsEnabled = true }
            ]
        };

        var enterprise = new SubscriptionPlanDto
        {
            PlanId = 4,
            PlanCode = "enterprise",
            Name = "PeopleAxis Enterprise",
            Description = "Full enterprise suite with multi-organisation management, custom branding, SSO, AI assistant, and advanced auditing.",
            PricingModel = PricingModel.PerEmployee,
            PerEmployeeMonthlyPrice = 22.00m,
            PerEmployeeAnnualPrice = 220.00m,
            CurrencyCode = "USD",
            MaxEmployees = 0, // Unlimited
            MaxOrganisations = 0, // Unlimited
            TrialDays = 30,
            GracePeriodDays = 14,
            IsActive = true,
            DisplayOrder = 4,
            Features = FeatureKeys.All.Select(k => new PlanFeatureDto { FeatureKey = k, IsEnabled = true }).ToList()
        };

        _plans[essentials.PlanCode] = essentials;
        _plans[professional.PlanCode] = professional;
        _plans[business.PlanCode] = business;
        _plans[enterprise.PlanCode] = enterprise;
    }

    // -------------------------------------------------------------------------
    // Tenant-Isolated Branding
    // -------------------------------------------------------------------------
    public override Task<TenantBrandingOptions?> GetTenantBrandingAsync(
        int tenantId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0) return Task.FromResult<TenantBrandingOptions?>(null);
        return Task.FromResult(_tenantBrandings.TryGetValue(tenantId, out var branding) ? branding : null);
    }

    public override async Task<EffectiveBrandingDto> SaveTenantBrandingAsync(
        int tenantId,
        TenantBrandingOptions options,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0) throw new ArgumentOutOfRangeException(nameof(tenantId));
        ArgumentNullException.ThrowIfNull(options);

        // Enforce strict tenant isolation: never allow payload to overwrite another tenant's record.
        var sanitized = new TenantBrandingOptions
        {
            TenantId = tenantId,
            OrganisationId = options.OrganisationId,
            DisplayName = options.DisplayName?.Trim(),
            Tagline = options.Tagline?.Trim(),
            LogoUrl = options.LogoUrl?.Trim(),
            DarkLogoUrl = options.DarkLogoUrl?.Trim(),
            CompactLogoUrl = options.CompactLogoUrl?.Trim(),
            FaviconUrl = options.FaviconUrl?.Trim(),
            PrimaryColor = options.PrimaryColor?.Trim(),
            SecondaryColor = options.SecondaryColor?.Trim(),
            AccentColor = options.AccentColor?.Trim(),
            SupportEmail = options.SupportEmail?.Trim(),
            SupportUrl = options.SupportUrl?.Trim(),
            CustomDomain = options.CustomDomain?.Trim(),
            ShowPoweredByPeopleAxis = options.ShowPoweredByPeopleAxis,
            UpdatedAtUtc = DateTime.UtcNow
        };

        _tenantBrandings[tenantId] = sanitized;
        return await ResolveForTenantAsync(tenantId, sanitized.OrganisationId, cancellationToken);
    }

    // -------------------------------------------------------------------------
    // Subscription Management
    // -------------------------------------------------------------------------
    public Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<SubscriptionPlanDto> list = _plans.Values
            .Where(p => includeInactive || p.IsActive)
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.Name)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<SubscriptionPlanDto> SavePlanAsync(
        SubscriptionPlanDto plan,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (string.IsNullOrWhiteSpace(plan.PlanCode))
            throw new ArgumentException("PlanCode is required.", nameof(plan));

        var code = plan.PlanCode.Trim().ToLowerInvariant();
        plan.PlanCode = code;
        if (plan.PlanId <= 0)
        {
            plan.PlanId = _plans.TryGetValue(code, out var existing)
                ? existing.PlanId
                : Interlocked.Increment(ref _nextPlanId);
        }

        _plans[code] = plan;
        return Task.FromResult(plan);
    }

    public Task<TenantSubscriptionDto?> GetTenantSubscriptionAsync(
        int tenantId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_subscriptions.TryGetValue(tenantId, out var sub) ? sub : null);
    }

    public decimal CalculateMonthlyRecurringAmount(
        SubscriptionPlanDto plan,
        BillingCycle cycle,
        int licensedSeats,
        decimal discountPercent)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var seats = Math.Max(0, licensedSeats);
        var clampedDiscount = Math.Clamp(discountPercent, 0m, 100m);

        decimal monthlyGross = plan.PricingModel switch
        {
            PricingModel.FlatRate => cycle == BillingCycle.Annual
                ? plan.AnnualBasePrice / 12m
                : plan.MonthlyBasePrice,
            PricingModel.PerEmployee or PricingModel.Tiered => cycle == BillingCycle.Annual
                ? (plan.AnnualBasePrice + (plan.PerEmployeeAnnualPrice * seats)) / 12m
                : plan.MonthlyBasePrice + (plan.PerEmployeeMonthlyPrice * seats),
            PricingModel.UsageBased => plan.MonthlyBasePrice,
            _ => 0m
        };

        var discounted = monthlyGross * (1m - (clampedDiscount / 100m));
        return Math.Round(discounted, 2, MidpointRounding.AwayFromZero);
    }

    public Task<TenantSubscriptionDto> AssignOrChangePlanAsync(
        int tenantId,
        string planCode,
        BillingCycle billingCycle,
        int licensedSeats,
        decimal discountPercent,
        string? promoCode,
        bool startAsTrial,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0) throw new ArgumentOutOfRangeException(nameof(tenantId));
        if (!_plans.TryGetValue(planCode.Trim().ToLowerInvariant(), out var plan))
            throw new InvalidOperationException($"Subscription plan '{planCode}' does not exist.");

        var now = DateTime.UtcNow;
        var mrr = startAsTrial ? 0m : CalculateMonthlyRecurringAmount(plan, billingCycle, licensedSeats, discountPercent);

        var subscription = new TenantSubscriptionDto
        {
            SubscriptionId = _subscriptions.TryGetValue(tenantId, out var existing)
                ? existing.SubscriptionId
                : Interlocked.Increment(ref _nextSubscriptionId),
            TenantId = tenantId,
            PlanId = plan.PlanId,
            PlanCode = plan.PlanCode,
            PlanName = plan.Name,
            Status = startAsTrial ? SubscriptionStatus.Trial : SubscriptionStatus.Active,
            BillingCycle = billingCycle,
            LicensedSeats = Math.Max(1, licensedSeats),
            DiscountPercent = Math.Clamp(discountPercent, 0m, 100m),
            PromoCode = string.IsNullOrWhiteSpace(promoCode) ? null : promoCode.Trim().ToUpperInvariant(),
            MonthlyRecurringAmount = mrr,
            CurrencyCode = plan.CurrencyCode,
            StartDateUtc = now,
            TrialEndsAtUtc = startAsTrial ? now.AddDays(plan.TrialDays) : null,
            CurrentPeriodEndUtc = billingCycle == BillingCycle.Annual ? now.AddYears(1) : now.AddMonths(1),
            GracePeriodEndsAtUtc = null,
            AutoRenew = true
        };

        _subscriptions[tenantId] = subscription;
        if (_tenants.TryGetValue(tenantId, out var tenant))
        {
            tenant.CurrentPlanCode = plan.PlanCode;
            tenant.CurrentPlanName = plan.Name;
            tenant.SubscriptionStatus = subscription.Status;
        }

        return Task.FromResult(subscription);
    }

    public Task<TenantSubscriptionDto> UpdateStatusAsync(
        int tenantId,
        SubscriptionStatus newStatus,
        string reason,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!_subscriptions.TryGetValue(tenantId, out var sub))
            throw new InvalidOperationException($"No subscription found for tenant {tenantId}.");

        sub.Status = newStatus;
        if (newStatus == SubscriptionStatus.GracePeriod && _plans.TryGetValue(sub.PlanCode, out var plan))
        {
            sub.GracePeriodEndsAtUtc = DateTime.UtcNow.AddDays(plan.GracePeriodDays);
        }

        if (_tenants.TryGetValue(tenantId, out var tenant))
        {
            tenant.SubscriptionStatus = newStatus;
            tenant.Status = newStatus == SubscriptionStatus.Suspended ? "Suspended" : "Active";
        }

        // Expiry or suspension never deletes customer data; it transitions access into controlled read-only mode.
        return Task.FromResult(sub);
    }

    // -------------------------------------------------------------------------
    // Feature Entitlement Engine (Subscription + Permission Dual-Check)
    // -------------------------------------------------------------------------
    public void SetTenantFeatureOverride(int tenantId, string featureKey, bool isEnabled)
    {
        _featureOverrides[(tenantId, featureKey.Trim().ToLowerInvariant())] = isEnabled;
    }

    public Task<FeatureEntitlementResult> EvaluateAsync(
        int tenantId,
        string featureKey,
        bool userHasPermission,
        CancellationToken cancellationToken = default)
    {
        var key = featureKey.Trim().ToLowerInvariant();
        if (!_subscriptions.TryGetValue(tenantId, out var subscription))
        {
            return Task.FromResult(new FeatureEntitlementResult
            {
                FeatureKey = key,
                IsEntitled = false,
                IsSubscriptionEnabled = false,
                HasUserPermission = userHasPermission,
                IsReadOnlyMode = false,
                DenialReason = "No active subscription is assigned to this tenant.",
                RequiredPlanCode = FindMinimumPlanForFeature(key)
            });
        }

        var isReadOnly = subscription.IsReadOnlyDueToExpiry;
        bool planAllows = false;

        if (_featureOverrides.TryGetValue((tenantId, key), out var overrideEnabled))
        {
            planAllows = overrideEnabled;
        }
        else if (_plans.TryGetValue(subscription.PlanCode, out var plan))
        {
            planAllows = plan.Features.Any(f =>
                f.FeatureKey.Equals(key, StringComparison.OrdinalIgnoreCase) && f.IsEnabled);
        }

        var subscriptionActive = subscription.Status is SubscriptionStatus.Active
            or SubscriptionStatus.Trial
            or SubscriptionStatus.GracePeriod;

        var isSubscriptionEnabled = planAllows && subscriptionActive;
        var isEntitled = isSubscriptionEnabled && userHasPermission;

        string? denialReason = null;
        if (!subscriptionActive)
        {
            denialReason = $"Subscription is {subscription.Status}. Workspace is in controlled read-only mode; customer data is preserved.";
        }
        else if (!planAllows)
        {
            denialReason = $"Feature '{key}' is not included in the current '{subscription.PlanName}' plan.";
        }
        else if (!userHasPermission)
        {
            denialReason = "Your user role does not have permission to access this feature.";
        }

        return Task.FromResult(new FeatureEntitlementResult
        {
            FeatureKey = key,
            IsEntitled = isEntitled,
            IsSubscriptionEnabled = isSubscriptionEnabled,
            HasUserPermission = userHasPermission,
            IsReadOnlyMode = isReadOnly,
            DenialReason = denialReason,
            RequiredPlanCode = planAllows ? null : FindMinimumPlanForFeature(key)
        });
    }

    public async Task<IReadOnlyDictionary<string, FeatureEntitlementResult>> EvaluateAllAsync(
        int tenantId,
        Func<string, bool> permissionEvaluator,
        CancellationToken cancellationToken = default)
    {
        var results = new Dictionary<string, FeatureEntitlementResult>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in FeatureKeys.All)
        {
            results[key] = await EvaluateAsync(tenantId, key, permissionEvaluator(key), cancellationToken);
        }
        return results;
    }

    private string? FindMinimumPlanForFeature(string featureKey)
    {
        return _plans.Values
            .Where(p => p.IsActive && p.Features.Any(f => f.FeatureKey.Equals(featureKey, StringComparison.OrdinalIgnoreCase) && f.IsEnabled))
            .OrderBy(p => p.DisplayOrder)
            .Select(p => p.PlanCode)
            .FirstOrDefault();
    }

    // -------------------------------------------------------------------------
    // Usage Metering & Tenant Limits
    // -------------------------------------------------------------------------
    public Task RecordUsageAsync(
        int tenantId,
        string metricKey,
        decimal quantity,
        string? referenceKey = null,
        CancellationToken cancellationToken = default)
    {
        _usageRecords.Add(new UsageRecordDto
        {
            UsageRecordId = Interlocked.Increment(ref _nextUsageId),
            TenantId = tenantId,
            MetricKey = metricKey.Trim().ToLowerInvariant(),
            Quantity = quantity,
            ReferenceKey = referenceKey,
            RecordedAtUtc = DateTime.UtcNow
        });
        return Task.CompletedTask;
    }

    public Task<decimal> GetPeriodUsageAsync(
        int tenantId,
        string metricKey,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var key = metricKey.Trim().ToLowerInvariant();
        var sum = _usageRecords
            .Where(r => r.TenantId == tenantId && r.MetricKey == key && r.RecordedAtUtc >= fromUtc && r.RecordedAtUtc <= toUtc)
            .Sum(r => r.Quantity);
        return Task.FromResult(sum);
    }

    public Task<TenantLimitCheckResult> CheckEmployeeLimitAsync(
        int tenantId,
        int currentActiveEmployees,
        CancellationToken cancellationToken = default)
    {
        if (!_subscriptions.TryGetValue(tenantId, out var sub) || !_plans.TryGetValue(sub.PlanCode, out var plan))
        {
            return Task.FromResult(new TenantLimitCheckResult
            {
                LimitName = "ActiveEmployees",
                CurrentUsage = currentActiveEmployees,
                AllowedLimit = 0,
                Message = "No active subscription found."
            });
        }

        var effectiveLimit = plan.MaxEmployees > 0
            ? Math.Min(plan.MaxEmployees, sub.LicensedSeats > 0 ? sub.LicensedSeats : plan.MaxEmployees)
            : sub.LicensedSeats;

        return Task.FromResult(new TenantLimitCheckResult
        {
            LimitName = "ActiveEmployees",
            CurrentUsage = currentActiveEmployees,
            AllowedLimit = effectiveLimit,
            Message = effectiveLimit > 0 && currentActiveEmployees >= effectiveLimit
                ? $"Employee limit ({effectiveLimit}) reached for {plan.Name}. Upgrade plan or add seats."
                : null
        });
    }

    public Task<TenantLimitCheckResult> CheckOrganisationLimitAsync(
        int tenantId,
        int currentOrganisationCount,
        CancellationToken cancellationToken = default)
    {
        if (!_subscriptions.TryGetValue(tenantId, out var sub) || !_plans.TryGetValue(sub.PlanCode, out var plan))
        {
            return Task.FromResult(new TenantLimitCheckResult
            {
                LimitName = "Organisations",
                CurrentUsage = currentOrganisationCount,
                AllowedLimit = 1,
                Message = "No active subscription found."
            });
        }

        return Task.FromResult(new TenantLimitCheckResult
        {
            LimitName = "Organisations",
            CurrentUsage = currentOrganisationCount,
            AllowedLimit = plan.MaxOrganisations,
            Message = plan.MaxOrganisations > 0 && currentOrganisationCount >= plan.MaxOrganisations
                ? $"Organisation limit ({plan.MaxOrganisations}) reached for {plan.Name}. Upgrade to Business or Enterprise for multi-organisation support."
                : null
        });
    }

    // -------------------------------------------------------------------------
    // Resumable 14-Step Tenant Onboarding
    // -------------------------------------------------------------------------
    public Task<TenantOnboardingSessionDto> StartOrResumeAsync(
        Guid? sessionId,
        string? adminEmail,
        CancellationToken cancellationToken = default)
    {
        if (sessionId.HasValue && _onboardingSessions.TryGetValue(sessionId.Value, out var existing))
        {
            return Task.FromResult(existing);
        }

        var session = new TenantOnboardingSessionDto
        {
            SessionId = sessionId ?? Guid.NewGuid(),
            AdminEmail = adminEmail?.Trim() ?? "",
            CurrentStep = 1,
            TotalSteps = 14,
            Status = "InProgress",
            UpdatedAtUtc = DateTime.UtcNow
        };
        _onboardingSessions[session.SessionId] = session;
        return Task.FromResult(session);
    }

    public Task<TenantOnboardingSessionDto> SaveStepAsync(
        TenantOnboardingSessionDto session,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.CurrentStep = Math.Clamp(session.CurrentStep, 1, 14);
        session.UpdatedAtUtc = DateTime.UtcNow;
        _onboardingSessions[session.SessionId] = session;
        return Task.FromResult(session);
    }

    public async Task<TenantOnboardingSessionDto> ActivateTenantAsync(
        Guid sessionId,
        bool paymentVerifiedOrManuallyApproved,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!_onboardingSessions.TryGetValue(sessionId, out var session))
            throw new InvalidOperationException("Onboarding session not found.");

        if (string.IsNullOrWhiteSpace(session.CompanyName))
            throw new InvalidOperationException("Company name is required before activating a tenant.");

        var planCode = string.IsNullOrWhiteSpace(session.SelectedPlanCode) ? "essentials" : session.SelectedPlanCode.Trim().ToLowerInvariant();
        if (!_plans.TryGetValue(planCode, out var plan))
            throw new InvalidOperationException($"Selected plan '{planCode}' is invalid.");

        var isTrialEligible = plan.TrialDays > 0 && !paymentVerifiedOrManuallyApproved;
        // Paid activation without trial requires verified payment or authorised manual approval.
        if (!isTrialEligible && !paymentVerifiedOrManuallyApproved)
        {
            session.Status = "AwaitingPaymentApproval";
            session.UpdatedAtUtc = DateTime.UtcNow;
            return session;
        }

        var tenantId = Interlocked.Increment(ref _nextTenantId);
        var slug = new string(session.CompanyName.ToLowerInvariant().Where(char.IsLetterOrDigit).Take(12).ToArray());
        var tenant = new TenantDto
        {
            TenantId = tenantId,
            TenantCode = $"{(string.IsNullOrEmpty(slug) ? "tenant" : slug)}-{tenantId}",
            Name = session.CompanyName.Trim(),
            CountryCode = session.CountryCode,
            JurisdictionProfile = session.JurisdictionProfile,
            TimeZoneId = session.TimeZoneId,
            CurrencyCode = session.CurrencyCode,
            Status = "Active",
            OrganisationCount = 1,
            ActiveEmployeeCount = 0,
            CreatedAtUtc = DateTime.UtcNow
        };
        _tenants[tenantId] = tenant;

        await AssignOrChangePlanAsync(
            tenantId,
            planCode,
            session.BillingCycle,
            Math.Max(1, session.EstimatedEmployees),
            discountPercent: 0m,
            promoCode: null,
            startAsTrial: !paymentVerifiedOrManuallyApproved,
            actorUserId: actorUserId,
            cancellationToken: cancellationToken);

        session.CurrentStep = 14;
        session.Status = "Activated";
        session.ProvisionedTenantId = tenantId;
        session.UpdatedAtUtc = DateTime.UtcNow;
        return session;
    }

    // -------------------------------------------------------------------------
    // Platform Administration & Audited Support Access
    // -------------------------------------------------------------------------
    public Task<PlatformDashboardMetricsDto> GetDashboardMetricsAsync(CancellationToken cancellationToken = default)
    {
        var tenants = _tenants.Values.ToList();
        var subs = _subscriptions.Values.ToList();
        var invoices = _invoices.Values.ToList();

        var activeSubs = subs.Where(s => s.Status == SubscriptionStatus.Active).ToList();
        var trialSubs = subs.Where(s => s.Status == SubscriptionStatus.Trial).ToList();
        var churnedSubs = subs.Count(s => s.Status is SubscriptionStatus.Cancelled or SubscriptionStatus.Expired);
        var totalSubBase = subs.Count;

        var mrr = activeSubs.Sum(s => s.MonthlyRecurringAmount);
        var outstanding = invoices.Where(i => i.Status is InvoiceStatus.Issued or InvoiceStatus.PartiallyPaid or InvoiceStatus.Overdue).ToList();

        var metrics = new PlatformDashboardMetricsDto
        {
            TotalTenants = tenants.Count,
            ActiveSubscriptions = activeSubs.Count,
            TrialSubscriptions = trialSubs.Count,
            SuspendedTenants = tenants.Count(t => t.Status.Equals("Suspended", StringComparison.OrdinalIgnoreCase)),
            MonthlyRecurringRevenue = Math.Round(mrr, 2),
            AnnualRecurringRevenue = Math.Round(mrr * 12m, 2),
            ActiveLicensedEmployees = activeSubs.Sum(s => s.LicensedSeats) + trialSubs.Sum(s => s.LicensedSeats),
            ChurnRatePercent = totalSubBase == 0 ? 0m : Math.Round((decimal)churnedSubs / totalSubBase * 100m, 2),
            OutstandingInvoicesCount = outstanding.Count,
            OutstandingInvoicesAmount = Math.Round(outstanding.Sum(i => i.TotalAmount - i.AmountPaid), 2),
            NewTenantsLast30Days = tenants.Count(t => t.CreatedAtUtc >= DateTime.UtcNow.AddDays(-30)),
            ReportingCurrency = "USD"
        };

        return Task.FromResult(metrics);
    }

    public Task<IReadOnlyList<TenantDto>> ListTenantsAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TenantDto> result = _tenants.Values.OrderByDescending(t => t.CreatedAtUtc).ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<InvoiceDto>> ListInvoicesAsync(int? tenantId = null, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<InvoiceDto> result = _invoices.Values
            .Where(i => !tenantId.HasValue || i.TenantId == tenantId.Value)
            .OrderByDescending(i => i.IssuedAtUtc)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<InvoiceDto> CreateManualInvoiceAsync(
        int tenantId,
        decimal amount,
        string currencyCode,
        int dueDays,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0) throw new ArgumentOutOfRangeException(nameof(tenantId));
        if (amount <= 0m) throw new ArgumentOutOfRangeException(nameof(amount));

        var id = Interlocked.Increment(ref _nextInvoiceId);
        var now = DateTime.UtcNow;
        var invoice = new InvoiceDto
        {
            InvoiceId = id,
            TenantId = tenantId,
            InvoiceNumber = $"PA-{now:yyyyMM}-{id}",
            Status = InvoiceStatus.Issued,
            CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "USD" : currencyCode.Trim().ToUpperInvariant(),
            SubtotalAmount = amount,
            DiscountAmount = 0m,
            TaxAmount = 0m,
            TotalAmount = amount,
            AmountPaid = 0m,
            IssuedAtUtc = now,
            DueAtUtc = now.AddDays(Math.Max(1, dueDays)),
            PaymentMethod = "ManualBankTransfer"
        };

        _invoices[id] = invoice;
        return Task.FromResult(invoice);
    }

    public Task<InvoiceDto> MarkInvoicePaidAsync(
        int invoiceId,
        string bankTransferReference,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!_invoices.TryGetValue(invoiceId, out var invoice))
            throw new InvalidOperationException($"Invoice {invoiceId} not found.");

        invoice.AmountPaid = invoice.TotalAmount;
        invoice.Status = InvoiceStatus.Paid;
        invoice.PaidAtUtc = DateTime.UtcNow;
        return Task.FromResult(invoice);
    }

    public Task<PlatformSupportAccessGrantDto> GrantSupportAccessAsync(
        int tenantId,
        int platformAdminUserId,
        string reason,
        int durationMinutes,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0) throw new ArgumentOutOfRangeException(nameof(tenantId));
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Audit reason is required for support access.", nameof(reason));

        var clampedMinutes = Math.Clamp(durationMinutes, 15, 240); // Maximum 4 hours per audited grant
        var id = Interlocked.Increment(ref _nextGrantId);
        var now = DateTime.UtcNow;
        var tenantName = _tenants.TryGetValue(tenantId, out var tenant) ? tenant.Name : $"Tenant #{tenantId}";

        var grant = new PlatformSupportAccessGrantDto
        {
            GrantId = id,
            TenantId = tenantId,
            TenantName = tenantName,
            PlatformAdminUserId = platformAdminUserId,
            Reason = reason.Trim(),
            GrantedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(clampedMinutes),
            IsRevoked = false
        };

        _supportGrants[id] = grant;
        return Task.FromResult(grant);
    }

    public Task<IReadOnlyList<PlatformSupportAccessGrantDto>> ListSupportAccessGrantsAsync(
        int? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PlatformSupportAccessGrantDto> list = _supportGrants.Values
            .Where(g => !tenantId.HasValue || g.TenantId == tenantId.Value)
            .OrderByDescending(g => g.GrantedAtUtc)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<bool> HasActiveSupportAccessAsync(
        int tenantId,
        int platformAdminUserId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var active = _supportGrants.Values.Any(g =>
            g.TenantId == tenantId &&
            g.PlatformAdminUserId == platformAdminUserId &&
            !g.IsRevoked &&
            g.ExpiresAtUtc >= now);
        return Task.FromResult(active);
    }
}
