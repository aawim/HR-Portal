using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HRM.Models.Payroll;

namespace HRM.Application.Features.Payroll;

/// <summary>
/// Enterprise deterministic payroll adjustment calculation engine.
/// Supports all 4 salary calculation strategies:
///   1. NewSalaryPlusOldDifference: Base = new monthly salary, Adjustment = (Old - New) * OldDays / PeriodDays
///   2. OldSalaryPlusNewDifference: Base = old monthly salary, Adjustment = (New - Old) * NewDays / PeriodDays
///   3. DirectSegmented: Sum of segmented entitlements minus previously recognised & non-duplicated adjustments
///   4. RetroactiveArrearsRecovery: Full retroactive entitlement minus previously recognised & non-duplicated adjustments
/// Also supports calendar-day proration, working-day proration, actual attendance-based allowances,
/// fixed amounts, rate * quantity, percentages, reversals, and independent pension/tax delta calculation.
/// </summary>
public sealed class PayrollAdjustmentCalculator : IPayrollAdjustmentCalculator
{
    public ComponentAdjustmentCalculationResult CalculateComponentAdjustment(ComponentAdjustmentCalculationRequest request)
    {
        var periodStart = request.Period.CalculationStartDate;
        var periodEnd = request.Period.CalculationEndDate;
        int totalCalendarDays = request.Period.TotalCalendarDays;
        int totalWorkingDays = request.WorkingDaysInPeriod ?? request.Period.WorkingDays;

        if (totalCalendarDays <= 0 || periodEnd < periodStart)
            throw new InvalidOperationException("Resolved component calculation period is invalid.");

        // 1. Attendance-based calculation (uses actual eligible attendance records, never calendar days)
        if (request.CalculationMethod == AdjustmentCalculationMethod.ActualAttendanceBased ||
            request.Period.UseActualAttendanceRecords)
        {
            return CalculateAttendanceBasedAdjustment(request);
        }

        // 2. Build unified non-overlapping date boundaries across historical and revised segments
        var cutPoints = new SortedSet<DateOnly> { periodStart, periodEnd.AddDays(1) };
        CollectCutPoints(cutPoints, request.HistoricalSegments, periodStart, periodEnd);
        CollectCutPoints(cutPoints, request.RevisedSegments, periodStart, periodEnd);

        var orderedPoints = cutPoints.ToList();
        var segments = new List<AdjustmentSegmentBreakdown>();
        decimal rawPreviousTotal = 0m;
        decimal rawRevisedTotal = 0m;

        int divisor = request.CalculationMethod == AdjustmentCalculationMethod.WorkingDayProration
            ? Math.Max(1, totalWorkingDays)
            : totalCalendarDays;

        for (int i = 0; i < orderedPoints.Count - 1; i++)
        {
            var segStart = orderedPoints[i];
            var segEnd = orderedPoints[i + 1].AddDays(-1);
            if (segEnd < segStart) continue;

            int segCalendarDays = segEnd.DayNumber - segStart.DayNumber + 1;
            int segUnits = request.CalculationMethod == AdjustmentCalculationMethod.WorkingDayProration
                ? CountWorkingDays(segStart, segEnd, request.WorkingDayCalendar)
                : segCalendarDays;

            var prevSeg = FindApplicableSegment(request.HistoricalSegments, segStart, segEnd);
            var revSeg = FindApplicableSegment(request.RevisedSegments, segStart, segEnd);

            decimal prevRate = prevSeg is { IsEligible: true } ? prevSeg.Rate : 0m;
            decimal revRate = revSeg is { IsEligible: true } ? revSeg.Rate : 0m;

            decimal prevEntitlementRaw = ComputeSegmentRawEntitlement(prevRate, prevSeg?.RateType ?? RemunerationRateType.MonthlyFixed, segUnits, divisor, request.CalculationMethod);
            decimal revEntitlementRaw = ComputeSegmentRawEntitlement(revRate, revSeg?.RateType ?? RemunerationRateType.MonthlyFixed, segUnits, divisor, request.CalculationMethod);

            rawPreviousTotal += prevEntitlementRaw;
            rawRevisedTotal += revEntitlementRaw;

            decimal prevRounded = ApplyRounding(prevEntitlementRaw, request.RoundingMode, request.RoundingPrecision);
            decimal revRounded = ApplyRounding(revEntitlementRaw, request.RoundingMode, request.RoundingPrecision);
            decimal segDeltaRaw = revEntitlementRaw - prevEntitlementRaw;
            decimal segDelta = ApplyRounding(segDeltaRaw, request.RoundingMode, request.RoundingPrecision);

            bool segPensionable = request.IsPensionable || (revSeg?.IsPensionable ?? false) || (prevSeg?.IsPensionable ?? false);
            bool segTaxable = request.IsTaxable || (revSeg?.IsTaxable ?? false) || (prevSeg?.IsTaxable ?? false);
            decimal segPensionDelta = (request.PensionEligible && segPensionable)
                ? ApplyRounding(segDelta * request.EmployeePensionRate, request.RoundingMode, request.RoundingPrecision)
                : 0m;
            decimal segTaxDelta = segTaxable && request.MarginalTaxRate > 0m
                ? ApplyRounding(segDelta * request.MarginalTaxRate, request.RoundingMode, request.RoundingPrecision)
                : 0m;

            string formula = FormatSegmentFormula(request.Strategy, request.CalculationMethod, prevRate, revRate, segUnits, divisor, segDelta);

            segments.Add(new AdjustmentSegmentBreakdown(
                SegmentOrder: segments.Count + 1,
                SegmentStart: segStart,
                SegmentEnd: segEnd,
                PeriodTotalDays: divisor,
                SegmentDays: segUnits,
                EligibleAttendedDays: null,
                PreviousRate: prevRate,
                RevisedRate: revRate,
                PreviousEntitlement: prevRounded,
                RevisedEntitlement: revRounded,
                PreviouslyRecognisedAmount: 0m,
                SegmentAdjustmentAmount: segDelta,
                PensionDelta: segPensionDelta,
                TaxDelta: segTaxDelta,
                FormulaDescription: formula
            ));
        }

        decimal previousTotalEntitlement = ApplyRounding(rawPreviousTotal, request.RoundingMode, request.RoundingPrecision);
        decimal correctTotalEntitlement = ApplyRounding(rawRevisedTotal, request.RoundingMode, request.RoundingPrecision);

        // 3. Apply configured strategy & reconciliation principle:
        //    OutstandingAdjustment = CorrectEntitlement - PreviouslyRecognised - ExistingNonDuplicatedAdjustments
        decimal basePayment = request.BasePaymentAmount;
        decimal outstanding;

        switch (request.Strategy)
        {
            case SalaryAdjustmentStrategy.NewSalaryPlusOldDifference:
            {
                // Base payment is the new monthly rate (latest revised rate in period) if not explicitly supplied.
                if (basePayment == 0m)
                {
                    var latestRevised = request.RevisedSegments
                        .Where(s => s.IsEligible && s.EffectiveFrom <= periodEnd && (!s.EffectiveTo.HasValue || s.EffectiveTo.Value >= periodStart))
                        .OrderByDescending(s => s.EffectiveFrom)
                        .FirstOrDefault();
                    basePayment = latestRevised?.Rate ?? 0m;
                }

                // Exact difference formula: Sum over segments of (SegmentRevisedRate - BasePayment) * SegUnits / Divisor
                // For a single mid-month change from Old (17 days) to New (13 days) with Base = New:
                // Segment 1 (Old): (Old - New) * 17 / 30; Segment 2 (New): (New - New) * 13 / 30 = 0
                // => (Old - New) * 17 / 30 = MVR 351.83!
                decimal rawDiff = 0m;
                for (int i = 0; i < segments.Count; i++)
                {
                    var seg = segments[i];
                    decimal segDiffRaw = ((seg.RevisedRate - basePayment) * seg.SegmentDays) / divisor;
                    rawDiff += segDiffRaw;
                    decimal segDiffRounded = ApplyRounding(segDiffRaw, request.RoundingMode, request.RoundingPrecision);
                    if (seg.RevisedRate != basePayment)
                    {
                        segments[i] = seg with
                        {
                            SegmentAdjustmentAmount = segDiffRounded,
                            FormulaDescription = string.Format(
                                CultureInfo.InvariantCulture,
                                "({0:N2} - {1:N2}) × {2} ÷ {3} = {4:+0.00;-0.00;0.00}",
                                seg.RevisedRate, basePayment, seg.SegmentDays, divisor, segDiffRounded)
                        };
                    }
                    else
                    {
                        segments[i] = seg with
                        {
                            SegmentAdjustmentAmount = 0m,
                            FormulaDescription = string.Format(
                                CultureInfo.InvariantCulture,
                                "Covered by base payment ({0:N2}) for {1} days",
                                basePayment, seg.SegmentDays)
                        };
                    }
                }

                decimal recognisedExcludingBase = request.PreviouslyRecognisedAmount > 0m
                    ? request.PreviouslyRecognisedAmount - basePayment
                    : 0m;
                outstanding = ApplyRounding(rawDiff, request.RoundingMode, request.RoundingPrecision)
                    - recognisedExcludingBase
                    - request.ExistingNonDuplicatedAdjustments;
                break;
            }

            case SalaryAdjustmentStrategy.OldSalaryPlusNewDifference:
            {
                if (basePayment == 0m)
                {
                    var initialOld = request.HistoricalSegments
                        .Where(s => s.IsEligible && s.EffectiveFrom <= periodEnd && (!s.EffectiveTo.HasValue || s.EffectiveTo.Value >= periodStart))
                        .OrderBy(s => s.EffectiveFrom)
                        .FirstOrDefault();
                    basePayment = initialOld?.Rate ?? 0m;
                }

                decimal rawDiff = 0m;
                for (int i = 0; i < segments.Count; i++)
                {
                    var seg = segments[i];
                    decimal segDiffRaw = ((seg.RevisedRate - basePayment) * seg.SegmentDays) / divisor;
                    rawDiff += segDiffRaw;
                    decimal segDiffRounded = ApplyRounding(segDiffRaw, request.RoundingMode, request.RoundingPrecision);
                    segments[i] = seg with
                    {
                        SegmentAdjustmentAmount = segDiffRounded,
                        FormulaDescription = string.Format(
                            CultureInfo.InvariantCulture,
                            "({0:N2} - {1:N2}) × {2} ÷ {3} = {4:+0.00;-0.00;0.00}",
                            seg.RevisedRate, basePayment, seg.SegmentDays, divisor, segDiffRounded)
                    };
                }

                decimal recognisedExcludingBase = request.PreviouslyRecognisedAmount > 0m
                    ? request.PreviouslyRecognisedAmount - basePayment
                    : 0m;
                outstanding = ApplyRounding(rawDiff, request.RoundingMode, request.RoundingPrecision)
                    - recognisedExcludingBase
                    - request.ExistingNonDuplicatedAdjustments;
                break;
            }

            case SalaryAdjustmentStrategy.DirectSegmented:
            case SalaryAdjustmentStrategy.RetroactiveArrearsRecovery:
            default:
            {
                decimal previouslyRecognised = request.PreviouslyRecognisedAmount > 0m
                    ? request.PreviouslyRecognisedAmount
                    : (request.Strategy == SalaryAdjustmentStrategy.RetroactiveArrearsRecovery ? previousTotalEntitlement : 0m);

                // Keep exact precision on raw difference before rounding so DirectSegmented == NewSalaryPlusOldDifference
                decimal rawOutstanding = (rawRevisedTotal - previouslyRecognised) - request.ExistingNonDuplicatedAdjustments;
                outstanding = ApplyRounding(rawOutstanding, request.RoundingMode, request.RoundingPrecision);
                break;
            }
        }

        outstanding = ApplyRounding(outstanding, request.RoundingMode, request.RoundingPrecision);

        decimal eePensionDelta = (request.PensionEligible && request.IsPensionable)
            ? ApplyRounding(outstanding * request.EmployeePensionRate, request.RoundingMode, request.RoundingPrecision)
            : 0m;
        decimal erPensionDelta = (request.PensionEligible && request.IsPensionable)
            ? ApplyRounding(outstanding * request.EmployerPensionRate, request.RoundingMode, request.RoundingPrecision)
            : 0m;
        decimal taxDelta = (request.IsTaxable && request.MarginalTaxRate > 0m)
            ? ApplyRounding(outstanding * request.MarginalTaxRate, request.RoundingMode, request.RoundingPrecision)
            : 0m;

        return new ComponentAdjustmentCalculationResult(
            ComponentCode: request.ComponentCode,
            ComponentName: request.ComponentName,
            ComponentType: request.ComponentType,
            Strategy: request.Strategy,
            CalculationMethod: request.CalculationMethod,
            PeriodStart: periodStart,
            PeriodEnd: periodEnd,
            PeriodTotalDays: divisor,
            BasePaymentAmount: basePayment,
            PreviousTotalEntitlement: previousTotalEntitlement,
            CorrectTotalEntitlement: correctTotalEntitlement,
            PreviouslyRecognisedAmount: request.PreviouslyRecognisedAmount,
            ExistingNonDuplicatedAdjustments: request.ExistingNonDuplicatedAdjustments,
            OutstandingAdjustmentAmount: outstanding,
            Direction: outstanding >= 0m ? AdjustmentDirection.Addition : AdjustmentDirection.DeductionRecovery,
            EmployeePensionDelta: eePensionDelta,
            EmployerPensionDelta: erPensionDelta,
            TaxDelta: taxDelta,
            PolicyVersion: request.PolicyVersion,
            Segments: segments
        );
    }

    public ManualAdjustmentPreviewResult PreviewManualAdjustment(
        ManualAdjustmentCalculationRequest request,
        PayComponentPolicy? componentPolicy = null)
    {
        var roundingMode = componentPolicy?.RoundingMode ?? request.RoundingMode;
        var precision = componentPolicy?.RoundingPrecision ?? request.RoundingPrecision;

        decimal rawAmount;
        string formula;

        switch (request.CalculationMethod)
        {
            case AdjustmentCalculationMethod.FixedAmount:
            case AdjustmentCalculationMethod.FullReversal:
            case AdjustmentCalculationMethod.PartialReversal:
                rawAmount = Math.Abs(request.FixedAmount ?? request.Rate);
                formula = string.Format(CultureInfo.InvariantCulture, "Fixed amount: {0:N2}", rawAmount);
                break;

            case AdjustmentCalculationMethod.RateTimesQuantity:
            case AdjustmentCalculationMethod.ActualAttendanceBased:
                rawAmount = Math.Abs(request.Rate * request.Quantity);
                formula = string.Format(CultureInfo.InvariantCulture, "{0:N2} × {1:0.##} = {2:N2}", request.Rate, request.Quantity, rawAmount);
                break;

            case AdjustmentCalculationMethod.Percentage:
                rawAmount = Math.Abs(request.Rate * (request.Quantity / 100m));
                formula = string.Format(CultureInfo.InvariantCulture, "{0:N2} × {1:0.##}% = {2:N2}", request.Rate, request.Quantity, rawAmount);
                break;

            case AdjustmentCalculationMethod.CalendarDayProration:
            case AdjustmentCalculationMethod.WorkingDayProration:
            default:
                if (request.EffectiveFrom.HasValue && request.EffectiveTo.HasValue &&
                    request.PeriodStart.HasValue && request.PeriodEnd.HasValue &&
                    request.EffectiveTo.Value >= request.EffectiveFrom.Value &&
                    request.PeriodEnd.Value >= request.PeriodStart.Value)
                {
                    int periodDays = request.PeriodEnd.Value.DayNumber - request.PeriodStart.Value.DayNumber + 1;
                    int effDays = request.EffectiveTo.Value.DayNumber - request.EffectiveFrom.Value.DayNumber + 1;
                    rawAmount = Math.Abs((request.Rate / periodDays) * effDays);
                    formula = string.Format(CultureInfo.InvariantCulture, "{0:N2} × {1} ÷ {2} = {3:N2}", request.Rate, effDays, periodDays, rawAmount);
                }
                else
                {
                    rawAmount = Math.Abs(request.FixedAmount ?? (request.Rate * request.Quantity));
                    formula = string.Format(CultureInfo.InvariantCulture, "Prorated amount: {0:N2}", rawAmount);
                }
                break;
        }

        decimal absRounded = ApplyRounding(rawAmount, roundingMode, precision);
        decimal signedManual = request.Direction == AdjustmentDirection.DeductionRecovery ? -absRounded : absRounded;
        decimal originalAuto = request.OriginalCalculatedAmount ?? 0m;
        decimal finalPayable = ApplyRounding(originalAuto + signedManual, roundingMode, precision);

        decimal eePension = request.IsPensionable
            ? ApplyRounding(signedManual * request.EmployeePensionRate, roundingMode, precision)
            : 0m;
        decimal erPension = request.IsPensionable
            ? ApplyRounding(signedManual * request.EmployerPensionRate, roundingMode, precision)
            : 0m;

        decimal minorThreshold = componentPolicy?.MinorAdjustmentThreshold ?? 500m;
        decimal majorThreshold = componentPolicy?.MajorAdjustmentThreshold ?? 5000m;

        AdjustmentRiskLevel risk;
        if (absRounded >= majorThreshold * 2m)
            risk = AdjustmentRiskLevel.Critical;
        else if (absRounded >= majorThreshold)
            risk = AdjustmentRiskLevel.Major;
        else if (absRounded >= minorThreshold)
            risk = AdjustmentRiskLevel.Minor;
        else
            risk = AdjustmentRiskLevel.Low;

        bool requiresSecondApproval = (componentPolicy?.RequireSecondApprovalAboveMajor ?? true) && absRounded >= majorThreshold;

        return new ManualAdjustmentPreviewResult(
            CalculatedManualAmount: absRounded,
            SignedManualAmount: signedManual,
            OriginalCalculatedAmount: originalAuto,
            FinalPayableAmount: finalPayable,
            EmployeePensionImpact: eePension,
            EmployerPensionImpact: erPension,
            IsPensionable: request.IsPensionable,
            IsTaxable: request.IsTaxable,
            RiskLevel: risk,
            RequiresSecondApproval: requiresSecondApproval,
            FormulaDescription: formula
        );
    }

    public decimal ApplyRounding(decimal value, FinancialRoundingMode mode, int precision = 2)
    {
        precision = Math.Clamp(precision, 0, 6);
        return mode switch
        {
            FinancialRoundingMode.ToEven => Math.Round(value, precision, MidpointRounding.ToEven),
            FinancialRoundingMode.Floor => FloorDecimal(value, precision),
            FinancialRoundingMode.Ceiling => CeilingDecimal(value, precision),
            _ => Math.Round(value, precision, MidpointRounding.AwayFromZero)
        };
    }

    private ComponentAdjustmentCalculationResult CalculateAttendanceBasedAdjustment(ComponentAdjustmentCalculationRequest request)
    {
        var periodStart = request.Period.CalculationStartDate;
        var periodEnd = request.Period.CalculationEndDate;
        int eligibleDays = Math.Max(0, request.EligibleAttendedDays ?? 0);
        int prevPaidDays = Math.Max(0, request.PreviouslyPaidAttendedDays ?? 0);

        var revisedSeg = request.RevisedSegments
            .Where(s => s.IsEligible && s.EffectiveFrom <= periodEnd && (!s.EffectiveTo.HasValue || s.EffectiveTo.Value >= periodStart))
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefault();

        var prevSeg = request.HistoricalSegments
            .Where(s => s.IsEligible && s.EffectiveFrom <= periodEnd && (!s.EffectiveTo.HasValue || s.EffectiveTo.Value >= periodStart))
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefault();

        decimal revisedRate = revisedSeg?.Rate ?? 0m;
        decimal previousRate = prevSeg?.Rate ?? 0m;

        decimal previousEntitlement = ApplyRounding(previousRate * prevPaidDays, request.RoundingMode, request.RoundingPrecision);
        decimal correctEntitlement = ApplyRounding(revisedRate * eligibleDays, request.RoundingMode, request.RoundingPrecision);
        decimal recognised = request.PreviouslyRecognisedAmount > 0m ? request.PreviouslyRecognisedAmount : previousEntitlement;
        decimal outstanding = ApplyRounding(correctEntitlement - recognised - request.ExistingNonDuplicatedAdjustments, request.RoundingMode, request.RoundingPrecision);

        decimal eePension = (request.PensionEligible && request.IsPensionable)
            ? ApplyRounding(outstanding * request.EmployeePensionRate, request.RoundingMode, request.RoundingPrecision)
            : 0m;
        decimal erPension = (request.PensionEligible && request.IsPensionable)
            ? ApplyRounding(outstanding * request.EmployerPensionRate, request.RoundingMode, request.RoundingPrecision)
            : 0m;
        decimal taxDelta = (request.IsTaxable && request.MarginalTaxRate > 0m)
            ? ApplyRounding(outstanding * request.MarginalTaxRate, request.RoundingMode, request.RoundingPrecision)
            : 0m;

        var segment = new AdjustmentSegmentBreakdown(
            SegmentOrder: 1,
            SegmentStart: revisedSeg?.EffectiveFrom > periodStart ? revisedSeg.EffectiveFrom : periodStart,
            SegmentEnd: revisedSeg?.EffectiveTo < periodEnd ? revisedSeg.EffectiveTo.Value : periodEnd,
            PeriodTotalDays: request.Period.TotalCalendarDays,
            SegmentDays: eligibleDays,
            EligibleAttendedDays: eligibleDays,
            PreviousRate: previousRate,
            RevisedRate: revisedRate,
            PreviousEntitlement: previousEntitlement,
            RevisedEntitlement: correctEntitlement,
            PreviouslyRecognisedAmount: recognised,
            SegmentAdjustmentAmount: outstanding,
            PensionDelta: eePension,
            TaxDelta: taxDelta,
            FormulaDescription: string.Format(
                CultureInfo.InvariantCulture,
                "Actual eligible attended days: {0} × {1:N2} = {2:N2} (less recognised {3:N2})",
                eligibleDays, revisedRate, correctEntitlement, recognised)
        );

        return new ComponentAdjustmentCalculationResult(
            ComponentCode: request.ComponentCode,
            ComponentName: request.ComponentName,
            ComponentType: request.ComponentType,
            Strategy: request.Strategy,
            CalculationMethod: AdjustmentCalculationMethod.ActualAttendanceBased,
            PeriodStart: periodStart,
            PeriodEnd: periodEnd,
            PeriodTotalDays: request.Period.TotalCalendarDays,
            BasePaymentAmount: request.BasePaymentAmount,
            PreviousTotalEntitlement: previousEntitlement,
            CorrectTotalEntitlement: correctEntitlement,
            PreviouslyRecognisedAmount: recognised,
            ExistingNonDuplicatedAdjustments: request.ExistingNonDuplicatedAdjustments,
            OutstandingAdjustmentAmount: outstanding,
            Direction: outstanding >= 0m ? AdjustmentDirection.Addition : AdjustmentDirection.DeductionRecovery,
            EmployeePensionDelta: eePension,
            EmployerPensionDelta: erPension,
            TaxDelta: taxDelta,
            PolicyVersion: request.PolicyVersion,
            Segments: [segment]
        );
    }

    private static void CollectCutPoints(
        SortedSet<DateOnly> cutPoints,
        IReadOnlyList<RemunerationSegmentInput> segments,
        DateOnly periodStart,
        DateOnly periodEnd)
    {
        foreach (var seg in segments)
        {
            if (seg.EffectiveFrom > periodStart && seg.EffectiveFrom <= periodEnd)
                cutPoints.Add(seg.EffectiveFrom);
            if (seg.EffectiveTo.HasValue)
            {
                var afterEnd = seg.EffectiveTo.Value.AddDays(1);
                if (afterEnd > periodStart && afterEnd <= periodEnd)
                    cutPoints.Add(afterEnd);
            }
        }
    }

    private static RemunerationSegmentInput? FindApplicableSegment(
        IReadOnlyList<RemunerationSegmentInput> segments,
        DateOnly segStart,
        DateOnly segEnd)
    {
        return segments
            .Where(s => s.EffectiveFrom <= segStart && (!s.EffectiveTo.HasValue || s.EffectiveTo.Value >= segEnd))
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefault();
    }

    private static decimal ComputeSegmentRawEntitlement(
        decimal rate,
        RemunerationRateType rateType,
        int segmentUnits,
        int periodDivisor,
        AdjustmentCalculationMethod method)
    {
        if (rate == 0m) return 0m;
        if (method == AdjustmentCalculationMethod.FixedAmount || rateType == RemunerationRateType.FixedOneOff)
            return rate;
        if (rateType == RemunerationRateType.DailyRate || method == AdjustmentCalculationMethod.RateTimesQuantity)
            return rate * segmentUnits;
        if (periodDivisor <= 0) return 0m;
        return (rate * segmentUnits) / periodDivisor;
    }

    private static int CountWorkingDays(DateOnly start, DateOnly end, IReadOnlyDictionary<DateOnly, bool>? calendar)
    {
        int count = 0;
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            if (calendar != null && calendar.TryGetValue(d, out bool isWorking))
            {
                if (isWorking) count++;
                continue;
            }
            if (d.DayOfWeek is not (DayOfWeek.Friday or DayOfWeek.Saturday))
                count++;
        }
        return count;
    }

    private static string FormatSegmentFormula(
        SalaryAdjustmentStrategy strategy,
        AdjustmentCalculationMethod method,
        decimal prevRate,
        decimal revRate,
        int segUnits,
        int divisor,
        decimal segDelta)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "({0:N2} - {1:N2}) × {2} ÷ {3} = {4:+0.00;-0.00;0.00} [{5}/{6}]",
            revRate, prevRate, segUnits, divisor, segDelta, strategy, method);
    }

    private static decimal FloorDecimal(decimal value, int precision)
    {
        decimal factor = (decimal)Math.Pow(10, precision);
        return Math.Floor(value * factor) / factor;
    }

    private static decimal CeilingDecimal(decimal value, int precision)
    {
        decimal factor = (decimal)Math.Pow(10, precision);
        return Math.Ceiling(value * factor) / factor;
    }
}
