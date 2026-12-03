using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Application.Features.Payroll;
using HRM.Models;
using HRM.Models.Payroll;
using HRM.Services.Payroll;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HRM.Api.UnitTests;

public sealed class PayrollAdjustmentEngineTests
{
    private static DbContextOptions<HrmTeContext> CreateDbOptions() =>
        new DbContextOptionsBuilder<HrmTeContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

    private sealed class TestDbContextFactory(DbContextOptions<HrmTeContext> options) : IDbContextFactory<HrmTeContext>
    {
        public HrmTeContext CreateDbContext() => new(options);
        public Task<HrmTeContext> CreateDbContextAsync(System.Threading.CancellationToken ct = default) => Task.FromResult(new HrmTeContext(options));
    }

    // -------------------------------------------------------------------------
    // 1. EXACT REFERENCE SCENARIO (18 Nov 2026 Mid-Month Position Change)
    // -------------------------------------------------------------------------

    [Fact]
    public void ReferenceScenario_Nov2026_PositionChange_ProducesExactSalaryAllowanceAndCombinedAdjustments()
    {
        var resolver = new PayComponentPeriodResolver();
        var calculator = new PayrollAdjustmentCalculator();

        var novPeriod = resolver.ResolvePeriod("BASIC", 2026, 11);
        Assert.Equal(new DateOnly(2026, 11, 1), novPeriod.CalculationStartDate);
        Assert.Equal(new DateOnly(2026, 11, 30), novPeriod.CalculationEndDate);
        Assert.Equal(30, novPeriod.TotalCalendarDays);

        var effDate = new DateOnly(2026, 11, 18); // 17 old days (1-17), 13 new days (18-30)

        // 1) Basic Salary: Old 23,015.87 -> New 22,395.00
        //    Formula: (23,015.87 - 22,395.00) * 17 / 30 = +351.83
        var basicResult = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            ComponentCode: "BASIC",
            ComponentName: "Basic Salary",
            ComponentType: SalaryComponentType.BasicSalary,
            Period: novPeriod,
            Strategy: SalaryAdjustmentStrategy.NewSalaryPlusOldDifference,
            CalculationMethod: AdjustmentCalculationMethod.CalendarDayProration,
            HistoricalSegments:
            [
                new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 23015.87m, RemunerationRateType.MonthlyFixed, true, true, true)
            ],
            RevisedSegments:
            [
                new(new DateOnly(2026, 11, 1), effDate.AddDays(-1), 23015.87m, RemunerationRateType.MonthlyFixed, true, true, true),
                new(effDate, new DateOnly(2026, 11, 30), 22395.00m, RemunerationRateType.MonthlyFixed, true, true, true)
            ],
            PreviouslyRecognisedAmount: 0m,
            ExistingNonDuplicatedAdjustments: 0m,
            BasePaymentAmount: 22395.00m,
            EmployeePensionRate: 0.07m,
            EmployerPensionRate: 0.07m,
            PensionEligible: true,
            IsPensionable: true,
            IsTaxable: true
        ));

        Assert.Equal(351.83m, basicResult.OutstandingAdjustmentAmount);
        Assert.Equal(22746.83m, basicResult.BasePaymentAmount + basicResult.OutstandingAdjustmentAmount);
        Assert.Equal(22746.83m, basicResult.CorrectTotalEntitlement);
        // Pension delta calculated independently from 7% policy (351.83 * 0.07 = 24.63)
        Assert.Equal(24.63m, basicResult.EmployeePensionDelta);
        Assert.Equal(24.63m, basicResult.EmployerPensionDelta);

        // 2) Job Allowance: Newly applicable from 18 Nov at 12,825.00 -> +5,557.50
        var jobAllowanceResult = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            ComponentCode: "ALLW_JOB",
            ComponentName: "Job Allowance",
            ComponentType: SalaryComponentType.FixedAllowance,
            Period: novPeriod,
            Strategy: SalaryAdjustmentStrategy.RetroactiveArrearsRecovery,
            CalculationMethod: AdjustmentCalculationMethod.CalendarDayProration,
            HistoricalSegments:
            [
                new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 0m, RemunerationRateType.MonthlyFixed, false, false, true)
            ],
            RevisedSegments:
            [
                new(new DateOnly(2026, 11, 1), effDate.AddDays(-1), 0m, RemunerationRateType.MonthlyFixed, false, false, true),
                new(effDate, new DateOnly(2026, 11, 30), 12825.00m, RemunerationRateType.MonthlyFixed, true, false, true)
            ],
            PreviouslyRecognisedAmount: 0m,
            ExistingNonDuplicatedAdjustments: 0m,
            IsPensionable: false,
            IsTaxable: true
        ));

        Assert.Equal(5557.50m, jobAllowanceResult.OutstandingAdjustmentAmount);

        // 3) Mobile Phone Allowance: Ceases from 18 Nov (previously 1,000.00) -> -433.33
        var mobileResult = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            ComponentCode: "ALLW_MOBILE",
            ComponentName: "Mobile Phone Allowance",
            ComponentType: SalaryComponentType.FixedAllowance,
            Period: novPeriod,
            Strategy: SalaryAdjustmentStrategy.RetroactiveArrearsRecovery,
            CalculationMethod: AdjustmentCalculationMethod.CalendarDayProration,
            HistoricalSegments:
            [
                new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 1000.00m, RemunerationRateType.MonthlyFixed, true, false, true)
            ],
            RevisedSegments:
            [
                new(new DateOnly(2026, 11, 1), effDate.AddDays(-1), 1000.00m, RemunerationRateType.MonthlyFixed, true, false, true),
                new(effDate, new DateOnly(2026, 11, 30), 0m, RemunerationRateType.MonthlyFixed, false, false, true)
            ],
            PreviouslyRecognisedAmount: 1000.00m,
            ExistingNonDuplicatedAdjustments: 0m,
            IsPensionable: false,
            IsTaxable: true
        ));

        Assert.Equal(-433.33m, mobileResult.OutstandingAdjustmentAmount);
        Assert.Equal(AdjustmentDirection.DeductionRecovery, mobileResult.Direction);

        // 4) Living Allowance: Ceases from 18 Nov (previously 7,595.24) -> -3,291.27
        var livingResult = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            ComponentCode: "ALLW_LIVING",
            ComponentName: "Living Allowance",
            ComponentType: SalaryComponentType.FixedAllowance,
            Period: novPeriod,
            Strategy: SalaryAdjustmentStrategy.RetroactiveArrearsRecovery,
            CalculationMethod: AdjustmentCalculationMethod.CalendarDayProration,
            HistoricalSegments:
            [
                new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 7595.24m, RemunerationRateType.MonthlyFixed, true, false, true)
            ],
            RevisedSegments:
            [
                new(new DateOnly(2026, 11, 1), effDate.AddDays(-1), 7595.24m, RemunerationRateType.MonthlyFixed, true, false, true),
                new(effDate, new DateOnly(2026, 11, 30), 0m, RemunerationRateType.MonthlyFixed, false, false, true)
            ],
            PreviouslyRecognisedAmount: 7595.24m,
            ExistingNonDuplicatedAdjustments: 0m,
            IsPensionable: false,
            IsTaxable: true
        ));

        Assert.Equal(-3291.27m, livingResult.OutstandingAdjustmentAmount);
        Assert.Equal(AdjustmentDirection.DeductionRecovery, livingResult.Direction);

        // 5) Combined Net Adjustment Before Deductions: +351.83 + 5,557.50 - 433.33 - 3,291.27 = +2,184.73
        decimal combinedNetAdjustment =
            basicResult.OutstandingAdjustmentAmount +
            jobAllowanceResult.OutstandingAdjustmentAmount +
            mobileResult.OutstandingAdjustmentAmount +
            livingResult.OutstandingAdjustmentAmount;
        Assert.Equal(2184.73m, combinedNetAdjustment);

        // 6) Attendance Allowance: 345 per eligible attended day (actual attendance records, NOT 13 calendar days)
        var attPolicy = new PayComponentPeriodPolicy
        {
            ComponentCode = "ALLW_ATTENDANCE",
            PeriodType = PayComponentPeriodType.AttendanceBased,
            UseActualAttendanceRecords = true,
            StartDayOfMonth = 1,
            EndDayOfMonth = 0
        };
        var attPeriod = resolver.ResolvePeriod("ALLW_ATTENDANCE", 2026, 11, attPolicy);
        var attendanceResult = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            ComponentCode: "ALLW_ATTENDANCE",
            ComponentName: "Attendance Allowance",
            ComponentType: SalaryComponentType.AttendanceAllowance,
            Period: attPeriod,
            Strategy: SalaryAdjustmentStrategy.DirectSegmented,
            CalculationMethod: AdjustmentCalculationMethod.ActualAttendanceBased,
            HistoricalSegments: [],
            RevisedSegments:
            [
                new(effDate, new DateOnly(2026, 11, 30), 345.00m, RemunerationRateType.PerEligibleAttendedDay, true, false, true)
            ],
            PreviouslyRecognisedAmount: 0m,
            ExistingNonDuplicatedAdjustments: 0m,
            EligibleAttendedDays: 9,
            PreviouslyPaidAttendedDays: 0
        ));

        Assert.Equal(3105.00m, attendanceResult.OutstandingAdjustmentAmount); // 9 * 345 = 3,105.00 (not 13 * 345)
        Assert.Equal(9, attendanceResult.Segments[0].EligibleAttendedDays);
    }

    // -------------------------------------------------------------------------
    // 2. ALL FOUR STRATEGIES PRODUCE IDENTICAL TOTAL ENTITLEMENT
    // -------------------------------------------------------------------------

    [Fact]
    public void AllFourStrategies_ProduceIdenticalTotalEntitlement_ForSameRevisionScenario()
    {
        var resolver = new PayComponentPeriodResolver();
        var calculator = new PayrollAdjustmentCalculator();
        var novPeriod = resolver.ResolvePeriod("BASIC", 2026, 11);
        var effDate = new DateOnly(2026, 11, 18);

        List<RemunerationSegmentInput> historical = [new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 23015.87m, RemunerationRateType.MonthlyFixed, true, true, true)];
        List<RemunerationSegmentInput> revised =
        [
            new(new DateOnly(2026, 11, 1), effDate.AddDays(-1), 23015.87m, RemunerationRateType.MonthlyFixed, true, true, true),
            new(effDate, new DateOnly(2026, 11, 30), 22395.00m, RemunerationRateType.MonthlyFixed, true, true, true)
        ];

        var s1 = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            "BASIC", "Basic Salary", SalaryComponentType.BasicSalary, novPeriod,
            SalaryAdjustmentStrategy.NewSalaryPlusOldDifference, AdjustmentCalculationMethod.CalendarDayProration,
            historical, revised, 0m, 0m, BasePaymentAmount: 22395.00m));

        var s2 = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            "BASIC", "Basic Salary", SalaryComponentType.BasicSalary, novPeriod,
            SalaryAdjustmentStrategy.OldSalaryPlusNewDifference, AdjustmentCalculationMethod.CalendarDayProration,
            historical, revised, 0m, 0m, BasePaymentAmount: 23015.87m));

        var s3 = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            "BASIC", "Basic Salary", SalaryComponentType.BasicSalary, novPeriod,
            SalaryAdjustmentStrategy.DirectSegmented, AdjustmentCalculationMethod.CalendarDayProration,
            historical, revised, 0m, 0m));

        var s4 = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            "BASIC", "Basic Salary", SalaryComponentType.BasicSalary, novPeriod,
            SalaryAdjustmentStrategy.RetroactiveArrearsRecovery, AdjustmentCalculationMethod.CalendarDayProration,
            historical, revised, 23015.87m, 0m));

        Assert.Equal(22746.83m, s1.BasePaymentAmount + s1.OutstandingAdjustmentAmount);
        Assert.Equal(22746.83m, s2.BasePaymentAmount + s2.OutstandingAdjustmentAmount);
        Assert.Equal(22746.83m, s3.OutstandingAdjustmentAmount);
        Assert.Equal(22746.83m, 23015.87m + s4.OutstandingAdjustmentAmount);
    }

    // -------------------------------------------------------------------------
    // 3. CROSS-MONTH CYCLES, CONTIGUITY VALIDATION, FEBRUARY & LEAP YEARS
    // -------------------------------------------------------------------------

    [Fact]
    public void PeriodResolver_HandlesCrossMonthCycles_LeapYears_AndRejectsOverlapOrGap()
    {
        var resolver = new PayComponentPeriodResolver();

        // Valid contiguous cross-month cycle: 16th previous month to 15th current month
        var validCrossMonth = new PayComponentPeriodPolicy
        {
            ComponentCode = "BASIC",
            PolicyName = "Mid-Month Basic Cycle",
            PeriodType = PayComponentPeriodType.CrossMonthCycle,
            StartDayOfMonth = 16,
            StartMonthOffset = -1,
            EndDayOfMonth = 15,
            EndMonthOffset = 0,
            BoundaryInclusivity = BoundaryInclusivity.InclusiveInclusive
        };

        var mar2024 = resolver.ResolvePeriod("BASIC", 2024, 3, validCrossMonth); // Leap year Feb has 29 days
        Assert.Equal(new DateOnly(2024, 2, 16), mar2024.CalculationStartDate);
        Assert.Equal(new DateOnly(2024, 3, 15), mar2024.CalculationEndDate);
        Assert.Equal(29, mar2024.TotalCalendarDays); // Feb 16..29 (14) + Mar 1..15 (15) = 29

        var mar2026 = resolver.ResolvePeriod("BASIC", 2026, 3, validCrossMonth); // Non-leap year Feb has 28 days
        Assert.Equal(28, mar2026.TotalCalendarDays); // Feb 16..28 (13) + Mar 1..15 (15) = 28

        var contiguityValid = resolver.ValidateSuccessivePeriods(validCrossMonth, 2026, 2);
        Assert.True(contiguityValid.IsValid);
        Assert.Equal(0, contiguityValid.GapOrOverlapDays);

        // Invalid overlapping 15th-to-16th inclusive cycle must be rejected
        var invalidOverlap = new PayComponentPeriodPolicy
        {
            ComponentCode = "BASIC",
            PolicyName = "Overlapping 15-16 Cycle",
            PeriodType = PayComponentPeriodType.CrossMonthCycle,
            StartDayOfMonth = 15,
            StartMonthOffset = -1,
            EndDayOfMonth = 16,
            EndMonthOffset = 0,
            BoundaryInclusivity = BoundaryInclusivity.InclusiveInclusive
        };
        var overlapCheck = resolver.ValidateSuccessivePeriods(invalidOverlap, 2026, 2);
        Assert.False(overlapCheck.IsValid);
        Assert.True(overlapCheck.GapOrOverlapDays < 0);
    }

    // -------------------------------------------------------------------------
    // 4. START-OF-MONTH, END-OF-MONTH, MULTIPLE CHANGES IN ONE MONTH & SALARY INCREASE
    // -------------------------------------------------------------------------

    [Fact]
    public void Calculator_HandlesMultipleChangesInOneMonth_StartAndEndOfMonth_AndIncreases()
    {
        var resolver = new PayComponentPeriodResolver();
        var calculator = new PayrollAdjustmentCalculator();
        var nov = resolver.ResolvePeriod("BASIC", 2026, 11);

        // Three segments in Nov: days 1-10 (10d) @ 15,000; days 11-20 (10d) @ 18,000; days 21-30 (10d) @ 21,000
        // Correct total = 5,000 + 6,000 + 7,000 = 18,000.00; Previously paid = 15,000.00 -> Adj = +3,000.00
        var multi = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            "BASIC", "Basic Salary", SalaryComponentType.BasicSalary, nov,
            SalaryAdjustmentStrategy.RetroactiveArrearsRecovery, AdjustmentCalculationMethod.CalendarDayProration,
            HistoricalSegments: [new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 15000m, RemunerationRateType.MonthlyFixed, true, true, true)],
            RevisedSegments:
            [
                new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 10), 15000m, RemunerationRateType.MonthlyFixed, true, true, true),
                new(new DateOnly(2026, 11, 11), new DateOnly(2026, 11, 20), 18000m, RemunerationRateType.MonthlyFixed, true, true, true),
                new(new DateOnly(2026, 11, 21), new DateOnly(2026, 11, 30), 21000m, RemunerationRateType.MonthlyFixed, true, true, true)
            ],
            PreviouslyRecognisedAmount: 15000m,
            ExistingNonDuplicatedAdjustments: 0m));

        Assert.Equal(18000.00m, multi.CorrectTotalEntitlement);
        Assert.Equal(3000.00m, multi.OutstandingAdjustmentAmount);
        Assert.Equal(3, multi.Segments.Count);

        // Start-of-month increase: 15,000 -> 18,000 from Nov 1 -> +3,000.00
        var startOfMonth = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            "BASIC", "Basic Salary", SalaryComponentType.BasicSalary, nov,
            SalaryAdjustmentStrategy.RetroactiveArrearsRecovery, AdjustmentCalculationMethod.CalendarDayProration,
            [new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 15000m, RemunerationRateType.MonthlyFixed, true, true, true)],
            [new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 18000m, RemunerationRateType.MonthlyFixed, true, true, true)],
            15000m, 0m));
        Assert.Equal(3000.00m, startOfMonth.OutstandingAdjustmentAmount);

        // End-of-month change: Nov 30 (1 day) 15,000 -> 18,000 -> +100.00
        var endOfMonth = calculator.CalculateComponentAdjustment(new ComponentAdjustmentCalculationRequest(
            "BASIC", "Basic Salary", SalaryComponentType.BasicSalary, nov,
            SalaryAdjustmentStrategy.RetroactiveArrearsRecovery, AdjustmentCalculationMethod.CalendarDayProration,
            [new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 15000m, RemunerationRateType.MonthlyFixed, true, true, true)],
            [
                new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 29), 15000m, RemunerationRateType.MonthlyFixed, true, true, true),
                new(new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 30), 18000m, RemunerationRateType.MonthlyFixed, true, true, true)
            ],
            15000m, 0m));
        Assert.Equal(100.00m, endOfMonth.OutstandingAdjustmentAmount);
    }

    // -------------------------------------------------------------------------
    // 5. REMUNERATION HISTORY (STEP PROGRESSION SAME JOBID, NO OVERWRITE, OVERLAP BLOCK)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task RemunerationHistory_StepProgressionSameJobId_ClosesPriorAndPreservesHistory()
    {
        var factory = new TestDbContextFactory(CreateDbOptions());
        var svc = new RemunerationHistoryService(factory, NullLogger<RemunerationHistoryService>.Instance);

        await svc.RecordRemunerationAsync(1, new RecordRemunerationHistoryInput(
            IndividualId: 100, JobId: 50, DivisionStructureId: 5, PositionId: 10, PositionMatrixId: 2, JobMatrixId: 3,
            StepNumber: 1, GradeCode: "G5", ComponentCode: "BASIC", ComponentName: "Basic Salary",
            ComponentType: SalaryComponentType.BasicSalary, Rate: 20000m, RateType: RemunerationRateType.MonthlyFixed,
            IsPensionable: true, IsTaxable: true, IsProratable: true,
            EffectiveFrom: new DateOnly(2026, 1, 1), EffectiveTo: null,
            SourceType: RemunerationRevisionSourceType.NewAppointment, SourceReference: "APPT-001"), actorUserId: 1);

        // Step progression retaining same JobId = 50
        await svc.RecordRemunerationAsync(1, new RecordRemunerationHistoryInput(
            IndividualId: 100, JobId: 50, DivisionStructureId: 5, PositionId: 10, PositionMatrixId: 2, JobMatrixId: 3,
            StepNumber: 2, GradeCode: "G5", ComponentCode: "BASIC", ComponentName: "Basic Salary",
            ComponentType: SalaryComponentType.BasicSalary, Rate: 21500m, RateType: RemunerationRateType.MonthlyFixed,
            IsPensionable: true, IsTaxable: true, IsProratable: true,
            EffectiveFrom: new DateOnly(2026, 11, 15), EffectiveTo: null,
            SourceType: RemunerationRevisionSourceType.JobMatrixStepProgression, SourceReference: "STEP-002"), actorUserId: 1);

        var history = await svc.GetEmployeeHistoryAsync(1, 100, 50, "BASIC");
        Assert.Equal(2, history.Count);
        var older = history.Single(h => h.StepNumber == 1);
        var newer = history.Single(h => h.StepNumber == 2);
        Assert.Equal(new DateOnly(2026, 11, 14), older.EffectiveTo);
        Assert.Null(newer.EffectiveTo);
        Assert.Equal(20000m, older.Rate);
        Assert.Equal(21500m, newer.Rate);

        // Conflicting overlapping period must throw
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.RecordRemunerationAsync(1, new RecordRemunerationHistoryInput(
            IndividualId: 100, JobId: 50, DivisionStructureId: 5, PositionId: 10, PositionMatrixId: 2, JobMatrixId: 3,
            StepNumber: 3, GradeCode: "G5", ComponentCode: "BASIC", ComponentName: "Basic Salary",
            ComponentType: SalaryComponentType.BasicSalary, Rate: 22000m, RateType: RemunerationRateType.MonthlyFixed,
            IsPensionable: true, IsTaxable: true, IsProratable: true,
            EffectiveFrom: new DateOnly(2026, 6, 1), EffectiveTo: new DateOnly(2026, 6, 30),
            SourceType: RemunerationRevisionSourceType.SalaryIncrement, SourceReference: "CONFLICT"), actorUserId: 1));
    }

    // -------------------------------------------------------------------------
    // 6. REVISION EVALUATION, DUPLICATE PREVENTION, MAKER-CHECKER, MANUAL LAYERING,
    //    FINALISED PROTECTION, LINKED REVERSAL, TENANT ISOLATION, PERIOD LOCKING
    // -------------------------------------------------------------------------

    [Fact]
    public async Task EndToEndLifecycle_MakerChecker_ManualLayering_Reversal_And_TenantIsolation()
    {
        var options = CreateDbOptions();
        var factory = new TestDbContextFactory(options);
        var resolver = new PayComponentPeriodResolver();
        var calculator = new PayrollAdjustmentCalculator();

        var revisionSvc = new RemunerationRevisionService(factory, resolver, calculator, NullLogger<RemunerationRevisionService>.Instance);
        var adjSvc = new PayrollAdjustmentService(factory, resolver, NullLogger<PayrollAdjustmentService>.Instance);
        var manualSvc = new ManualPayrollAdjustmentService(factory, calculator, NullLogger<ManualPayrollAdjustmentService>.Instance);

        await using (var db = await factory.CreateDbContextAsync())
        {
            db.PayrollPeriods.Add(new PayrollPeriod
            {
                PayrollPeriodId = 1,
                OrganisationId = 1,
                PeriodYear = 2026,
                PeriodMonth = 11,
                PeriodStartDate = new DateOnly(2026, 11, 1),
                PeriodEndDate = new DateOnly(2026, 11, 30),
                AttendanceCutoffDate = new DateOnly(2026, 11, 25),
                AdjustmentCutoffDate = new DateOnly(2026, 11, 25),
                PaymentDate = new DateOnly(2026, 11, 30),
                PeriodStatus = PayrollPeriodStatus.Open
            });
            db.PayrollPeriods.Add(new PayrollPeriod
            {
                PayrollPeriodId = 2,
                OrganisationId = 1,
                PeriodYear = 2026,
                PeriodMonth = 12,
                PeriodStartDate = new DateOnly(2026, 12, 1),
                PeriodEndDate = new DateOnly(2026, 12, 31),
                AttendanceCutoffDate = new DateOnly(2026, 12, 25),
                AdjustmentCutoffDate = new DateOnly(2026, 12, 25),
                PaymentDate = new DateOnly(2026, 12, 31),
                PeriodStatus = PayrollPeriodStatus.Open
            });
            db.PayrollPeriods.Add(new PayrollPeriod
            {
                PayrollPeriodId = 3,
                OrganisationId = 1,
                PeriodYear = 2026,
                PeriodMonth = 10,
                PeriodStartDate = new DateOnly(2026, 10, 1),
                PeriodEndDate = new DateOnly(2026, 10, 31),
                AttendanceCutoffDate = new DateOnly(2026, 10, 25),
                AdjustmentCutoffDate = new DateOnly(2026, 10, 25),
                PaymentDate = new DateOnly(2026, 10, 31),
                PeriodStatus = PayrollPeriodStatus.Locked
            });
            await db.SaveChangesAsync();
        }

        // Unapproved HR transaction cannot generate adjustments
        var unapprovedRev = await revisionSvc.RegisterRevisionAsync(1, new RegisterRemunerationRevisionInput(
            IndividualId: 201, JobId: 70, DivisionStructureId: 1, PreviousJobId: null, PreviousPositionId: 1, NewPositionId: 2,
            PreviousStepNumber: 1, NewStepNumber: 1, SourceType: RemunerationRevisionSourceType.PositionChange,
            SourceReference: "POS-UNAPPROVED", SourceEntityId: 1, EffectiveDate: new DateOnly(2026, 11, 18),
            IsApprovedSourceTransaction: false, Summary: "Draft position change",
            Items: [new("BASIC", "Basic Salary", SalaryComponentType.BasicSalary, RemunerationRateType.MonthlyFixed, 23015.87m, 22395.00m, true, true, true, true)]), actorUserId: 10);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            revisionSvc.EvaluateRevisionAndGenerateAdjustmentsAsync(1, unapprovedRev.RemunerationRevisionId, 1, actorUserId: 10));

        // Approved HR transaction generates exact +351.83 draft adjustment
        var approvedRev = await revisionSvc.RegisterRevisionAsync(1, new RegisterRemunerationRevisionInput(
            IndividualId: 201, JobId: 70, DivisionStructureId: 1, PreviousJobId: null, PreviousPositionId: 1, NewPositionId: 2,
            PreviousStepNumber: 1, NewStepNumber: 1, SourceType: RemunerationRevisionSourceType.PositionChange,
            SourceReference: "POS-2026-11-18", SourceEntityId: 2, EffectiveDate: new DateOnly(2026, 11, 18),
            IsApprovedSourceTransaction: true, Summary: "Approved position change",
            Items: [new("BASIC", "Basic Salary", SalaryComponentType.BasicSalary, RemunerationRateType.MonthlyFixed, 23015.87m, 22395.00m, true, true, true, true)]), actorUserId: 10);

        var generated1 = await revisionSvc.EvaluateRevisionAndGenerateAdjustmentsAsync(1, approvedRev.RemunerationRevisionId, 1, actorUserId: 10);
        Assert.Single(generated1);
        Assert.Equal(351.83m, generated1[0].SignedAmount);

        // Re-evaluating replaces draft rather than creating duplicates
        var generated2 = await revisionSvc.EvaluateRevisionAndGenerateAdjustmentsAsync(1, approvedRev.RemunerationRevisionId, 1, actorUserId: 10);
        Assert.Single(generated2);
        Assert.Equal(generated1[0].PayrollAdjustmentId, generated2[0].PayrollAdjustmentId);

        int autoAdjId = generated1[0].PayrollAdjustmentId;

        // Layer a manual adjustment (+10.00) onto the automatic calculation without overwriting original
        var manualLayered = await manualSvc.CreateManualAdjustmentAsync(1, new CreateManualAdjustmentInput(
            IndividualId: 201, JobId: 70, OriginalPayrollPeriodId: 1, TargetPayrollPeriodId: 1,
            ComponentCode: "BASIC", Description: "Minor rounding correction",
            Direction: AdjustmentDirection.Addition, CalculationMethod: AdjustmentCalculationMethod.FixedAmount,
            Rate: 10.00m, Quantity: 1m, Amount: 10.00m, EffectiveFrom: null, EffectiveTo: null,
            AdjustmentReasonId: null, ReasonText: "Approved minor correction", Remarks: "Memo #42",
            SupportingDocumentRef: "DOC-42", OriginalPayrollLineId: null, LinkedAutomaticAdjustmentId: autoAdjId,
            SubmitImmediately: true), actorUserId: 10);

        Assert.Equal(351.83m, manualLayered.OriginalCalculatedAmount);
        Assert.Equal(10.00m, manualLayered.ManualAdjustmentAmount);
        Assert.Equal(361.83m, manualLayered.FinalPayableAmount);

        // Locked period rejects new manual adjustment
        await Assert.ThrowsAsync<InvalidOperationException>(() => manualSvc.CreateManualAdjustmentAsync(1, new CreateManualAdjustmentInput(
            IndividualId: 201, JobId: 70, OriginalPayrollPeriodId: 3, TargetPayrollPeriodId: 3,
            ComponentCode: "BASIC", Description: "Locked period test",
            Direction: AdjustmentDirection.Addition, CalculationMethod: AdjustmentCalculationMethod.FixedAmount,
            Rate: 50m, Quantity: 1m, Amount: 50m, EffectiveFrom: null, EffectiveTo: null,
            AdjustmentReasonId: null, ReasonText: "Test", Remarks: null,
            SupportingDocumentRef: null, OriginalPayrollLineId: null, LinkedAutomaticAdjustmentId: null), actorUserId: 10));

        // Maker-checker: creator (10) cannot approve own adjustment
        await adjSvc.SubmitAsync(1, autoAdjId, actorUserId: 10);
        await Assert.ThrowsAsync<InvalidOperationException>(() => adjSvc.ApproveAsync(1, autoAdjId, actorUserId: 10));

        // Tenant isolation: Org 2 cannot see or approve Org 1's adjustment
        Assert.Null(await adjSvc.GetAdjustmentByIdAsync(2, autoAdjId));
        await Assert.ThrowsAsync<InvalidOperationException>(() => adjSvc.ApproveAsync(2, autoAdjId, actorUserId: 20));

        // Reviewer (20) approves
        var approvedAdj = await adjSvc.ApproveAsync(1, autoAdjId, actorUserId: 20, "Verified against HR memo");
        Assert.Equal(PayrollAdjustmentStatus.Approved, approvedAdj.Status);

        // Mark finalised and verify immutability + linked reversal
        await using (var db = await factory.CreateDbContextAsync())
        {
            var entity = await db.PayrollAdjustments.FindAsync(autoAdjId);
            entity!.Status = PayrollAdjustmentStatus.Finalised;
            await db.SaveChangesAsync();
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => adjSvc.CancelAsync(1, autoAdjId, actorUserId: 20, "Attempt edit"));

        var reversal = await adjSvc.ReverseFinalisedAsync(1, autoAdjId, targetPayrollPeriodId: 2, actorUserId: 30, "Reversed due to amended effective date");
        Assert.Equal(AdjustmentOriginType.Reversal, reversal.OriginType);
        Assert.Equal(-351.83m, reversal.SignedAmount);
        Assert.Equal(autoAdjId, reversal.OriginalAdjustmentId);
    }

    // -------------------------------------------------------------------------
    // 7. BACKDATED MULTI-MONTH RETROACTIVE RECALCULATION & PAYSLIP RECONCILIATION
    // -------------------------------------------------------------------------

    [Fact]
    public async Task RetroactiveService_RecalculatesMultipleHistoricalMonths_WithoutDuplicates()
    {
        var options = CreateDbOptions();
        var factory = new TestDbContextFactory(options);
        var resolver = new PayComponentPeriodResolver();
        var calculator = new PayrollAdjustmentCalculator();
        var histSvc = new RemunerationHistoryService(factory, NullLogger<RemunerationHistoryService>.Instance);
        var retroSvc = new RetroactivePayrollService(factory, resolver, calculator, NullLogger<RetroactivePayrollService>.Instance);

        await using (var db = await factory.CreateDbContextAsync())
        {
            var sep = new PayrollPeriod { PayrollPeriodId = 10, OrganisationId = 1, PeriodYear = 2026, PeriodMonth = 9, PeriodStartDate = new DateOnly(2026, 9, 1), PeriodEndDate = new DateOnly(2026, 9, 30), AttendanceCutoffDate = new DateOnly(2026, 9, 25), AdjustmentCutoffDate = new DateOnly(2026, 9, 25), PaymentDate = new DateOnly(2026, 9, 30), PeriodStatus = PayrollPeriodStatus.Closed };
            var oct = new PayrollPeriod { PayrollPeriodId = 11, OrganisationId = 1, PeriodYear = 2026, PeriodMonth = 10, PeriodStartDate = new DateOnly(2026, 10, 1), PeriodEndDate = new DateOnly(2026, 10, 31), AttendanceCutoffDate = new DateOnly(2026, 10, 25), AdjustmentCutoffDate = new DateOnly(2026, 10, 25), PaymentDate = new DateOnly(2026, 10, 31), PeriodStatus = PayrollPeriodStatus.Closed };
            var nov = new PayrollPeriod { PayrollPeriodId = 12, OrganisationId = 1, PeriodYear = 2026, PeriodMonth = 11, PeriodStartDate = new DateOnly(2026, 11, 1), PeriodEndDate = new DateOnly(2026, 11, 30), AttendanceCutoffDate = new DateOnly(2026, 11, 25), AdjustmentCutoffDate = new DateOnly(2026, 11, 25), PaymentDate = new DateOnly(2026, 11, 30), PeriodStatus = PayrollPeriodStatus.Open };
            db.PayrollPeriods.AddRange(sep, oct, nov);

            var runSep = new PayrollRun { PayrollRunId = 100, OrganisationId = 1, PayrollPeriodId = 10, Status = PayrollRunStatus.Finalised, Title = "Sep" };
            var runOct = new PayrollRun { PayrollRunId = 101, OrganisationId = 1, PayrollPeriodId = 11, Status = PayrollRunStatus.Finalised, Title = "Oct" };
            db.PayrollRuns.AddRange(runSep, runOct);

            db.PayrollEmployees.Add(new PayrollEmployee
            {
                PayrollEmployeeId = 1000, PayrollRunId = 100, IndividualId = 301, JobId = 80, EmployeeName = "Test Staff",
                Lines = [new PayrollLine { PayrollRunId = 100, ComponentCode = "BASIC", ComponentName = "Basic Salary", ComponentType = SalaryComponentType.BasicSalary, CalculatedAmount = 20000m }]
            });
            db.PayrollEmployees.Add(new PayrollEmployee
            {
                PayrollEmployeeId = 1001, PayrollRunId = 101, IndividualId = 301, JobId = 80, EmployeeName = "Test Staff",
                Lines = [new PayrollLine { PayrollRunId = 101, ComponentCode = "BASIC", ComponentName = "Basic Salary", ComponentType = SalaryComponentType.BasicSalary, CalculatedAmount = 20000m }]
            });
            await db.SaveChangesAsync();
        }

        // Backdated salary increase to 22,000 effective 1 Sep 2026 (2,000 arrears in Sep + 2,000 in Oct)
        await histSvc.RecordRemunerationAsync(1, new RecordRemunerationHistoryInput(
            301, 80, null, null, null, null, 2, "G5", "BASIC", "Basic Salary", SalaryComponentType.BasicSalary,
            22000m, RemunerationRateType.MonthlyFixed, true, true, true, new DateOnly(2026, 9, 1), null,
            RemunerationRevisionSourceType.BackdatedHrTransaction, "BACK-001"), actorUserId: 1);

        var run1 = await retroSvc.RecalculateRetroactiveRangeAsync(1, 301, 80, new DateOnly(2026, 9, 1), targetPayrollPeriodId: 12, actorUserId: 1, SalaryAdjustmentStrategy.RetroactiveArrearsRecovery);
        var sepAdj = run1.Single(a => a.OriginalPayrollPeriodId == 10);
        var octAdj = run1.Single(a => a.OriginalPayrollPeriodId == 11);
        Assert.Equal(2000.00m, sepAdj.SignedAmount);
        Assert.Equal(2000.00m, octAdj.SignedAmount);

        // Re-running replaces drafts cleanly without duplicating rows
        var run2 = await retroSvc.RecalculateRetroactiveRangeAsync(1, 301, 80, new DateOnly(2026, 9, 1), targetPayrollPeriodId: 12, actorUserId: 1, SalaryAdjustmentStrategy.RetroactiveArrearsRecovery);
        Assert.Equal(run1.Count, run2.Count);
    }

    [Fact]
    public void CalculationEngine_ReconcilesPositiveAndNegativeAdjustments_AndRecalculatesPensionWithoutDoubleDeduction()
    {
        var engine = new PayrollCalculationEngine();
        var periodStart = new DateOnly(2026, 11, 1);
        var periodEnd = new DateOnly(2026, 11, 30);

        var input = new EmployeePayrollInputItem(
            JobId: 90,
            IndividualId: 401,
            EmployeeNumber: "EMP-401",
            EmployeeName: "Aishath Mohamed",
            DepartmentName: "HR",
            PositionTitle: "Director",
            GradeCode: "G8",
            StepNumber: 1,
            BasicSalary: 22395.00m,
            CurrencyTypeId: 1,
            BankName: "BML",
            BankBranch: "Male",
            BankAccountNumber: "7700123456",
            AccountHolderName: "Aishath Mohamed",
            JoinedDate: new DateOnly(2020, 1, 1),
            TerminatedDate: null,
            Allowances: [],
            OvertimeClaims: [],
            UnpaidLeaves: [],
            Deductions: [],
            Adjustments:
            [
                new InputAdjustmentItem(1, "BASIC", "Salary Adjustment", 351.83m, IsAddition: true, IsTaxable: true, IsPensionable: true),
                new InputAdjustmentItem(2, "ALLW_JOB", "Job Allowance Adjustment", 5557.50m, IsAddition: true, IsTaxable: true, IsPensionable: false),
                new InputAdjustmentItem(3, "ALLW_MOBILE", "Mobile Phone Adjustment", 433.33m, IsAddition: false, IsTaxable: false, IsPensionable: false),
                new InputAdjustmentItem(4, "ALLW_LIVING", "Living Allowance Adjustment", 3291.27m, IsAddition: false, IsTaxable: false, IsPensionable: false)
            ],
            IsMaldivianCitizen: true,
            DateOfBirth: new DateOnly(1990, 5, 10)
        );

        var outcome = engine.CalculateEmployee(input, periodStart, periodEnd, 0.07m, 0.07m);

        Assert.Empty(outcome.Errors);
        // Gross = 22,395.00 + 351.83 + 5,557.50 = 28,304.33
        Assert.Equal(28304.33m, outcome.GrossEarnings);

        // Pensionable base = 22,395.00 + 351.83 = 22,746.83 -> 7% = 1,592.28
        var penLine = outcome.Lines.Single(l => l.ComponentCode == "PEN_EMP");
        Assert.Equal(22746.83m, penLine.Units);
        Assert.Equal(1592.28m, penLine.CalculatedAmount);

        // Negative adjustments deducted exactly once (433.33 + 3,291.27 = 3,724.60)
        var recoveries = outcome.Lines.Where(l => l.ComponentType == SalaryComponentType.RecoveryDeduction).Sum(l => l.CalculatedAmount);
        Assert.Equal(3724.60m, recoveries);

        // Net = Gross - (Pension + Recoveries + Tax)
        Assert.Equal(outcome.GrossEarnings - outcome.TotalDeductions, outcome.NetSalary);
    }
}
