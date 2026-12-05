using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using HRM.Application.Contracts.Pages;
using HRM.Application.Features.Payroll;
using HRM.DTOs;
using HRM.Models;
using HRM.Models.Payroll;
using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRM.Services.Payroll;

public sealed class EnterprisePayrollService : IEnterprisePayroll
{
    private readonly IDbContextFactory<HrmTeContext> _factory;
    private readonly IUserAccessService _access;
    private readonly IPayrollQueueService _queueService;
    private readonly IPayrollApprovalService _approvalService;
    private readonly IPayrollProcessor _processor;
    private readonly IPayrollPaymentService _paymentService;
    private readonly IPayslipService _payslipService;
    private readonly ILogger<EnterprisePayrollService> _logger;
    private readonly HRM.ActivityLogs.Abstractions.IActivityLogService? _activityLogs;
    private readonly IHttpContextAccessor? _http;

    public EnterprisePayrollService(
        IDbContextFactory<HrmTeContext> factory,
        IUserAccessService access,
        IPayrollQueueService queueService,
        IPayrollApprovalService approvalService,
        IPayrollProcessor processor,
        IPayrollPaymentService paymentService,
        IPayslipService payslipService,
        ILogger<EnterprisePayrollService> logger,
        HRM.ActivityLogs.Abstractions.IActivityLogService? activityLogs = null,
        IHttpContextAccessor? http = null)
    {
        _factory = factory;
        _access = access;
        _queueService = queueService;
        _approvalService = approvalService;
        _processor = processor;
        _paymentService = paymentService;
        _payslipService = payslipService;
        _logger = logger;
        _activityLogs = activityLogs;
        _http = http;
    }

    private int? SelectedOrganisationFromRequest()
    {
        var raw = _http?.HttpContext?.Request.Headers[PayrollOrganisationHeader.Name].FirstOrDefault();
        return int.TryParse(raw, out var id) && id > 0 ? id : null;
    }

    private async Task<(int orgId, int userId, int individualId, bool isSuper)> RequireOrgScopeAsync(string? permission = "Payroll.View")
    {
        var actor = await _access.RequireContextAsync();
        if (permission != null && !actor.IsSuperAdministrator &&
            !await _access.HasPermissionAsync("Admin") && !await _access.HasPermissionAsync("Payroll.Manage") &&
            !await _access.HasPermissionAsync(permission))
            throw new UnauthorizedAccessException($"Payroll permission required: {permission}.");

        // Payroll may be managed for a selected organisation. The UI sends the selection
        // through a payroll-only request header so every payroll call shares one tenant.
        var requestedOrganisationId = SelectedOrganisationFromRequest();
        int org;
        if (requestedOrganisationId is > 0)
        {
            if (!actor.IsSuperAdministrator && !await _access.HasOrganisationAccessAsync(requestedOrganisationId.Value))
                throw new UnauthorizedAccessException("You do not have access to the selected organisation.");

            await using var selectedDb = await _factory.CreateDbContextAsync();
            var exists = await selectedDb.Organisations
                .AsNoTracking()
                .AnyAsync(o => o.BusinessEntityID == requestedOrganisationId.Value);
            if (!exists)
                throw new UnauthorizedAccessException("The selected organisation was not found.");

            org = requestedOrganisationId.Value;
        }
        else
        {
            try
            {
                org = await _access.GetCurrentOrganisationIdAsync();
            }
            catch
            {
                org = actor.Organisation?.OrganisationBusinessEntityId
                      ?? actor.ActiveJob?.OrganisationId
                      ?? 0;
            }

            if (org <= 0 && actor.IsSuperAdministrator)
            {
                await using var db = await _factory.CreateDbContextAsync();
                org = await db.Organisations.Select(o => o.BusinessEntityID).FirstOrDefaultAsync();
            }

            if (org <= 0 || (!actor.IsSuperAdministrator && !await _access.HasOrganisationAccessAsync(org)))
                throw new UnauthorizedAccessException("Select your current organisation.");
        }

        return (org, actor.UserId, actor.IndividualId, actor.IsSuperAdministrator);
    }

    public async Task<List<PayrollOrganisationOption>> GetOrganisationOptionsAsync()
    {
        var actor = await _access.RequireContextAsync();
        if (!actor.IsSuperAdministrator &&
            !await _access.HasPermissionAsync("Admin") &&
            !await _access.HasPermissionAsync("Payroll.Manage") &&
            !await _access.HasPermissionAsync("Payroll.View"))
            throw new UnauthorizedAccessException("Payroll permission required: Payroll.View.");

        await using var db = await _factory.CreateDbContextAsync();

        var currentOrganisationId = 0;
        try { currentOrganisationId = await _access.GetCurrentOrganisationIdAsync(); }
        catch { }

        if (actor.IsSuperAdministrator)
        {
            var allOrganisations = await db.Organisations
                .AsNoTracking()
                .Select(o => new PayrollOrganisationOption(
                    o.BusinessEntityID,
                    o.OrganisationName ?? "Unknown organisation"))
                .ToListAsync();

            return allOrganisations
                .OrderBy(o => o.OrganisationId == currentOrganisationId ? 0 : 1)
                .ThenBy(o => o.OrganisationName)
                .ToList();
        }

        var accessibleIds = actor.OrganisationAccess
            .Select(a => a.BusinessEntityID)
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        if (accessibleIds.Count == 0 && currentOrganisationId > 0)
            accessibleIds.Add(currentOrganisationId);

        if (accessibleIds.Count == 0)
            return [];

        var organisations = await db.Organisations
            .AsNoTracking()
            .Where(o => accessibleIds.Contains(o.BusinessEntityID))
            .Select(o => new PayrollOrganisationOption(
                o.BusinessEntityID,
                o.OrganisationName ?? "Unknown organisation"))
            .ToListAsync();

        return organisations
            .OrderBy(o => o.OrganisationId == currentOrganisationId ? 0 : 1)
            .ThenBy(o => o.OrganisationName)
            .ToList();
    }

    public async Task<PayrollConfigurationDto> GetConfigurationAsync()
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var rules = await db.CalculationRules
            .AsNoTracking()
            .Where(r => r.OrganisationId == orgId && r.IsActive)
            .ToListAsync();

        var eeRule = rules.FirstOrDefault(r => r.RuleCode == "PENSION_EE");
        var erRule = rules.FirstOrDefault(r => r.RuleCode == "PENSION_ER");
        var otRule = rules.FirstOrDefault(r => r.RuleCode == "OT_STANDARD");
        var periodSettingsRule = rules.FirstOrDefault(r => r.RuleCode == "PERIOD_SETTINGS");

        int defPaymentDay = 28;
        int attCutoffDay = 20;
        int adjCutoffDay = 22;

        if (periodSettingsRule?.ConfigurationJson != null)
        {
            try
            {
                using var doc = JsonDocument.Parse(periodSettingsRule.ConfigurationJson);
                if (doc.RootElement.TryGetProperty("DefaultPaymentDay", out var pDay)) defPaymentDay = pDay.GetInt32();
                if (doc.RootElement.TryGetProperty("AttendanceCutoffDay", out var aDay)) attCutoffDay = aDay.GetInt32();
                if (doc.RootElement.TryGetProperty("AdjustmentCutoffDay", out var jDay)) adjCutoffDay = jDay.GetInt32();
            }
            catch { }
        }

        var policy = PayrollStatutoryPolicyLoader.FromRules(rules);
        var frameworkNames = await db.PositionFrameworks.AsNoTracking()
            .Where(f => f.IsActive).ToDictionaryAsync(f => f.FrameworkId, f => f.Name);
        var attendancePositionRows = await db.Positions.AsNoTracking()
            .Where(p => p.IsActive != false && p.OrganisationId == orgId)
            .OrderBy(p => p.Name).Select(p => new { p.PositionId, p.PositionFrameworkId, p.Name }).ToListAsync();
        var attendancePositions = attendancePositionRows
            .Select(p => new PayrollLookupOption(p.PositionId, p.PositionId.ToString(), p.Name,
                p.PositionFrameworkId.HasValue && frameworkNames.TryGetValue(p.PositionFrameworkId.Value, out var framework) ? framework : "No framework"))
            .ToList();
        var leaveTypes = await db.LeaveTypes.AsNoTracking()
            .Where(l => l.IsActive && (l.IsGlobal || l.OrganisationId == orgId))
            .OrderBy(l => l.Name).Select(l => new PayrollLookupOption(l.LeaveTypeId, l.Code, l.Name, null)).ToListAsync();

        return new PayrollConfigurationDto(
            EmployeePensionPercentage: eeRule?.PercentageValue ?? 7.0m,
            EmployerPensionPercentage: erRule?.PercentageValue ?? 7.0m,
            OvertimeMultiplier: otRule?.PercentageValue ?? 1.25m,
            DefaultPaymentDay: defPaymentDay,
            AttendanceCutoffDay: attCutoffDay,
            AdjustmentCutoffDay: adjCutoffDay,
            HolidayOvertimeMultiplier: policy.HolidayOvertimeMultiplier,
            OvertimeHourlyDivisor: policy.OvertimeHourlyDivisor,
            AllowancesArePensionable: policy.AllowancesArePensionable,
            PensionablePayComponents: (policy.PensionablePayComponents ?? ["BasicSalary"]).ToList(),
            PensionMaldiviansOnly: policy.PensionMaldiviansOnly,
            PensionMinAge: policy.PensionMinAge,
            PensionMaxAge: policy.PensionMaxAge,
            MinimumWageMonthly: policy.MinimumWageMonthly,
            MaxDeductionPercentage: policy.MaxDeductionPercentage,
            RamadanAllowanceAmount: policy.RamadanAllowanceAmount,
            UnpaidLeaveDivisorMode: policy.UnpaidLeaveDivisorMode,
            RequireBankAccountForPayment: policy.RequireBankAccountForPayment,
            DefaultCurrencyCode: policy.DefaultCurrencyCode,
            TaxBrackets: (policy.TaxBrackets ?? PayrollStatutoryPolicy.MaldivesDefaultTaxBrackets).ToList(),
            EmploymentSector: policy.EmploymentSector,
            MinimumWageMaldiviansOnly: policy.MinimumWageMaldiviansOnly,
            EmployeeTaxProfiles: policy.EmployeeTaxProfiles?.ToList(),
            GratuityDaysPerYear: policy.GratuityDaysPerYear,
            DeductAttendanceAllowanceOnLeave: policy.DeductAttendanceAllowanceOnLeave,
            AttendanceAllowancePositionIds: string.Join(", ", policy.AttendanceAllowancePositionIds ?? []),
            AttendanceAllowanceLeaveTypeCodes: string.Join(", ", policy.AttendanceAllowanceLeaveTypeCodes ?? []),
            AttendanceAllowanceTypeNames: string.Join(", ", policy.AttendanceAllowanceTypeNames ?? ["Attendance Allowance"]),
            DeductServiceAllowanceOnSickLeave: policy.DeductServiceAllowanceOnSickLeave,
            ServiceAllowanceLeaveTypeCodes: string.Join(", ", policy.ServiceAllowanceLeaveTypeCodes ?? ["SICK"]),
            ServiceAllowanceTypeNames: string.Join(", ", policy.ServiceAllowanceTypeNames ?? ["Service Allowance"]),
            AttendanceAllowancePositionOptions: attendancePositions,
            LeaveTypeOptions: leaveTypes
        );
    }

    public async Task<ServiceResult> SaveConfigurationAsync(UpdatePayrollConfigurationInput input)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync("Payroll.Configure");
        await using var db = await _factory.CreateDbContextAsync();

        if (input.EmployeePensionPercentage < 0 || input.EmployeePensionPercentage > 50)
            return ServiceResult.Fail("Employee pension percentage must be between 0% and 50%.");

        if (input.EmployerPensionPercentage < 0 || input.EmployerPensionPercentage > 50)
            return ServiceResult.Fail("Employer pension percentage must be between 0% and 50%.");

        if (input.OvertimeMultiplier < 1.0m || input.OvertimeMultiplier > 5.0m)
            return ServiceResult.Fail("Overtime rate multiplier must be between 1.0 and 5.0.");

        if (input.HolidayOvertimeMultiplier < 1.0m || input.HolidayOvertimeMultiplier > 5.0m)
            return ServiceResult.Fail("Friday / holiday overtime multiplier must be between 1.0 and 5.0.");

        if (input.OvertimeHourlyDivisor < 100m || input.OvertimeHourlyDivisor > 360m)
            return ServiceResult.Fail("Overtime monthly hourly divisor must be between 100 and 360.");

        if (input.PensionMinAge < 14 || input.PensionMaxAge <= input.PensionMinAge || input.PensionMaxAge > 100)
            return ServiceResult.Fail("Pension age range is invalid.");

        if (input.MinimumWageMonthly < 0 || input.RamadanAllowanceAmount < 0 || input.MaxDeductionPercentage < 0 || input.MaxDeductionPercentage > 100)
            return ServiceResult.Fail("Statutory wage, Ramadan allowance, or deduction percentage values are out of range.");

        if (input.GratuityDaysPerYear < 0 || input.GratuityDaysPerYear > 365)
            return ServiceResult.Fail("Gratuity days per service year must be between 0 and 365.");

        var pensionablePayComponents = (input.PensionablePayComponents ?? ["BasicSalary"])
            .Where(value => value is "BasicSalary" or "JobAllowance" or "Step")
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (pensionablePayComponents.Count == 0)
            return ServiceResult.Fail("Select at least one pensionable New Pay Framework component.");

        var normalizedBrackets = (input.TaxBrackets is { Count: > 0 } ? input.TaxBrackets : PayrollStatutoryPolicy.MaldivesDefaultTaxBrackets.ToList())
            .OrderBy(b => b.MinAmount)
            .ToList();
        var validationPolicy = new PayrollStatutoryPolicy(
            EmployeePensionRate: input.EmployeePensionPercentage / 100m,
            EmployerPensionRate: input.EmployerPensionPercentage / 100m,
            PensionMinAge: input.PensionMinAge, PensionMaxAge: input.PensionMaxAge,
            NormalOvertimeMultiplier: input.OvertimeMultiplier, HolidayOvertimeMultiplier: input.HolidayOvertimeMultiplier,
            UnpaidLeaveDivisorMode: input.UnpaidLeaveDivisorMode,
            DefaultCurrencyCode: input.DefaultCurrencyCode.Trim().ToUpperInvariant(),
            TaxBrackets: normalizedBrackets, EmploymentSector: input.EmploymentSector);
        var policyError = MaldivesPayrollRules.ValidatePolicy(validationPolicy);
        if (policyError != null) return ServiceResult.Fail(policyError);
        var attendancePositionIds = SplitConfigurationIds(input.AttendanceAllowancePositionIds);
        if (attendancePositionIds.Count > 0)
        {
            var validPositionIds = await db.Positions.AsNoTracking()
                .Where(p => attendancePositionIds.Contains(p.PositionId) && p.IsActive != false && p.OrganisationId == orgId)
                .Select(p => p.PositionId).ToListAsync();
            if (validPositionIds.Count != attendancePositionIds.Count)
                return ServiceResult.Fail("One or more Attendance Allowance positions are invalid or outside this organisation.");
        }
        var profiles = input.EmployeeTaxProfiles ?? [];
        var staffIds = profiles.Select(p => p.IndividualId).Distinct().ToList();
        var orgStaffIds = await db.Jobs.Where(j => j.OrganisationID == orgId && staffIds.Contains(j.IndividualID))
            .Select(j => j.IndividualID).Distinct().ToListAsync();
        foreach (var profile in profiles)
        {
            if (!orgStaffIds.Contains(profile.IndividualId) || profile.EffectiveTo < profile.EffectiveFrom ||
                profile.TaxTreatment is not ("Primary" or "Secondary" or "MiraDirection") ||
                profile.AccountingPeriodDays is < 1 or > 365 || profile.OpeningTaxableRemuneration < 0 ||
                profile.OpeningTaxWithheld < 0 || profile.MonthlyTaxableNonCashBenefits < 0 ||
                profile.RegularMonthlyTaxableRemuneration < 0 || profile.EstimatedAnnualTaxableRemuneration < 0)
                return ServiceResult.Fail("Employee tax declaration contains an invalid employee, date, treatment or amount.");
            if (string.IsNullOrWhiteSpace(profile.AuthorityReference))
                return ServiceResult.Fail("Employee tax declarations require an evidence / MIRA direction reference.");
            if ((profile.OpeningTaxableRemuneration > 0 || profile.OpeningTaxWithheld > 0) && !profile.OpeningBalanceThrough.HasValue)
                return ServiceResult.Fail("Opening tax balances require a balance-through date.");
            if (profile.OpeningBalanceThrough is DateOnly through && through.Day != DateTime.DaysInMonth(through.Year, through.Month))
                return ServiceResult.Fail("Opening tax balances must end on the last day of a calendar month.");
            if (profile.TaxTreatment == "MiraDirection" && (profile.DirectedTaxBrackets == null || MaldivesPayrollRules.ValidateBrackets(profile.DirectedTaxBrackets) != null))
                return ServiceResult.Fail("A MIRA direction requires complete, valid tax brackets.");
        }
        if (profiles.GroupBy(p => p.IndividualId).Any(g => g.OrderBy(p => p.EffectiveFrom)
            .Zip(g.OrderBy(p => p.EffectiveFrom).Skip(1), (a, b) => !a.EffectiveTo.HasValue || a.EffectiveTo >= b.EffectiveFrom).Any(overlap => overlap)))
            return ServiceResult.Fail("Tax declarations for the same employee must not overlap.");
        if (normalizedBrackets.Any(b => b.MinAmount < 0 || (b.MaxAmount.HasValue && b.MaxAmount.Value <= b.MinAmount) || b.RatePercentage < 0 || b.RatePercentage > 100))
            return ServiceResult.Fail("One or more income tax brackets have invalid thresholds or rates.");

        var rules = await db.CalculationRules
            .Where(r => r.OrganisationId == orgId)
            .ToListAsync();

        // 1. Employee Pension
        var eeRule = rules.FirstOrDefault(r => r.RuleCode == "PENSION_EE");
        if (eeRule == null)
        {
            eeRule = new CalculationRule
            {
                OrganisationId = orgId,
                RuleCode = "PENSION_EE",
                RuleName = "Employee Pension Contribution",
                RuleType = "Pension",
                EffectiveFrom = new DateOnly(2020, 1, 1),
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.CalculationRules.Add(eeRule);
        }
        eeRule.PercentageValue = input.EmployeePensionPercentage;
        eeRule.IsActive = true;

        // 2. Employer Pension
        var erRule = rules.FirstOrDefault(r => r.RuleCode == "PENSION_ER");
        if (erRule == null)
        {
            erRule = new CalculationRule
            {
                OrganisationId = orgId,
                RuleCode = "PENSION_ER",
                RuleName = "Employer Pension Contribution",
                RuleType = "Pension",
                EffectiveFrom = new DateOnly(2020, 1, 1),
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.CalculationRules.Add(erRule);
        }
        erRule.PercentageValue = input.EmployerPensionPercentage;
        erRule.IsActive = true;

        // 3. Overtime Multiplier
        var otRule = rules.FirstOrDefault(r => r.RuleCode == "OT_STANDARD");
        if (otRule == null)
        {
            otRule = new CalculationRule
            {
                OrganisationId = orgId,
                RuleCode = "OT_STANDARD",
                RuleName = "Standard Overtime Multiplier",
                RuleType = "Overtime",
                EffectiveFrom = new DateOnly(2020, 1, 1),
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.CalculationRules.Add(otRule);
        }
        otRule.PercentageValue = input.OvertimeMultiplier;
        otRule.IsActive = true;

        // 4. Period Cutoffs Configuration
        var periodSettingsRule = rules.FirstOrDefault(r => r.RuleCode == "PERIOD_SETTINGS");
        if (periodSettingsRule == null)
        {
            periodSettingsRule = new CalculationRule
            {
                OrganisationId = orgId,
                RuleCode = "PERIOD_SETTINGS",
                RuleName = "Default Period Cutoff Days",
                RuleType = "PeriodDefaults",
                EffectiveFrom = new DateOnly(2020, 1, 1),
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.CalculationRules.Add(periodSettingsRule);
        }
        periodSettingsRule.ConfigurationJson = JsonSerializer.Serialize(new
        {
            DefaultPaymentDay = Math.Clamp(input.DefaultPaymentDay, 1, 31),
            AttendanceCutoffDay = Math.Clamp(input.AttendanceCutoffDay, 1, 31),
            AdjustmentCutoffDay = Math.Clamp(input.AdjustmentCutoffDay, 1, 31)
        });
        periodSettingsRule.IsActive = true;

        // 5. Future-Resistant Statutory Policy (MIRA EWT Brackets, MRPS rules, CSC/Employment Act OT & Wage rules, MMA banking)
        var statutoryRule = rules.FirstOrDefault(r => r.RuleCode == PayrollStatutoryPolicyLoader.StatutoryRuleCode);
        if (statutoryRule == null)
        {
            statutoryRule = new CalculationRule
            {
                OrganisationId = orgId,
                RuleCode = PayrollStatutoryPolicyLoader.StatutoryRuleCode,
                RuleName = "Maldives Statutory Payroll Policy",
                RuleType = "StatutoryPolicy",
                EffectiveFrom = new DateOnly(2020, 1, 1),
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.CalculationRules.Add(statutoryRule);
        }
        statutoryRule.ConfigurationJson = JsonSerializer.Serialize(new PayrollStatutoryPolicyLoader.StoredStatutoryConfig
        {
            HolidayOvertimeMultiplier = input.HolidayOvertimeMultiplier,
            OvertimeHourlyDivisor = input.OvertimeHourlyDivisor,
            AllowancesArePensionable = input.AllowancesArePensionable,
            PensionablePayComponents = pensionablePayComponents,
            PensionMaldiviansOnly = input.PensionMaldiviansOnly,
            PensionMinAge = input.PensionMinAge,
            PensionMaxAge = input.PensionMaxAge,
            MinimumWageMonthly = input.MinimumWageMonthly,
            MaxDeductionPercentage = input.MaxDeductionPercentage,
            RamadanAllowanceAmount = input.RamadanAllowanceAmount,
            UnpaidLeaveDivisorMode = string.Equals(input.UnpaidLeaveDivisorMode, "Fixed30", StringComparison.OrdinalIgnoreCase) ? "Fixed30" : "CalendarDays",
            RequireBankAccountForPayment = input.RequireBankAccountForPayment,
            DefaultCurrencyCode = string.IsNullOrWhiteSpace(input.DefaultCurrencyCode) ? "MVR" : input.DefaultCurrencyCode.Trim().ToUpperInvariant(),
            TaxBrackets = normalizedBrackets,
            EmploymentSector = input.EmploymentSector,
            MinimumWageMaldiviansOnly = input.MinimumWageMaldiviansOnly,
            GratuityDaysPerYear = input.GratuityDaysPerYear,
            EmployeeTaxProfiles = profiles,
            DeductAttendanceAllowanceOnLeave = input.DeductAttendanceAllowanceOnLeave,
            AttendanceAllowancePositionIds = SplitConfigurationIds(input.AttendanceAllowancePositionIds),
            AttendanceAllowanceLeaveTypeCodes = SplitConfigurationList(input.AttendanceAllowanceLeaveTypeCodes),
            AttendanceAllowanceTypeNames = SplitConfigurationList(input.AttendanceAllowanceTypeNames),
            DeductServiceAllowanceOnSickLeave = input.DeductServiceAllowanceOnSickLeave,
            ServiceAllowanceLeaveTypeCodes = SplitConfigurationList(input.ServiceAllowanceLeaveTypeCodes),
            ServiceAllowanceTypeNames = SplitConfigurationList(input.ServiceAllowanceTypeNames)
        });
        statutoryRule.IsActive = true;

        db.PayrollAuditEvents.Add(new PayrollAuditEvent
        {
            OrganisationId = orgId,
            UserId = userId,
            ActionType = "UPDATE_CONFIG",
            Description = $"Updated payroll configuration: Employee Pension={input.EmployeePensionPercentage:F2}%, Employer Pension={input.EmployerPensionPercentage:F2}%, Overtime Multiplier={input.OvertimeMultiplier:F2}x",
            TimestampUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return ServiceResult.Ok("Payroll configurations saved successfully.");
    }

    public async Task<ServiceResult> UpdatePeriodDatesAsync(UpdatePayrollPeriodInput input)
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var period = await db.PayrollPeriods.SingleOrDefaultAsync(p => p.PayrollPeriodId == input.PayrollPeriodId && p.OrganisationId == orgId);
        if (period == null) return ServiceResult.Fail("Payroll period not found.");

        if (period.PeriodStatus == PayrollPeriodStatus.Locked)
            return ServiceResult.Fail("Cannot modify dates of a locked payroll period.");

        period.PeriodStartDate = input.StartDate;
        period.PeriodEndDate = input.EndDate;
        period.AttendanceCutoffDate = input.AttendanceCutoffDate;
        period.AdjustmentCutoffDate = input.AdjustmentCutoffDate;
        period.PaymentDate = input.PaymentDate;
        period.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return ServiceResult.Ok("Payroll period dates updated successfully.");
    }

    public async Task<List<PayrollPeriodRow>> GetPeriodsAsync(int? year = null)
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var query = db.PayrollPeriods.AsNoTracking().Where(p => p.OrganisationId == orgId);
        if (year.HasValue) query = query.Where(p => p.PeriodYear == year.Value);

        return await query
            .OrderByDescending(p => p.PeriodYear)
            .ThenByDescending(p => p.PeriodMonth)
            .Select(p => new PayrollPeriodRow(
                p.PayrollPeriodId,
                p.OrganisationId,
                p.PayrollGroupId,
                p.PeriodYear,
                p.PeriodMonth,
                p.PeriodStartDate,
                p.PeriodEndDate,
                p.AttendanceCutoffDate,
                p.AdjustmentCutoffDate,
                p.PaymentDate,
                (int)p.PeriodStatus,
                p.PayrollRuns.Count
            ))
            .ToListAsync();
    }

    public async Task<ServiceResult> CreatePeriodAsync(PayrollPeriodInput input)
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        bool exists = await db.PayrollPeriods.AnyAsync(p =>
            p.OrganisationId == orgId &&
            p.PeriodYear == input.Year &&
            p.PeriodMonth == input.Month &&
            p.PayrollGroupId == input.PayrollGroupId);

        if (exists)
        {
            return ServiceResult.Fail($"A payroll period for {input.Year}-{input.Month:D2} already exists for this group.");
        }

        var startDate = new DateOnly(input.Year, input.Month, 1);
        var endDate = startDate.AddMonths(1).AddDays(-1);

        var period = new PayrollPeriod
        {
            OrganisationId = orgId,
            PayrollGroupId = input.PayrollGroupId,
            PeriodYear = input.Year,
            PeriodMonth = input.Month,
            PeriodStartDate = input.StartDate ?? startDate,
            PeriodEndDate = input.EndDate ?? endDate,
            AttendanceCutoffDate = input.AttendanceCutoffDate ?? endDate,
            AdjustmentCutoffDate = input.AdjustmentCutoffDate ?? endDate,
            PaymentDate = input.PaymentDate ?? endDate,
            PeriodStatus = PayrollPeriodStatus.Open,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        db.PayrollPeriods.Add(period);
        await db.SaveChangesAsync();
        return ServiceResult.Ok("Payroll period created.");
    }

    public async Task<ServiceResult> UpdatePeriodStatusAsync(int periodId, int newStatus)
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var period = await db.PayrollPeriods.SingleOrDefaultAsync(p => p.PayrollPeriodId == periodId && p.OrganisationId == orgId);
        if (period == null) return ServiceResult.Fail("Payroll period not found.");

        period.PeriodStatus = (PayrollPeriodStatus)newStatus;
        period.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return ServiceResult.Ok("Period status updated.");
    }

    public async Task<List<PayrollRunSummaryRow>> GetRunsAsync(int? periodId = null)
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var query = db.PayrollRuns.AsNoTracking().Where(r => r.OrganisationId == orgId);
        if (periodId.HasValue) query = query.Where(r => r.PayrollPeriodId == periodId.Value);

        return await query
            .OrderByDescending(r => r.PayrollRunId)
            .Select(r => new PayrollRunSummaryRow(
                r.PayrollRunId,
                r.OrganisationId,
                r.PayrollPeriodId,
                (int)r.RunType,
                (int)r.Status,
                r.Title,
                r.Description,
                r.TotalEmployees,
                r.ProcessedEmployees,
                r.TotalGrossEarnings,
                r.TotalDeductions,
                r.TotalEmployerContributions,
                r.TotalNetPayable,
                r.PreparedByUserId,
                r.PreparedAtUtc,
                r.ApprovedByUserId,
                r.ApprovedAtUtc,
                r.FinalisedByUserId,
                r.FinalisedAtUtc,
                r.Exceptions.Count,
                r.Exceptions.Count(e => e.Severity == PayrollIssueSeverity.Blocking)
            ))
            .ToListAsync();
    }

    public async Task<PayrollRunSummaryRow> GetRunDetailAsync(int runId)
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var r = await db.PayrollRuns
            .AsNoTracking()
            .Include(x => x.Exceptions)
            .SingleOrDefaultAsync(x => x.PayrollRunId == runId && x.OrganisationId == orgId);

        if (r == null) throw new InvalidOperationException("Payroll run not found.");

        return new PayrollRunSummaryRow(
            r.PayrollRunId,
            r.OrganisationId,
            r.PayrollPeriodId,
            (int)r.RunType,
            (int)r.Status,
            r.Title,
            r.Description,
            r.TotalEmployees,
            r.ProcessedEmployees,
            r.TotalGrossEarnings,
            r.TotalDeductions,
            r.TotalEmployerContributions,
            r.TotalNetPayable,
            r.PreparedByUserId,
            r.PreparedAtUtc,
            r.ApprovedByUserId,
            r.ApprovedAtUtc,
            r.FinalisedByUserId,
            r.FinalisedAtUtc,
            r.Exceptions.Count,
            r.Exceptions.Count(e => e.Severity == PayrollIssueSeverity.Blocking)
        );
    }

    public async Task<PayrollProgressRow> GetProgressAsync(int runId)
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var run = await db.PayrollRuns.AsNoTracking().SingleOrDefaultAsync(r => r.PayrollRunId == runId && r.OrganisationId == orgId);
        if (run == null) throw new InvalidOperationException("Payroll run not found.");

        var batches = await db.PayrollRunBatches.AsNoTracking().Where(b => b.PayrollRunId == runId).ToListAsync();
        var exceptions = await db.PayrollExceptions.AsNoTracking()
            .Where(e => e.PayrollRunId == runId && e.Severity == PayrollIssueSeverity.Blocking)
            .Take(5).Select(e => e.Message).ToListAsync();

        int successful = batches.Where(b => b.Status == PayrollBatchStatus.Completed).Sum(b => b.TotalEmployees);
        int failed = batches.Where(b => b.Status == PayrollBatchStatus.Failed).Sum(b => b.TotalEmployees);
        double pct = run.TotalEmployees > 0 ? ((double)run.ProcessedEmployees / run.TotalEmployees) * 100.0 : 0.0;

        string stage = run.Status switch
        {
            PayrollRunStatus.Preparing => "Preparing frozen snapshots...",
            PayrollRunStatus.Queued => "Queued for background worker...",
            PayrollRunStatus.Calculating => $"Processing batch ({run.ProcessedEmployees}/{run.TotalEmployees})...",
            PayrollRunStatus.Calculated => "Calculation complete.",
            PayrollRunStatus.ValidationFailed => "Validation issues detected.",
            PayrollRunStatus.Approved => "Payroll approved.",
            PayrollRunStatus.Finalised => "Payroll finalised and immutable.",
            _ => run.Status.ToString()
        };

        return new PayrollProgressRow(
            run.PayrollRunId,
            (int)run.Status,
            run.TotalEmployees,
            run.ProcessedEmployees,
            successful,
            failed,
            pct,
            stage,
            exceptions
        );
    }

    public async Task<ServiceResult> CreateRunAsync(CreatePayrollRunInput input)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var period = await db.PayrollPeriods.SingleOrDefaultAsync(p => p.PayrollPeriodId == input.PayrollPeriodId && p.OrganisationId == orgId);
        if (period == null) return ServiceResult.Fail("Invalid payroll period.");

        var run = new PayrollRun
        {
            OrganisationId = orgId,
            PayrollPeriodId = input.PayrollPeriodId,
            RunType = (PayrollRunType)input.RunType,
            Status = PayrollRunStatus.Draft,
            Title = input.Title.Trim(),
            Description = input.Description,
            PreparedByUserId = userId,
            PreparedAtUtc = DateTime.UtcNow
        };

        db.PayrollRuns.Add(run);
        await db.SaveChangesAsync();

        if (_activityLogs is not null)
        {
            await _activityLogs.RecordAsync(new HRM.ActivityLogs.Models.ActivityLogRequest
            {
                Category = HRM.ActivityLogs.Models.ActivityCategory.Payroll,
                ActivityType = HRM.ActivityLogs.Models.ActivityTypes.PayrollGenerationStarted,
                Module = "Payroll",
                Action = "INITIATE",
                Description = $"Initiated payroll run '{run.Title}' ({run.RunType}).",
                TargetEntityType = nameof(PayrollRun),
                TargetEntityId = run.PayrollRunId.ToString(),
                TargetDisplayName = run.Title,
                OrganisationId = orgId,
                RequireGuaranteedDelivery = true
            });
        }

        return ServiceResult.Ok("Payroll run created.");
    }

    public async Task<PayrollRunScopeOptions> GetRunScopeOptionsAsync()
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();
        var today = DateTime.UtcNow.Date;

        var jobRows = await db.Jobs
            .AsNoTracking()
            .Where(j => j.OrganisationID == orgId &&
                        j.JobStateId == 4 &&
                        j.JoinedDate <= today &&
                        (!j.TerminatedDate.HasValue || j.TerminatedDate.Value >= today))
            .Select(j => new
            {
                j.JobId,
                j.IndividualID,
                j.OrganisationStructureId,
                j.Individual.FirstNameEnglish,
                j.Individual.LastNameEnglish,
                DepartmentName = j.OrganisationStructure.Name
            })
            .ToListAsync();

        var jobIndividualIds = jobRows.Select(j => j.IndividualID).Distinct().ToList();
        var employeeNumbers = await db.Staffs
            .AsNoTracking()
            .Where(s => jobIndividualIds.Contains(s.IndividualId))
            .Select(s => new { s.IndividualId, s.EmployeeNumber })
            .ToDictionaryAsync(s => s.IndividualId, s => s.EmployeeNumber);

        var departments = jobRows
            .GroupBy(j => new { j.OrganisationStructureId, j.DepartmentName })
            .Select(g => new PayrollScopeDepartmentOption(
                g.Key.OrganisationStructureId,
                string.IsNullOrWhiteSpace(g.Key.DepartmentName) ? $"Structure #{g.Key.OrganisationStructureId}" : g.Key.DepartmentName))
            .OrderBy(d => d.Name)
            .ToList();

        var teams = await db.Teams
            .AsNoTracking()
            .Where(t => t.OrganisationId == orgId && (t.IsValid == null || t.IsValid == true))
            .OrderBy(t => t.Name)
            .Select(t => new PayrollScopeTeamOption(t.TeamId, t.Name, t.ParentTeamId, t.OrganisationStructureId))
            .ToListAsync();

        var teamMemberships = await db.TeamStaffs
            .AsNoTracking()
            .Where(ts => ts.Team.OrganisationId == orgId &&
                         ts.IsValid &&
                         ts.StartDate <= today &&
                         (!ts.EndDate.HasValue || ts.EndDate.Value >= today))
            .Select(ts => new { ts.StaffId, ts.TeamId })
            .ToListAsync();
        var teamsByIndividual = teamMemberships
            .GroupBy(x => x.StaffId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.TeamId).Distinct().ToList());

        var employees = jobRows
            .GroupBy(j => j.IndividualID)
            .Select(g => g.OrderByDescending(x => x.JobId).First())
            .Select(j => new PayrollScopeEmployeeOption(
                j.IndividualID,
                employeeNumbers.GetValueOrDefault(j.IndividualID) ?? $"EMP-{j.IndividualID}",
                $"{j.FirstNameEnglish} {j.LastNameEnglish}".Trim(),
                j.OrganisationStructureId,
                string.IsNullOrWhiteSpace(j.DepartmentName) ? "General" : j.DepartmentName,
                teamsByIndividual.GetValueOrDefault(j.IndividualID) ?? new List<int>()))
            .OrderBy(e => e.EmployeeName)
            .ToList();

        return new PayrollRunScopeOptions(departments, teams, employees);
    }

    public async Task<ServiceResult> QueueCalculationAsync(int runId, PayrollRunScope? scope = null)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync("Payroll.Calculate");
        await using var db = await _factory.CreateDbContextAsync();

        var run = await db.PayrollRuns.SingleOrDefaultAsync(r => r.PayrollRunId == runId && r.OrganisationId == orgId);
        if (run == null) return ServiceResult.Fail("Payroll run not found.");

        if (run.Status is not (PayrollRunStatus.Draft or PayrollRunStatus.Preparing or PayrollRunStatus.ReadyForCalculation or
            PayrollRunStatus.Calculated or PayrollRunStatus.ValidationFailed or PayrollRunStatus.Failed))
        {
            return ServiceResult.Fail($"Cannot recalculate finalised payroll run in state '{run.Status}'.");
        }

        run.Status = PayrollRunStatus.Queued;
        run.Description = null;
        run.ProcessedEmployees = 0;

        // When queuing or retrying calculation, clean up any previous calculated/partial records
        var existingEmployees = await db.PayrollEmployees.Where(e => e.PayrollRunId == runId).ToListAsync();
        if (existingEmployees.Count > 0)
        {
            db.PayrollEmployees.RemoveRange(existingEmployees);
        }

        var existingExceptions = await db.PayrollExceptions.Where(e => e.PayrollRunId == runId).ToListAsync();
        if (existingExceptions.Count > 0)
        {
            db.PayrollExceptions.RemoveRange(existingExceptions);
        }

        var existingBatches = await db.PayrollRunBatches.Where(b => b.PayrollRunId == runId).ToListAsync();
        if (existingBatches.Count > 0)
        {
            db.PayrollRunBatches.RemoveRange(existingBatches);
        }

        var existingSnapshots = await db.PayrollInputSnapshots.Where(s => s.PayrollRunId == runId).ToListAsync();
        if (existingSnapshots.Count > 0)
        {
            db.PayrollInputSnapshots.RemoveRange(existingSnapshots);
        }

        var ingestedAttendance = await db.AttendanceAdjustments
            .Where(a => a.PayrollRunId == runId &&
                        (a.PayrollProcessingStatus == "Ingested" || a.PayrollProcessingStatus == "Calculated"))
            .ToListAsync();
        foreach (var adjustment in ingestedAttendance)
        {
            adjustment.PayrollProcessingStatus = "Pending";
            adjustment.PayrollRunId = null;
            adjustment.UpdatedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();

        string? payloadJson = scope is not null && !scope.IsEmpty ? JsonSerializer.Serialize(scope) : null;
        long jobId = await _queueService.EnqueueJobAsync(orgId, runId, PayrollJobType.CalculateBatch, payloadJson: payloadJson, priority: 10);
        db.PayrollAuditEvents.Add(new PayrollAuditEvent
        {
            OrganisationId = orgId,
            PayrollRunId = runId,
            UserId = userId,
            ActionType = "ENQUEUE_CALCULATION",
            NewState = "Queued",
            Description = scope is not null && !scope.IsEmpty
                ? $"Enqueued background payroll calculation job #{jobId} for a scoped employee selection."
                : $"Enqueued background payroll calculation job #{jobId}.",
            TimestampUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        return ServiceResult.Ok($"Payroll calculation queued with background job #{jobId}.");
    }

    public async Task<ServiceResult> SubmitReviewAsync(int runId, string? comment = null)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync("Payroll.Review");
        try
        {
            await _approvalService.SubmitForReviewAsync(orgId, runId, userId, comment);
            return ServiceResult.Ok("Payroll submitted for review.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(ex.Message);
        }
    }

    public async Task<ServiceResult> ApprovePayrollAsync(int runId, string? comment = null)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync("Payroll.Approve");
        try
        {
            await _approvalService.ApprovePayrollAsync(orgId, runId, userId, comment);
            return ServiceResult.Ok("Payroll approved successfully.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(ex.Message);
        }
    }

    public async Task<ServiceResult> FinalisePayrollAsync(int runId, string? comment = null)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync("Payroll.Approve");
        try
        {
            await _approvalService.FinalisePayrollAsync(orgId, runId, userId, comment);
            return ServiceResult.Ok("Payroll finalised and locked.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(ex.Message);
        }
    }

    public async Task<ServiceResult> RejectPayrollAsync(int runId, string reason)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync("Payroll.Approve");
        try
        {
            await _approvalService.RejectPayrollAsync(orgId, runId, userId, reason);
            return ServiceResult.Ok("Payroll rejected.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(ex.Message);
        }
    }

    public async Task<List<PayrollEmployeeRow>> GetEmployeesAsync(int runId, int page = 1, int pageSize = 50, string? search = null)
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var orgScope = await HRM.Helpers.OrganisationalAccessScopeResolver.ResolveCurrentUserAsync(
            db, _access, orgId, "Payroll.View");

        var query = db.PayrollEmployees
            .AsNoTracking()
            .Include(e => e.Lines)
            .Where(e => e.PayrollRunId == runId && e.PayrollRun!.OrganisationId == orgId);

        if (!orgScope.HasFullOrganisationScope)
        {
            var periodDates = await db.PayrollRuns.AsNoTracking()
                .Where(r => r.PayrollRunId == runId && r.OrganisationId == orgId)
                .Select(r => new { r.PayrollPeriod!.PeriodStartDate, r.PayrollPeriod.PeriodEndDate })
                .FirstOrDefaultAsync();
            var candidateIds = await query.Select(e => e.IndividualId).Distinct().ToListAsync();
            var allowedIds = await HRM.Helpers.OrganisationalAccessScopeResolver.FilterAuthorisedEmployeesAsync(
                db,
                orgScope,
                candidateIds,
                periodDates?.PeriodStartDate.ToDateTime(TimeOnly.MinValue),
                periodDates?.PeriodEndDate.ToDateTime(TimeOnly.MinValue));
            query = query.Where(e => allowedIds.Contains(e.IndividualId));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string s = search.Trim().ToLower();
            query = query.Where(e => e.EmployeeName.ToLower().Contains(s) || e.EmployeeNumber.ToLower().Contains(s));
        }

        return await query
            .OrderBy(e => e.EmployeeName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new PayrollEmployeeRow(
                e.PayrollEmployeeId,
                e.PayrollRunId,
                e.PayrollRunBatchId,
                e.JobId,
                e.IndividualId,
                e.EmployeeNumber,
                e.EmployeeName,
                e.DepartmentName,
                e.PositionTitle,
                e.GradeCode,
                e.StepNumber,
                e.BaseSalary,
                e.GrossEarnings,
                e.TotalDeductions,
                e.EmployerContributions,
                e.NetSalary,
                e.CalculationStatus,
                e.ErrorMessage,
                e.Lines.Select(l => new PayrollLineItemRow(
                    l.PayrollLineId,
                    l.PayrollEmployeeId,
                    l.ComponentCode,
                    l.ComponentName,
                    (int)l.ComponentType,
                    l.Rate,
                    l.Units,
                    l.CalculatedAmount,
                    l.IsTaxable,
                    l.IsPensionable,
                    l.SourceReference
                )).ToList()
            ))
            .ToListAsync();
    }

    public async Task<List<PayrollExceptionRow>> GetExceptionsAsync(int runId)
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        return await db.PayrollExceptions
            .AsNoTracking()
            .Where(e => e.PayrollRunId == runId && e.PayrollRun!.OrganisationId == orgId)
            .OrderByDescending(e => e.Severity)
            .ThenBy(e => e.PayrollExceptionId)
            .Select(e => new PayrollExceptionRow(
                e.PayrollExceptionId,
                e.PayrollRunId,
                e.JobId,
                e.IndividualId,
                (int)e.Severity,
                e.Code,
                e.Message,
                e.Details,
                e.IsAcknowledged
            ))
            .ToListAsync();
    }

    public async Task<List<PaymentBatchRow>> GetPaymentBatchesAsync(int? runId = null)
    {
        var (orgId, _, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var query = db.PaymentBatches.AsNoTracking().Where(b => b.OrganisationId == orgId);
        if (runId.HasValue) query = query.Where(b => b.PayrollRunId == runId.Value);

        return await query
            .OrderByDescending(b => b.PaymentBatchId)
            .Select(b => new PaymentBatchRow(
                b.PaymentBatchId,
                b.OrganisationId,
                b.PayrollRunId,
                b.BatchReference,
                b.BankCode,
                b.FormatCode,
                b.TotalAmount,
                b.TotalCount,
                (int)b.Status,
                b.CreatedAtUtc,
                b.ApprovedAtUtc
            ))
            .ToListAsync();
    }

    public async Task<PaymentBatchRow> PreparePaymentBatchAsync(int runId, string bankCode, string formatCode)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync();
        var batch = await _paymentService.PreparePaymentBatchAsync(orgId, runId, bankCode, formatCode, userId);
        return new PaymentBatchRow(
            batch.PaymentBatchId,
            batch.OrganisationId,
            batch.PayrollRunId,
            batch.BatchReference,
            batch.BankCode,
            batch.FormatCode,
            batch.TotalAmount,
            batch.TotalCount,
            (int)batch.Status,
            batch.CreatedAtUtc,
            batch.ApprovedAtUtc
        );
    }

    public async Task<string> ExportPaymentFileAsync(int paymentBatchId)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync();
        return await _paymentService.ExportBankFileAsync(paymentBatchId, orgId, userId);
    }

    public async Task<ServiceResult> ReconcilePaymentBatchAsync(int paymentBatchId, string reference)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync();
        try
        {
            await _paymentService.ReconcilePaymentBatchAsync(paymentBatchId, orgId, userId, reference);
            return ServiceResult.Ok("Payment batch reconciled.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail(ex.Message);
        }
    }

    public async Task<List<PayslipRow>> GetMyPayslipsAsync()
    {
        var (orgId, _, individualId, _) = await RequireOrgScopeAsync(null);
        var payslips = await _payslipService.GetEmployeePayslipsAsync(individualId, orgId);

        return payslips.Select(p => new PayslipRow(
            p.PayrollEmployeeId,
            p.PayrollRunId,
            p.OrganisationId,
            p.OrganisationName,
            p.IndividualId,
            p.EmployeeNumber,
            p.EmployeeName,
            p.DepartmentName,
            p.PositionTitle,
            p.GradeCode,
            p.StepNumber,
            p.PeriodYear,
            p.PeriodMonth,
            p.PeriodStartDate,
            p.PeriodEndDate,
            p.PaymentDate,
            p.BaseSalary,
            p.GrossEarnings,
            p.TotalDeductions,
            p.EmployerContributions,
            p.NetSalary,
            p.BankName,
            p.BankAccountNumber,
            p.PaymentReference,
            p.Earnings.Select(l => new PayrollLineItemRow(l.PayrollLineId, l.PayrollEmployeeId, l.ComponentCode, l.ComponentName, (int)l.ComponentType, l.Rate, l.Units, l.CalculatedAmount, l.IsTaxable, l.IsPensionable, l.SourceReference)).ToList(),
            p.Deductions.Select(l => new PayrollLineItemRow(l.PayrollLineId, l.PayrollEmployeeId, l.ComponentCode, l.ComponentName, (int)l.ComponentType, l.Rate, l.Units, l.CalculatedAmount, l.IsTaxable, l.IsPensionable, l.SourceReference)).ToList(),
            p.EmployerItems.Select(l => new PayrollLineItemRow(l.PayrollLineId, l.PayrollEmployeeId, l.ComponentCode, l.ComponentName, (int)l.ComponentType, l.Rate, l.Units, l.CalculatedAmount, l.IsTaxable, l.IsPensionable, l.SourceReference)).ToList()
        )).ToList();
    }

    public async Task<PayslipRow> GetPayslipDetailAsync(int payrollEmployeeId)
    {
        var (orgId, _, individualId, isSuper) = await RequireOrgScopeAsync(null);
        var p = await _payslipService.GetPayslipDetailAsync(payrollEmployeeId, orgId, individualId, isSuper);
        if (p == null) throw new InvalidOperationException("Payslip not found.");

        return new PayslipRow(
            p.PayrollEmployeeId,
            p.PayrollRunId,
            p.OrganisationId,
            p.OrganisationName,
            p.IndividualId,
            p.EmployeeNumber,
            p.EmployeeName,
            p.DepartmentName,
            p.PositionTitle,
            p.GradeCode,
            p.StepNumber,
            p.PeriodYear,
            p.PeriodMonth,
            p.PeriodStartDate,
            p.PeriodEndDate,
            p.PaymentDate,
            p.BaseSalary,
            p.GrossEarnings,
            p.TotalDeductions,
            p.EmployerContributions,
            p.NetSalary,
            p.BankName,
            p.BankAccountNumber,
            p.PaymentReference,
            p.Earnings.Select(l => new PayrollLineItemRow(l.PayrollLineId, l.PayrollEmployeeId, l.ComponentCode, l.ComponentName, (int)l.ComponentType, l.Rate, l.Units, l.CalculatedAmount, l.IsTaxable, l.IsPensionable, l.SourceReference)).ToList(),
            p.Deductions.Select(l => new PayrollLineItemRow(l.PayrollLineId, l.PayrollEmployeeId, l.ComponentCode, l.ComponentName, (int)l.ComponentType, l.Rate, l.Units, l.CalculatedAmount, l.IsTaxable, l.IsPensionable, l.SourceReference)).ToList(),
            p.EmployerItems.Select(l => new PayrollLineItemRow(l.PayrollLineId, l.PayrollEmployeeId, l.ComponentCode, l.ComponentName, (int)l.ComponentType, l.Rate, l.Units, l.CalculatedAmount, l.IsTaxable, l.IsPensionable, l.SourceReference)).ToList()
        );
    }

    public async Task<string> ExportStatutoryReportAsync(int runId, string reportType)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync();
        await using var db = await _factory.CreateDbContextAsync();

        var run = await db.PayrollRuns
            .AsNoTracking()
            .Include(r => r.PayrollPeriod)
            .Include(r => r.Employees)
                .ThenInclude(e => e.Lines)
            .SingleOrDefaultAsync(r => r.PayrollRunId == runId && r.OrganisationId == orgId);

        if (run == null) throw new InvalidOperationException("Payroll run not found.");

        var individualIds = run.Employees.Select(e => e.IndividualId).Distinct().ToList();
        var idCards = individualIds.Count == 0
            ? new Dictionary<int, string>()
            : await db.Idcards.AsNoTracking()
                .Where(c => individualIds.Contains(c.BusinessEntityId))
                .GroupBy(c => c.BusinessEntityId)
                .Select(g => new { g.Key, Number = g.Select(x => x.IdcardNumber).FirstOrDefault() ?? "" })
                .ToDictionaryAsync(x => x.Key, x => x.Number);

        var sb = new System.Text.StringBuilder();
        var type = (reportType ?? "").Trim().ToUpperInvariant();
        if (type == "MPAO_KOSHAARU")
        {
            sb.AppendLine("NationalId,EmployeeNumber,EmployeeName,Period,PensionableWage,EmployeeContribution,EmployerContribution,TotalMRPSContribution,RunStatus,Currency,ReportPurpose");
            foreach (var emp in run.Employees.OrderBy(e => e.EmployeeNumber))
            {
                decimal eePen = emp.Lines.Where(l => l.ComponentCode == "PEN_EMP").Sum(l => l.CalculatedAmount);
                decimal erPen = emp.Lines.Where(l => l.ComponentCode == "PEN_EMPR").Sum(l => l.CalculatedAmount);
                if (eePen <= 0 && erPen <= 0) continue;
                string nid = idCards.GetValueOrDefault(emp.IndividualId, "");
                string period = run.PayrollPeriod != null ? $"{run.PayrollPeriod.PeriodYear:D4}-{run.PayrollPeriod.PeriodMonth:D2}" : "";
                sb.AppendLine(PayrollReportValues.Csv(nid, emp.EmployeeNumber, emp.EmployeeName, period,
                    PayrollReportValues.PensionableWage(emp), eePen, erPen, eePen + erPen, run.Status, "MVR", "Review worksheet; not a Koshaaru upload template"));
            }
        }
        else if (type == "MIRA_601_EWT")
        {
            sb.AppendLine("NationalId,EmployeeNumber,EmployeeName,Period,GrossCashEarnings,EmployeePension,TaxableRemuneration,EWTWithheld,RunStatus,Currency,ReportPurpose");
            foreach (var emp in run.Employees.OrderBy(e => e.EmployeeNumber))
            {
                decimal eePen = emp.Lines.Where(l => l.ComponentCode == "PEN_EMP").Sum(l => l.CalculatedAmount);
                decimal tax = emp.Lines.Where(l => l.ComponentCode == "TAX_WHT").Sum(l => l.CalculatedAmount);
                string nid = idCards.GetValueOrDefault(emp.IndividualId, "");
                string period = run.PayrollPeriod != null ? $"{run.PayrollPeriod.PeriodYear:D4}-{run.PayrollPeriod.PeriodMonth:D2}" : "";
                sb.AppendLine(PayrollReportValues.Csv(nid, emp.EmployeeNumber, emp.EmployeeName, period,
                    emp.GrossEarnings, eePen, PayrollReportValues.TaxableBase(emp), tax, run.Status, "MVR", "Review worksheet; file using current MIRA 601 information sheet"));
            }
        }
        else if (type == "GL_JOURNAL")
        {
            // Balanced double-entry journal: salary expense debited, net payable and statutory/other
            // liabilities credited. Account codes are generic and can be mapped by finance on import.
            sb.AppendLine("Period,RunId,EmployeeNumber,EmployeeName,Department,AccountCode,AccountName,Debit,Credit,Currency,Memo");
            string periodCode = run.PayrollPeriod != null ? $"{run.PayrollPeriod.PeriodYear:D4}-{run.PayrollPeriod.PeriodMonth:D2}" : "";
            foreach (var emp in run.Employees.OrderBy(e => e.EmployeeNumber))
            {
                sb.AppendLine(PayrollReportValues.Csv(periodCode, run.PayrollRunId, emp.EmployeeNumber, emp.EmployeeName, emp.DepartmentName,
                    "5100", "Salary Expense", emp.GrossEarnings, 0m, "MVR", "Gross earnings"));
                sb.AppendLine(PayrollReportValues.Csv(periodCode, run.PayrollRunId, emp.EmployeeNumber, emp.EmployeeName, emp.DepartmentName,
                    "2150", "Net Pay Payable", 0m, emp.NetSalary, "MVR", "Net salary payable"));

                foreach (var line in emp.Lines.Where(l => PayrollReportValues.IsEmployeeDeduction(l.ComponentType) && l.CalculatedAmount != 0m))
                {
                    var (code, name) = line.ComponentType switch
                    {
                        SalaryComponentType.EmployeePension => ("2200", "MRPS Payable"),
                        SalaryComponentType.EmployeeTax => ("2210", "MIRA EWT Payable"),
                        SalaryComponentType.LoanDeduction => ("2220", "Loan / Goods Repayment Payable"),
                        SalaryComponentType.UnpaidLeaveDeduction => ("2230", "Unpaid Leave Recovery"),
                        SalaryComponentType.AttendanceLatenessDeduction or SalaryComponentType.AttendanceAbsenceDeduction => ("2240", "Attendance Recovery"),
                        _ => ("2290", "Other Employee Deductions Payable")
                    };
                    sb.AppendLine(PayrollReportValues.Csv(periodCode, run.PayrollRunId, emp.EmployeeNumber, emp.EmployeeName, emp.DepartmentName,
                        code, name, 0m, line.CalculatedAmount, "MVR", line.ComponentCode));
                }

                if (emp.EmployerContributions > 0m)
                {
                    sb.AppendLine(PayrollReportValues.Csv(periodCode, run.PayrollRunId, emp.EmployeeNumber, emp.EmployeeName, emp.DepartmentName,
                        "5200", "Employer Statutory Expense", emp.EmployerContributions, 0m, "MVR", "Employer contribution"));
                    sb.AppendLine(PayrollReportValues.Csv(periodCode, run.PayrollRunId, emp.EmployeeNumber, emp.EmployeeName, emp.DepartmentName,
                        "2200", "MRPS Payable", 0m, emp.EmployerContributions, "MVR", "Employer pension payable"));
                }
            }
        }
        else
        {
            sb.AppendLine("EmployeeNumber,NationalId,EmployeeName,Department,Position,BaseSalary,GrossEarnings,TotalDeductions,EmployerPension,NetSalary");
            foreach (var emp in run.Employees.OrderBy(e => e.EmployeeNumber))
            {
                string nid = idCards.GetValueOrDefault(emp.IndividualId, "");
                sb.AppendLine(PayrollReportValues.Csv(emp.EmployeeNumber, nid, emp.EmployeeName, emp.DepartmentName, emp.PositionTitle,
                    emp.BaseSalary, emp.GrossEarnings, emp.TotalDeductions, emp.EmployerContributions, emp.NetSalary));
            }
        }

        db.PayrollAuditEvents.Add(new PayrollAuditEvent
        {
            OrganisationId = orgId,
            PayrollRunId = runId,
            UserId = userId,
            ActionType = "EXPORT_STATUTORY_REPORT",
            Description = $"Exported statutory payroll report ({type}) for run #{runId}.",
            TimestampUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return sb.ToString();
    }

    public async Task<ServiceResult> GenerateRamadanAllowanceAsync(int runId)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync("Payroll.Calculate");
        await using var db = await _factory.CreateDbContextAsync();

        var run = await db.PayrollRuns
            .Include(r => r.PayrollPeriod)
            .SingleOrDefaultAsync(r => r.PayrollRunId == runId && r.OrganisationId == orgId);
        if (run == null) return ServiceResult.Fail("Payroll run not found.");
        if (run.Status is PayrollRunStatus.Approved or PayrollRunStatus.Finalised or PayrollRunStatus.PaymentPrepared or PayrollRunStatus.Paid)
            return ServiceResult.Fail("Cannot generate Ramadan Allowance for an approved or finalised payroll run.");

        var asOf = run.PayrollPeriod?.PeriodEndDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var policy = await PayrollStatutoryPolicyLoader.LoadAsync(db, orgId, asOf);
        if (policy.RamadanAllowanceAmount <= 0)
            return ServiceResult.Fail("Ramadan Allowance amount is set to 0 in Payroll Settings.");

        var periodStartDt = (run.PayrollPeriod?.PeriodStartDate ?? asOf).ToDateTime(TimeOnly.MinValue);
        var periodEndDt = asOf.ToDateTime(TimeOnly.MaxValue);

        var activeJobs = await db.Jobs
            .AsNoTracking()
            .Include(j => j.Individual)
            .ThenInclude(i => i!.Country)
            .Where(j => j.OrganisationID == orgId && j.JobStateId == 4 &&
                        j.JoinedDate <= periodEndDt &&
                        (!j.TerminatedDate.HasValue || j.TerminatedDate.Value >= periodStartDt))
            .ToListAsync();

        var existingJobIds = (await db.PayrollAdjustments
            .AsNoTracking()
            .Where(a => a.OrganisationId == orgId && a.PayrollRunId == runId && a.ComponentCode == "RAMADAN_ALLOWANCE")
            .Select(a => a.JobId)
            .ToListAsync()).ToHashSet();

        int added = 0;
        foreach (var group in activeJobs.GroupBy(j => j.IndividualID))
        {
            var job = group.OrderByDescending(j => j.JoinedDate).ThenByDescending(j => j.JobId).First();
            if (existingJobIds.Contains(job.JobId)) continue;

            bool isMaldivian = job.Individual?.Country == null ||
                string.Equals(job.Individual.Country.Isoalpha2Code, "MV", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(job.Individual.Country.NameEnglish, "Maldives", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(job.Individual.Country.NationalityEnglish, "Maldivian", StringComparison.OrdinalIgnoreCase);
            if (!isMaldivian) continue;

            db.PayrollAdjustments.Add(new PayrollAdjustment
            {
                OrganisationId = orgId,
                JobId = job.JobId,
                IndividualId = job.IndividualID,
                PayrollRunId = runId,
                ComponentCode = "RAMADAN_ALLOWANCE",
                Description = $"Statutory Ramadan Allowance ({asOf.Year})",
                Amount = policy.RamadanAllowanceAmount,
                IsAddition = true,
                ApprovedByUserId = userId,
                ApprovedAtUtc = DateTime.UtcNow,
                CreatedAtUtc = DateTime.UtcNow
            });
            added++;
        }

        if (added > 0)
        {
            db.PayrollAuditEvents.Add(new PayrollAuditEvent
            {
                OrganisationId = orgId,
                PayrollRunId = runId,
                UserId = userId,
                ActionType = "GENERATE_RAMADAN_ALLOWANCE",
                Description = $"Generated taxable Ramadan Allowance ({policy.RamadanAllowanceAmount:F2} {policy.DefaultCurrencyCode}) for {added} eligible staff.",
                TimestampUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        return ServiceResult.Ok(added > 0
            ? $"Generated Ramadan Allowance ({policy.RamadanAllowanceAmount:F2} {policy.DefaultCurrencyCode}) for {added} eligible staff. Recalculate the run to include it."
            : "All eligible staff already have Ramadan Allowance assigned for this run.");
    }

    public async Task<ServiceResult> AddAdjustmentAsync(PayrollAdjustmentInput input)
    {
        var (orgId, userId, _, _) = await RequireOrgScopeAsync("Payroll.Calculate");
        if (input.JobId <= 0 || input.Amount <= 0 || string.IsNullOrWhiteSpace(input.ComponentCode) || string.IsNullOrWhiteSpace(input.Description))
            return ServiceResult.Fail("Valid Job ID, component code, description, and positive amount are required.");

        await using var db = await _factory.CreateDbContextAsync();
        var run = await db.PayrollRuns.SingleOrDefaultAsync(r => r.PayrollRunId == input.PayrollRunId && r.OrganisationId == orgId);
        if (run == null) return ServiceResult.Fail("Payroll run not found.");
        if (run.Status is PayrollRunStatus.Approved or PayrollRunStatus.Finalised or PayrollRunStatus.PaymentPrepared or PayrollRunStatus.Paid)
            return ServiceResult.Fail("Cannot add adjustments to an approved or finalised payroll run.");

        var job = await db.Jobs.AsNoTracking().SingleOrDefaultAsync(j => j.JobId == input.JobId && j.OrganisationID == orgId);
        if (job == null) return ServiceResult.Fail("Employee job not found in your organisation.");

        db.PayrollAdjustments.Add(new PayrollAdjustment
        {
            OrganisationId = orgId,
            JobId = job.JobId,
            IndividualId = job.IndividualID,
            PayrollRunId = run.PayrollRunId,
            ComponentCode = input.ComponentCode.Trim().ToUpperInvariant(),
            Description = input.Description.Trim(),
            Amount = decimal.Round(input.Amount, 2, MidpointRounding.AwayFromZero),
            IsAddition = input.IsAddition,
            ApprovedByUserId = userId,
            ApprovedAtUtc = DateTime.UtcNow,
            CreatedAtUtc = DateTime.UtcNow
        });

        db.PayrollAuditEvents.Add(new PayrollAuditEvent
        {
            OrganisationId = orgId,
            PayrollRunId = run.PayrollRunId,
            UserId = userId,
            ActionType = "ADD_ADJUSTMENT",
            Description = $"Added {(input.IsAddition ? "addition" : "deduction")} {input.ComponentCode.Trim().ToUpperInvariant()} ({input.Amount:F2}) for Job #{job.JobId}.",
            TimestampUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return ServiceResult.Ok("Payroll adjustment added. Recalculate the run to apply.");
    }

    private static List<string> SplitConfigurationList(string? value) =>
        (value ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static List<int> SplitConfigurationIds(string? value) =>
        (value ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x, out var id) ? id : 0).Where(id => id > 0).Distinct().ToList();
}
