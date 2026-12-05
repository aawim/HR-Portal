using System;
using System.Collections.Generic;

namespace HRM.Models.Payroll;

/// <summary>
/// Configurable component-specific payroll calculation period policy (PAY_ComponentPeriodPolicies).
/// Separates each component's calculation period from the payroll payment period.
/// </summary>
public sealed class PayComponentPeriodPolicy
{
    public int PayComponentPeriodPolicyId { get; set; }
    public int OrganisationId { get; set; }
    public string ComponentCode { get; set; } = string.Empty;
    public string PolicyName { get; set; } = string.Empty;
    public PayComponentPeriodType PeriodType { get; set; } = PayComponentPeriodType.CalendarMonth;

    /// <summary>
    /// Start day of month (1-31). For CalendarMonth, defaults to 1.
    /// For cross-month cycles (e.g. 16th of previous month to 15th of current month), StartDay = 16, StartMonthOffset = -1.
    /// </summary>
    public int StartDayOfMonth { get; set; } = 1;

    /// <summary>
    /// End day of month (1-31, or 0 for last day of the resolved end month).
    /// </summary>
    public int EndDayOfMonth { get; set; } = 0;

    /// <summary>
    /// Month offset relative to the payroll payment period month for the start date (e.g. -1 for previous month, 0 for same month).
    /// </summary>
    public int StartMonthOffset { get; set; } = 0;

    /// <summary>
    /// Month offset relative to the payroll payment period month for the end date (e.g. 0 for same month, -1 for previous month).
    /// </summary>
    public int EndMonthOffset { get; set; } = 0;

    /// <summary>
    /// Optional payroll cutoff day offset or explicit day of month.
    /// </summary>
    public int? CutoffDayOfMonth { get; set; }
    public int CutoffMonthOffset { get; set; } = 0;

    /// <summary>
    /// Optional adjustment processing period offset in months.
    /// </summary>
    public int AdjustmentPeriodMonthOffset { get; set; } = 0;

    public BoundaryInclusivity BoundaryInclusivity { get; set; } = BoundaryInclusivity.InclusiveInclusive;
    public bool UseActualAttendanceRecords { get; set; }
    public bool ValidateContiguousPeriods { get; set; } = true;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public string PolicyVersion { get; set; } = "1.0";
    public int? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public int? OperationLogId { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

/// <summary>
/// Component-level financial, pension, tax, strategy, rounding, and threshold policy (PAY_ComponentPolicies).
/// </summary>
public sealed class PayComponentPolicy
{
    public int PayComponentPolicyId { get; set; }
    public int OrganisationId { get; set; }
    public string ComponentCode { get; set; } = string.Empty;
    public string ComponentName { get; set; } = string.Empty;
    public SalaryComponentType ComponentType { get; set; } = SalaryComponentType.FixedAllowance;
    public AdjustmentCalculationMethod DefaultCalculationMethod { get; set; } = AdjustmentCalculationMethod.CalendarDayProration;
    public SalaryAdjustmentStrategy DefaultSalaryStrategy { get; set; } = SalaryAdjustmentStrategy.NewSalaryPlusOldDifference;
    public bool IsPensionable { get; set; }
    public bool IsTaxable { get; set; } = true;
    public bool IsProratable { get; set; } = true;
    public bool IsAttendanceBased { get; set; }
    public bool AllowManualAdjustment { get; set; } = true;
    public bool AllowPolicyOverride { get; set; }
    public decimal MinorAdjustmentThreshold { get; set; } = 500m;
    public decimal MajorAdjustmentThreshold { get; set; } = 5000m;
    public bool RequireSecondApprovalAboveMajor { get; set; } = true;
    public FinancialRoundingMode RoundingMode { get; set; } = FinancialRoundingMode.AwayFromZero;
    public int RoundingPrecision { get; set; } = 2;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public string PolicyVersion { get; set; } = "1.0";
    public int? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public int? OperationLogId { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

/// <summary>
/// Effective-dated remuneration history at employee, job, position, and component level (PAY_EmployeeRemunerationHistories).
/// Historical rows are never overwritten; changes close the prior EffectiveTo and insert a new version.
/// </summary>
public sealed class EmployeeRemunerationHistory
{
    public int EmployeeRemunerationHistoryId { get; set; }
    public int OrganisationId { get; set; }
    public int? DivisionStructureId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public int? PositionId { get; set; }
    public int? PositionMatrixId { get; set; }
    public int? JobMatrixId { get; set; }
    public int? StepNumber { get; set; }
    public string? GradeCode { get; set; }
    public string ComponentCode { get; set; } = string.Empty;
    public string ComponentName { get; set; } = string.Empty;
    public SalaryComponentType ComponentType { get; set; } = SalaryComponentType.BasicSalary;
    public decimal Rate { get; set; }
    public RemunerationRateType RateType { get; set; } = RemunerationRateType.MonthlyFixed;
    public int CurrencyTypeId { get; set; } = 1;
    public bool IsPensionable { get; set; }
    public bool IsTaxable { get; set; } = true;
    public bool IsProratable { get; set; } = true;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public RemunerationRevisionSourceType SourceType { get; set; } = RemunerationRevisionSourceType.NewAppointment;
    public string? SourceReference { get; set; }
    public int? SourceEntityId { get; set; }
    public string? Remarks { get; set; }
    public int? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public int? OperationLogId { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

/// <summary>
/// Header representing a detected or recorded remuneration revision event (PAY_RemunerationRevisions).
/// </summary>
public sealed class RemunerationRevision
{
    public int RemunerationRevisionId { get; set; }
    public int OrganisationId { get; set; }
    public int? DivisionStructureId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public int? PreviousJobId { get; set; }
    public int? PreviousPositionId { get; set; }
    public int? NewPositionId { get; set; }
    public int? PreviousStepNumber { get; set; }
    public int? NewStepNumber { get; set; }
    public string RevisionCode { get; set; } = string.Empty;
    public RemunerationRevisionSourceType SourceType { get; set; }
    public string SourceReference { get; set; } = string.Empty;
    public int? SourceEntityId { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public bool IsApprovedSourceTransaction { get; set; }
    public RemunerationRevisionStatus Status { get; set; } = RemunerationRevisionStatus.Detected;
    public string? Summary { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public int? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EvaluatedAtUtc { get; set; }
    public int? OperationLogId { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<RemunerationRevisionItem> Items { get; set; } = new List<RemunerationRevisionItem>();
}

/// <summary>
/// Component-level before/after delta inside a remuneration revision (PAY_RemunerationRevisionItems).
/// </summary>
public sealed class RemunerationRevisionItem
{
    public int RemunerationRevisionItemId { get; set; }
    public int RemunerationRevisionId { get; set; }
    public string ComponentCode { get; set; } = string.Empty;
    public string ComponentName { get; set; } = string.Empty;
    public SalaryComponentType ComponentType { get; set; }
    public RemunerationRateType RateType { get; set; } = RemunerationRateType.MonthlyFixed;
    public decimal PreviousRate { get; set; }
    public decimal NewRate { get; set; }
    public decimal RateDelta { get; set; }
    public bool WasEligible { get; set; }
    public bool IsEligible { get; set; }
    public bool IsPensionable { get; set; }
    public bool IsTaxable { get; set; } = true;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }

    public RemunerationRevision? RemunerationRevision { get; set; }
}

/// <summary>
/// Segment-by-segment calculation breakdown for a payroll adjustment (PAY_PayrollAdjustmentDetails).
/// </summary>
public sealed class PayrollAdjustmentDetail
{
    public int PayrollAdjustmentDetailId { get; set; }
    public int PayrollAdjustmentId { get; set; }
    public int SegmentOrder { get; set; }
    public DateOnly SegmentStart { get; set; }
    public DateOnly SegmentEnd { get; set; }
    public int PeriodTotalDays { get; set; }
    public int SegmentDays { get; set; }
    public int? EligibleAttendedDays { get; set; }
    public decimal PreviousRate { get; set; }
    public decimal RevisedRate { get; set; }
    public decimal PreviousEntitlement { get; set; }
    public decimal RevisedEntitlement { get; set; }
    public decimal PreviouslyRecognisedAmount { get; set; }
    public decimal SegmentAdjustmentAmount { get; set; }
    public decimal PensionDelta { get; set; }
    public decimal TaxDelta { get; set; }
    public string? FormulaDescription { get; set; }
    public string? PolicyVersion { get; set; }

    public PayrollAdjustment? PayrollAdjustment { get; set; }
}

/// <summary>
/// Configurable adjustment reason catalogue (PAY_AdjustmentReasons).
/// </summary>
public sealed class AdjustmentReason
{
    public int AdjustmentReasonId { get; set; }
    public int OrganisationId { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public string ReasonName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public AdjustmentOriginType ApplicableOrigin { get; set; } = AdjustmentOriginType.ManualAdjustment;
    public AdjustmentRiskLevel DefaultRiskLevel { get; set; } = AdjustmentRiskLevel.Low;
    public bool RequiresSupportingDocument { get; set; }
    public bool RequiresSecondApproval { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Immutable approval & state transition trail for payroll adjustments (PAY_PayrollAdjustmentApprovals).
/// </summary>
public sealed class PayrollAdjustmentApproval
{
    public int PayrollAdjustmentApprovalId { get; set; }
    public int PayrollAdjustmentId { get; set; }
    public int OrganisationId { get; set; }
    public int ApprovalStep { get; set; } = 1;
    public string Action { get; set; } = string.Empty; // Submitted, Reviewed, Returned, Verified, Approved, Rejected, Deferred, Reversed, Cancelled
    public PayrollAdjustmentStatus FromStatus { get; set; }
    public PayrollAdjustmentStatus ToStatus { get; set; }
    public int ActorUserId { get; set; }
    public string? ActorName { get; set; }
    public string? Comment { get; set; }
    public DateTime ActionAtUtc { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }

    public PayrollAdjustment? PayrollAdjustment { get; set; }
}

/// <summary>
/// Immutable calculation snapshot storing full inputs, policy versions, and output hash (PAY_PayrollCalculationSnapshots).
/// </summary>
public sealed class PayrollCalculationSnapshot
{
    public int PayrollCalculationSnapshotId { get; set; }
    public int OrganisationId { get; set; }
    public int? PayrollRunId { get; set; }
    public int? PayrollPeriodId { get; set; }
    public int? PayrollAdjustmentId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public string SnapshotType { get; set; } = "AdjustmentCalculation";
    public string PolicyVersion { get; set; } = "1.0";
    public string ContentHash { get; set; } = string.Empty;
    public string InputsJson { get; set; } = string.Empty;
    public string OutputsJson { get; set; } = string.Empty;
    public bool IsFinalised { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public int? CreatedByUserId { get; set; }
}

/// <summary>
/// Transactional outbox for reliable processing of remuneration change events (PAY_RemunerationChangeOutbox).
/// </summary>
public sealed class RemunerationChangeOutbox
{
    public long OutboxId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public RemunerationRevisionSourceType SourceType { get; set; }
    public string SourceReference { get; set; } = string.Empty;
    public DateOnly EffectiveDate { get; set; }
    public string PayloadJson { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending"; // Pending, Processing, Processed, Failed
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAtUtc { get; set; }
}
