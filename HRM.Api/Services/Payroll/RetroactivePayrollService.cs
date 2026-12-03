using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HRM.Application.Features.Payroll;
using HRM.Models;
using HRM.Models.Payroll;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRM.Services.Payroll;

public sealed class RetroactivePayrollService : IRetroactivePayrollService
{
    private readonly IDbContextFactory<HrmTeContext> _factory;
    private readonly IPayComponentPeriodResolver _periodResolver;
    private readonly IPayrollAdjustmentCalculator _calculator;
    private readonly ILogger<RetroactivePayrollService> _logger;

    public RetroactivePayrollService(
        IDbContextFactory<HrmTeContext> factory,
        IPayComponentPeriodResolver periodResolver,
        IPayrollAdjustmentCalculator calculator,
        ILogger<RetroactivePayrollService> logger)
    {
        _factory = factory;
        _periodResolver = periodResolver;
        _calculator = calculator;
        _logger = logger;
    }

    public async Task<List<PayrollAdjustmentDto>> RecalculateRetroactiveRangeAsync(
        int organisationId,
        int individualId,
        int jobId,
        DateOnly effectiveFrom,
        int targetPayrollPeriodId,
        int actorUserId,
        SalaryAdjustmentStrategy? strategyOverride = null,
        CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var targetPeriod = await db.PayrollPeriods.AsNoTracking()
            .FirstOrDefaultAsync(p => p.OrganisationId == organisationId && p.PayrollPeriodId == targetPayrollPeriodId, ct)
            ?? throw new InvalidOperationException("Target payroll period not found.");

        if (targetPeriod.PeriodStatus is PayrollPeriodStatus.Locked or PayrollPeriodStatus.Closed or PayrollPeriodStatus.Archived)
            throw new InvalidOperationException("Target payroll period is locked or closed.");

        var history = await db.EmployeeRemunerationHistories
            .AsNoTracking()
            .Where(h => h.OrganisationId == organisationId &&
                        h.IndividualId == individualId &&
                        h.JobId == jobId &&
                        h.IsActive &&
                        h.EffectiveFrom <= targetPeriod.PeriodEndDate &&
                        (!h.EffectiveTo.HasValue || h.EffectiveTo.Value >= effectiveFrom))
            .OrderBy(h => h.EffectiveFrom)
            .ToListAsync(ct);

        if (history.Count == 0) return [];

        var periodPolicies = await db.PayComponentPeriodPolicies.AsNoTracking()
            .Where(p => p.OrganisationId == organisationId && p.IsActive).ToListAsync(ct);
        var componentPolicies = await db.PayComponentPolicies.AsNoTracking()
            .Where(p => p.OrganisationId == organisationId && p.IsActive).ToListAsync(ct);
        var statutoryPolicy = await PayrollStatutoryPolicyLoader.LoadAsync(db, organisationId, targetPeriod.PeriodEndDate, ct);

        // Load finalised historical payroll lines for this employee/job to know what was already recognised
        var finalisedLines = await db.PayrollLines.AsNoTracking()
            .Include(l => l.PayrollEmployee)
                .ThenInclude(e => e!.PayrollRun)
                    .ThenInclude(r => r!.PayrollPeriod)
            .Where(l => l.PayrollEmployee != null &&
                        l.PayrollEmployee.IndividualId == individualId &&
                        l.PayrollEmployee.JobId == jobId &&
                        l.PayrollEmployee.PayrollRun != null &&
                        l.PayrollEmployee.PayrollRun.OrganisationId == organisationId &&
                        l.PayrollEmployee.PayrollRun.Status >= PayrollRunStatus.Finalised &&
                        l.PayrollEmployee.PayrollRun.Status <= PayrollRunStatus.Closed)
            .ToListAsync(ct);

        var generated = new List<PayrollAdjustment>();

        foreach (var compGroup in history.GroupBy(h => h.ComponentCode))
        {
            string code = compGroup.Key;
            var latestMeta = compGroup.OrderByDescending(x => x.EffectiveFrom).First();
            var periodPolicy = periodPolicies
                .Where(p => p.ComponentCode.Equals(code, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(p => p.EffectiveFrom)
                .FirstOrDefault();
            var compPolicy = componentPolicies
                .Where(p => p.ComponentCode.Equals(code, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(p => p.EffectiveFrom)
                .FirstOrDefault();

            var affectedPeriods = _periodResolver.ResolvePeriodsInRange(
                code, effectiveFrom, targetPeriod.PeriodEndDate, periodPolicy);

            var revisedSegments = compGroup.Select(h => new RemunerationSegmentInput(
                h.EffectiveFrom, h.EffectiveTo, h.Rate, h.RateType, true, h.IsPensionable, h.IsTaxable, h.SourceReference)).ToList();

            foreach (var resolved in affectedPeriods)
            {
                decimal previouslyRecognised = finalisedLines
                    .Where(l => l.ComponentCode.Equals(code, StringComparison.OrdinalIgnoreCase) &&
                                l.PayrollEmployee!.PayrollRun!.PayrollPeriod!.PeriodYear == resolved.PaymentYear &&
                                l.PayrollEmployee.PayrollRun.PayrollPeriod.PeriodMonth == resolved.PaymentMonth)
                    .Sum(l => l.CalculatedAmount);

                // Find corresponding PayrollPeriodId if one exists for the historical month
                var origPeriod = await db.PayrollPeriods.AsNoTracking()
                    .FirstOrDefaultAsync(p => p.OrganisationId == organisationId &&
                                              p.PeriodYear == resolved.PaymentYear &&
                                              p.PeriodMonth == resolved.PaymentMonth, ct);

                decimal existingNonDraft = await db.PayrollAdjustments.AsNoTracking()
                    .Where(a => a.OrganisationId == organisationId &&
                                a.IndividualId == individualId &&
                                a.JobId == jobId &&
                                a.ComponentCode == code &&
                                a.OriginalPayrollPeriodId == (origPeriod != null ? origPeriod.PayrollPeriodId : targetPayrollPeriodId) &&
                                a.Status != PayrollAdjustmentStatus.Draft &&
                                a.Status != PayrollAdjustmentStatus.Cancelled &&
                                a.Status != PayrollAdjustmentStatus.Rejected &&
                                a.Status != PayrollAdjustmentStatus.Reversed)
                    .SumAsync(a => a.IsAddition ? a.Amount : -a.Amount, ct);

                var strategy = strategyOverride
                    ?? compPolicy?.DefaultSalaryStrategy
                    ?? SalaryAdjustmentStrategy.RetroactiveArrearsRecovery;

                var calcResult = _calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
                    ComponentCode: code,
                    ComponentName: latestMeta.ComponentName,
                    ComponentType: latestMeta.ComponentType,
                    Period: resolved,
                    Strategy: strategy,
                    CalculationMethod: compPolicy?.DefaultCalculationMethod ?? AdjustmentCalculationMethod.CalendarDayProration,
                    HistoricalSegments: [],
                    RevisedSegments: revisedSegments,
                    PreviouslyRecognisedAmount: previouslyRecognised,
                    ExistingNonDuplicatedAdjustments: existingNonDraft,
                    EmployeePensionRate: statutoryPolicy.EmployeePensionRate,
                    EmployerPensionRate: statutoryPolicy.EmployerPensionRate,
                    PensionEligible: true,
                    IsPensionable: compPolicy?.IsPensionable ?? latestMeta.IsPensionable,
                    IsTaxable: compPolicy?.IsTaxable ?? latestMeta.IsTaxable,
                    RoundingMode: compPolicy?.RoundingMode ?? FinancialRoundingMode.AwayFromZero,
                    RoundingPrecision: compPolicy?.RoundingPrecision ?? 2,
                    PolicyVersion: compPolicy?.PolicyVersion ?? resolved.PolicyVersion
                ));

                if (calcResult.OutstandingAdjustmentAmount == 0m) continue;

                string idempotencyKey = $"RETRO:{organisationId}:{individualId}:{jobId}:{code}:{resolved.PaymentYear:D4}{resolved.PaymentMonth:D2}:{targetPayrollPeriodId}";

                var existingDraft = await db.PayrollAdjustments
                    .Include(a => a.Details)
                    .FirstOrDefaultAsync(a => a.OrganisationId == organisationId && a.IdempotencyKey == idempotencyKey, ct);

                if (existingDraft != null && existingDraft.Status != PayrollAdjustmentStatus.Draft)
                    continue;

                bool isAddition = calcResult.OutstandingAdjustmentAmount >= 0m;
                decimal absAmt = Math.Abs(calcResult.OutstandingAdjustmentAmount);

                PayrollAdjustment adj;
                if (existingDraft != null)
                {
                    adj = existingDraft;
                    db.PayrollAdjustmentDetails.RemoveRange(adj.Details);
                    adj.Details.Clear();
                }
                else
                {
                    adj = new PayrollAdjustment
                    {
                        OrganisationId = organisationId,
                        DivisionStructureId = latestMeta.DivisionStructureId,
                        JobId = jobId,
                        IndividualId = individualId,
                        AdjustmentCode = $"RTR-{resolved.PaymentYear}{resolved.PaymentMonth:D2}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}",
                        ComponentCode = code,
                        OriginType = AdjustmentOriginType.RetroactiveCorrection,
                        Status = PayrollAdjustmentStatus.Draft,
                        IdempotencyKey = idempotencyKey,
                        CreatedByUserId = actorUserId,
                        CreatedAtUtc = DateTime.UtcNow
                    };
                    db.PayrollAdjustments.Add(adj);
                }

                adj.Description = $"{latestMeta.ComponentName} Retroactive Adjustment ({resolved.PaymentYear}-{resolved.PaymentMonth:D2})";
                adj.Direction = isAddition ? AdjustmentDirection.Addition : AdjustmentDirection.DeductionRecovery;
                adj.IsAddition = isAddition;
                adj.Amount = absAmt;
                adj.OriginalCalculatedAmount = calcResult.OutstandingAdjustmentAmount;
                adj.ManualAdjustmentAmount = 0m;
                adj.FinalPayableAmount = calcResult.OutstandingAdjustmentAmount;
                adj.CalculationMethod = calcResult.CalculationMethod;
                adj.Strategy = calcResult.Strategy;
                adj.OriginalPayrollPeriodId = origPeriod?.PayrollPeriodId;
                adj.TargetPayrollPeriodId = targetPayrollPeriodId;
                adj.EffectiveFrom = resolved.CalculationStartDate;
                adj.EffectiveTo = resolved.CalculationEndDate;
                adj.Rate = latestMeta.Rate;
                adj.Quantity = 1m;
                adj.IsTaxable = compPolicy?.IsTaxable ?? latestMeta.IsTaxable;
                adj.IsPensionable = compPolicy?.IsPensionable ?? latestMeta.IsPensionable;
                adj.ReasonText = $"Retroactive recalculation for {resolved.PaymentYear}-{resolved.PaymentMonth:D2}";
                adj.PolicyVersion = calcResult.PolicyVersion;
                adj.UpdatedAtUtc = DateTime.UtcNow;

                foreach (var seg in calcResult.Segments)
                {
                    adj.Details.Add(new PayrollAdjustmentDetail
                    {
                        SegmentOrder = seg.SegmentOrder,
                        SegmentStart = seg.SegmentStart,
                        SegmentEnd = seg.SegmentEnd,
                        PeriodTotalDays = seg.PeriodTotalDays,
                        SegmentDays = seg.SegmentDays,
                        EligibleAttendedDays = seg.EligibleAttendedDays,
                        PreviousRate = seg.PreviousRate,
                        RevisedRate = seg.RevisedRate,
                        PreviousEntitlement = seg.PreviousEntitlement,
                        RevisedEntitlement = seg.RevisedEntitlement,
                        PreviouslyRecognisedAmount = previouslyRecognised,
                        SegmentAdjustmentAmount = seg.SegmentAdjustmentAmount,
                        PensionDelta = seg.PensionDelta,
                        TaxDelta = seg.TaxDelta,
                        FormulaDescription = seg.FormulaDescription,
                        PolicyVersion = calcResult.PolicyVersion
                    });
                }

                generated.Add(adj);
            }
        }

        await db.SaveChangesAsync(ct);
        _logger.LogInformation("Retroactive recalculation for Individual {Ind} generated/updated {Count} draft adjustment(s)",
            individualId, generated.Count);

        return generated.Select(a => PayrollAdjustmentService.MapToDto(a, $"Staff #{a.IndividualId}", $"EMP-{a.IndividualId}", "General", "Employee")).ToList();
    }
}
