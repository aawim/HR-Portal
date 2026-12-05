namespace HRM.Models.Payroll;

public enum PayrollRunType
{
    RegularMonthly = 1,
    Supplementary = 2,
    OffCycle = 3,
    FinalSettlement = 4,
    ArrearsAdjustment = 5
}

public enum PayrollPeriodStatus
{
    Draft = 1,
    Open = 2,
    Locked = 3,
    Closed = 4,
    Archived = 5
}

public enum PayrollRunStatus
{
    Draft = 1,
    Preparing = 2,
    ReadyForCalculation = 3,
    Queued = 4,
    Calculating = 5,
    Calculated = 6,
    ValidationFailed = 7,
    ReadyForReview = 8,
    UnderReview = 9,
    Approved = 10,
    Finalised = 11,
    PaymentPrepared = 12,
    PaymentSubmitted = 13,
    PartiallyPaid = 14,
    Paid = 15,
    Closed = 16,
    Cancelled = 17,
    Failed = 18
}

public enum PayrollBatchStatus
{
    Pending = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4,
    Retrying = 5,
    Cancelled = 6
}

public enum SalaryComponentType
{
    BasicSalary = 1,
    FixedAllowance = 2,
    VariableAllowance = 3,
    DutyAllowance = 4,
    ShiftAllowance = 5,
    Overtime = 6,
    Bonus = 7,
    Reimbursement = 8,
    EmployeePension = 9,
    EmployeeTax = 10,
    UnpaidLeaveDeduction = 11,
    SalaryAdvanceDeduction = 12,
    LoanDeduction = 13,
    OtherDeduction = 14,
    EmployerPension = 15,
    EmployerStatutory = 16,
    AttendanceLatenessDeduction = 17,
    AttendanceAbsenceDeduction = 18,
    SalaryAdjustment = 19,
    AllowanceAdjustment = 20,
    PensionAdjustment = 21,
    TaxAdjustment = 22,
    AttendanceAllowance = 23,
    RecoveryDeduction = 24
}

public enum CalculationMethodType
{
    FlatAmount = 1,
    PercentageOfBasic = 2,
    PercentageOfGross = 3,
    PositionGradeMatrix = 4,
    DailyRateProration = 5,
    HourlyRateOvertime = 6
}

public enum PayrollJobType
{
    PrepareSnapshot = 1,
    CalculateBatch = 2,
    ValidateRun = 3,
    FinaliseRun = 4,
    GeneratePayslips = 5,
    PreparePayments = 6
}

public enum PayrollJobStatus
{
    Pending = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4,
    RetryScheduled = 5,
    Cancelled = 6
}

public enum PaymentBatchStatus
{
    Draft = 1,
    Prepared = 2,
    Exported = 3,
    Submitted = 4,
    PartiallyPaid = 5,
    Reconciled = 6,
    Failed = 7
}

public enum PayrollIssueSeverity
{
    Warning = 1,
    Blocking = 2
}

public enum PayComponentPeriodType
{
    CalendarMonth = 1,
    CustomMonthlyBoundary = 2,
    CrossMonthCycle = 3,
    AttendanceBased = 4,
    AdjustmentPeriod = 5
}

public enum BoundaryInclusivity
{
    InclusiveInclusive = 1,
    InclusiveExclusive = 2,
    ExclusiveInclusive = 3
}

public enum RemunerationRateType
{
    MonthlyFixed = 1,
    DailyRate = 2,
    HourlyRate = 3,
    PerEligibleAttendedDay = 4,
    PercentageOfBasic = 5,
    FixedOneOff = 6
}

public enum RemunerationRevisionSourceType
{
    PositionChange = 1,
    Promotion = 2,
    Downgrade = 3,
    JobMatrixStepProgression = 4,
    SalaryIncrement = 5,
    InternalTransfer = 6,
    ExternalTransfer = 7,
    NewAppointment = 8,
    Resignation = 9,
    Termination = 10,
    BackdatedHrTransaction = 11,
    AllowanceEligibilityChange = 12,
    AttendanceCorrection = 13,
    UnpaidLeaveCorrection = 14,
    ApprovedPayrollCorrection = 15,
    ManualOverride = 16
}

public enum RemunerationRevisionStatus
{
    Detected = 1,
    PendingEvaluation = 2,
    Evaluated = 3,
    AdjustmentsGenerated = 4,
    Applied = 5,
    Superseded = 6,
    Cancelled = 7
}

public enum AdjustmentDirection
{
    Addition = 1,
    DeductionRecovery = 2
}

public enum AdjustmentCalculationMethod
{
    CalendarDayProration = 1,
    WorkingDayProration = 2,
    ActualAttendanceBased = 3,
    FixedAmount = 4,
    RateTimesQuantity = 5,
    Percentage = 6,
    EntitlementDifference = 7,
    FullReversal = 8,
    PartialReversal = 9
}

public enum SalaryAdjustmentStrategy
{
    NewSalaryPlusOldDifference = 1,
    OldSalaryPlusNewDifference = 2,
    DirectSegmented = 3,
    RetroactiveArrearsRecovery = 4
}

public enum PayrollAdjustmentStatus
{
    Draft = 1,
    Submitted = 2,
    UnderReview = 3,
    ReturnedForCorrection = 4,
    Verified = 5,
    Approved = 6,
    Rejected = 7,
    Deferred = 8,
    AppliedToPayroll = 9,
    Finalised = 10,
    Reversed = 11,
    Cancelled = 12
}

public enum AdjustmentOriginType
{
    AutomaticRevision = 1,
    ManualAdjustment = 2,
    RetroactiveCorrection = 3,
    Reversal = 4,
    SystemRecovery = 5
}

public enum AdjustmentRiskLevel
{
    Low = 1,
    Minor = 2,
    Major = 3,
    Critical = 4
}

public enum FinancialRoundingMode
{
    AwayFromZero = 1,
    ToEven = 2,
    Floor = 3,
    Ceiling = 4
}
