using System;
using System.Collections.Generic;
using HRM.Models.Payroll;

namespace HRM.Application.Features.Payroll;

/// <summary>
/// Configurable component-specific payroll calculation period resolver.
/// Supports calendar-month, custom monthly boundaries, cross-month cycles, month offsets,
/// attendance-based periods, inclusive/exclusive boundaries, leap years, and contiguity validation.
/// </summary>
public sealed class PayComponentPeriodResolver : IPayComponentPeriodResolver
{
    public ResolvedComponentPeriod ResolvePeriod(
        string componentCode,
        int paymentYear,
        int paymentMonth,
        PayComponentPeriodPolicy? policy = null,
        IReadOnlySet<DateOnly>? holidays = null)
    {
        if (paymentMonth < 1 || paymentMonth > 12)
            throw new ArgumentOutOfRangeException(nameof(paymentMonth), "Payment month must be between 1 and 12.");

        var paymentAnchor = new DateOnly(paymentYear, paymentMonth, 1);

        if (policy == null || policy.PeriodType == PayComponentPeriodType.CalendarMonth)
        {
            var startMonth = paymentAnchor.AddMonths(policy?.StartMonthOffset ?? 0);
            var endMonth = paymentAnchor.AddMonths(policy?.EndMonthOffset ?? 0);
            var start = new DateOnly(startMonth.Year, startMonth.Month, 1);
            var end = new DateOnly(endMonth.Year, endMonth.Month, DateTime.DaysInMonth(endMonth.Year, endMonth.Month));
            DateOnly? cutoff = ResolveCutoffDate(paymentAnchor, policy);
            return BuildResolved(componentCode, paymentYear, paymentMonth, start, end, cutoff,
                policy?.PeriodType ?? PayComponentPeriodType.CalendarMonth,
                policy?.BoundaryInclusivity ?? BoundaryInclusivity.InclusiveInclusive,
                policy?.UseActualAttendanceRecords ?? false,
                policy?.PolicyVersion ?? "1.0",
                holidays);
        }

        var startAnchor = paymentAnchor.AddMonths(policy.StartMonthOffset);
        var endAnchor = paymentAnchor.AddMonths(policy.EndMonthOffset);

        int startDay = ClampDay(startAnchor.Year, startAnchor.Month, policy.StartDayOfMonth <= 0 ? 1 : policy.StartDayOfMonth);
        int endDay = policy.EndDayOfMonth <= 0
            ? DateTime.DaysInMonth(endAnchor.Year, endAnchor.Month)
            : ClampDay(endAnchor.Year, endAnchor.Month, policy.EndDayOfMonth);

        var rawStart = new DateOnly(startAnchor.Year, startAnchor.Month, startDay);
        var rawEnd = new DateOnly(endAnchor.Year, endAnchor.Month, endDay);

        // Apply boundary inclusivity semantics
        var effectiveStart = policy.BoundaryInclusivity == BoundaryInclusivity.ExclusiveInclusive
            ? rawStart.AddDays(1)
            : rawStart;
        var effectiveEnd = policy.BoundaryInclusivity == BoundaryInclusivity.InclusiveExclusive
            ? rawEnd.AddDays(-1)
            : rawEnd;

        if (effectiveEnd < effectiveStart)
        {
            throw new InvalidOperationException(
                $"Invalid period policy '{policy.PolicyName}' for component '{componentCode}': resolved end date ({effectiveEnd:yyyy-MM-dd}) is before start date ({effectiveStart:yyyy-MM-dd}).");
        }

        DateOnly? resolvedCutoff = ResolveCutoffDate(paymentAnchor, policy);

        return BuildResolved(
            componentCode,
            paymentYear,
            paymentMonth,
            effectiveStart,
            effectiveEnd,
            resolvedCutoff,
            policy.PeriodType,
            policy.BoundaryInclusivity,
            policy.UseActualAttendanceRecords,
            policy.PolicyVersion,
            holidays);
    }

    public PeriodContiguityValidationResult ValidateSuccessivePeriods(
        PayComponentPeriodPolicy policy,
        int year,
        int month)
    {
        var current = ResolvePeriod(policy.ComponentCode, year, month, policy);
        var nextAnchor = new DateOnly(year, month, 1).AddMonths(1);
        var next = ResolvePeriod(policy.ComponentCode, nextAnchor.Year, nextAnchor.Month, policy);

        int diff = next.CalculationStartDate.DayNumber - current.CalculationEndDate.DayNumber;
        if (diff == 1)
        {
            return new PeriodContiguityValidationResult(
                IsValid: true,
                ErrorMessage: null,
                PreviousPeriodEnd: current.CalculationEndDate,
                NextPeriodStart: next.CalculationStartDate,
                GapOrOverlapDays: 0);
        }

        if (diff <= 0)
        {
            int overlapDays = 1 - diff;
            return new PeriodContiguityValidationResult(
                IsValid: false,
                ErrorMessage: $"Successive periods overlap by {overlapDays} day(s): current ends {current.CalculationEndDate:yyyy-MM-dd}, next starts {next.CalculationStartDate:yyyy-MM-dd}.",
                PreviousPeriodEnd: current.CalculationEndDate,
                NextPeriodStart: next.CalculationStartDate,
                GapOrOverlapDays: -overlapDays);
        }

        int gapDays = diff - 1;
        return new PeriodContiguityValidationResult(
            IsValid: false,
            ErrorMessage: $"Successive periods leave a gap of {gapDays} day(s): current ends {current.CalculationEndDate:yyyy-MM-dd}, next starts {next.CalculationStartDate:yyyy-MM-dd}.",
            PreviousPeriodEnd: current.CalculationEndDate,
            NextPeriodStart: next.CalculationStartDate,
            GapOrOverlapDays: gapDays);
    }

    public List<ResolvedComponentPeriod> ResolvePeriodsInRange(
        string componentCode,
        DateOnly effectiveFrom,
        DateOnly throughDate,
        PayComponentPeriodPolicy? policy = null,
        IReadOnlySet<DateOnly>? holidays = null)
    {
        var results = new List<ResolvedComponentPeriod>();
        if (throughDate < effectiveFrom) return results;

        // Scan from 1 month before effectiveFrom to 1 month after throughDate to capture cross-month cycles
        var cursor = new DateOnly(effectiveFrom.Year, effectiveFrom.Month, 1).AddMonths(-1);
        var limit = new DateOnly(throughDate.Year, throughDate.Month, 1).AddMonths(1);

        while (cursor <= limit)
        {
            var resolved = ResolvePeriod(componentCode, cursor.Year, cursor.Month, policy, holidays);
            if (resolved.CalculationEndDate >= effectiveFrom && resolved.CalculationStartDate <= throughDate)
            {
                results.Add(resolved);
            }
            cursor = cursor.AddMonths(1);
        }

        return results;
    }

    private static ResolvedComponentPeriod BuildResolved(
        string componentCode,
        int paymentYear,
        int paymentMonth,
        DateOnly start,
        DateOnly end,
        DateOnly? cutoff,
        PayComponentPeriodType periodType,
        BoundaryInclusivity inclusivity,
        bool useActualAttendance,
        string policyVersion,
        IReadOnlySet<DateOnly>? holidays)
    {
        int totalDays = end.DayNumber - start.DayNumber + 1;
        int workingDays = CountWorkingDays(start, end, holidays);
        return new ResolvedComponentPeriod(
            ComponentCode: componentCode,
            PaymentYear: paymentYear,
            PaymentMonth: paymentMonth,
            CalculationStartDate: start,
            CalculationEndDate: end,
            CutoffDate: cutoff,
            TotalCalendarDays: totalDays,
            WorkingDays: workingDays,
            PeriodType: periodType,
            BoundaryInclusivity: inclusivity,
            UseActualAttendanceRecords: useActualAttendance,
            PolicyVersion: policyVersion);
    }

    private static DateOnly? ResolveCutoffDate(DateOnly paymentAnchor, PayComponentPeriodPolicy? policy)
    {
        if (policy?.CutoffDayOfMonth is not > 0) return null;
        var cutoffAnchor = paymentAnchor.AddMonths(policy.CutoffMonthOffset);
        int day = ClampDay(cutoffAnchor.Year, cutoffAnchor.Month, policy.CutoffDayOfMonth.Value);
        return new DateOnly(cutoffAnchor.Year, cutoffAnchor.Month, day);
    }

    private static int ClampDay(int year, int month, int requestedDay)
    {
        int daysInMonth = DateTime.DaysInMonth(year, month);
        return Math.Clamp(requestedDay, 1, daysInMonth);
    }

    public static int CountWorkingDays(DateOnly start, DateOnly end, IReadOnlySet<DateOnly>? holidays = null)
    {
        if (end < start) return 0;
        int count = 0;
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            // Maldives official weekend is Friday & Saturday
            if (d.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday) continue;
            if (holidays != null && holidays.Contains(d)) continue;
            count++;
        }
        return count;
    }
}
