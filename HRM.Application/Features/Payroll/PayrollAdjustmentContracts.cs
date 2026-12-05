using System;
using System.Collections.Generic;
using HRM.Models.Payroll;

namespace HRM.Application.Features.Payroll;

// --- Component Period & Policy DTOs ---

public sealed record ResolvedComponentPeriod(
    string ComponentCode,
    int PaymentYear,
    int PaymentMonth,
    DateOnly CalculationStartDate,
    DateOnly CalculationEndDate,
    DateOnly? CutoffDate,
    int TotalCalendarDays,
    int WorkingDays,
    PayComponentPeriodType PeriodType,
    BoundaryInclusivity BoundaryInclusivity,
    bool UseActualAttendanceRecords,
    string PolicyVersion
);

public sealed record PeriodContiguityValidationResult(
    bool IsValid,
    string? ErrorMessage,
    DateOnly PreviousPeriodEnd,
    DateOnly NextPeriodStart,
    int GapOrOverlapDays
);

public sealed record PayComponentPeriodPolicyDto(
    int PayComponentPeriodPolicyId,
    int OrganisationId,
    string ComponentCode,
    string PolicyName,
    PayComponentPeriodType PeriodType,
    int StartDayOfMonth,
    int EndDayOfMonth,
    int StartMonthOffset,
    int EndMonthOffset,
    int? CutoffDayOfMonth,
    int CutoffMonthOffset,
    int AdjustmentPeriodMonthOffset,
    BoundaryInclusivity BoundaryInclusivity,
    bool UseActualAttendanceRecords,
    bool ValidateContiguousPeriods,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive,
    string PolicyVersion
);

public sealed record SavePayComponentPeriodPolicyInput(
    int? PayComponentPeriodPolicyId,
    string ComponentCode,
    string PolicyName,
    PayComponentPeriodType PeriodType,
    int StartDayOfMonth,
    int EndDayOfMonth,
    int StartMonthOffset,
    int EndMonthOffset,
    int? CutoffDayOfMonth,
    int CutoffMonthOffset,
    int AdjustmentPeriodMonthOffset,
    BoundaryInclusivity BoundaryInclusivity,
    bool UseActualAttendanceRecords,
    bool ValidateContiguousPeriods,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive,
    string PolicyVersion = "1.0"
);

public sealed record PayComponentPolicyDto(
    int PayComponentPolicyId,
    int OrganisationId,
    string ComponentCode,
    string ComponentName,
    SalaryComponentType ComponentType,
    AdjustmentCalculationMethod DefaultCalculationMethod,
    SalaryAdjustmentStrategy DefaultSalaryStrategy,
    bool IsPensionable,
    bool IsTaxable,
    bool IsProratable,
    bool IsAttendanceBased,
    bool AllowManualAdjustment,
    bool AllowPolicyOverride,
    decimal MinorAdjustmentThreshold,
    decimal MajorAdjustmentThreshold,
    bool RequireSecondApprovalAboveMajor,
    FinancialRoundingMode RoundingMode,
    int RoundingPrecision,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive,
    string PolicyVersion
);

public sealed record SavePayComponentPolicyInput(
    int? PayComponentPolicyId,
    string ComponentCode,
    string ComponentName,
    SalaryComponentType ComponentType,
    AdjustmentCalculationMethod DefaultCalculationMethod,
    SalaryAdjustmentStrategy DefaultSalaryStrategy,
    bool IsPensionable,
    bool IsTaxable,
    bool IsProratable,
    bool IsAttendanceBased,
    bool AllowManualAdjustment,
    bool AllowPolicyOverride,
    decimal MinorAdjustmentThreshold,
    decimal MajorAdjustmentThreshold,
    bool RequireSecondApprovalAboveMajor,
    FinancialRoundingMode RoundingMode,
    int RoundingPrecision,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive,
    string PolicyVersion = "1.0"
);

// --- Effective-Dated Remuneration History DTOs ---

public sealed record EmployeeRemunerationHistoryDto(
    int EmployeeRemunerationHistoryId,
    int OrganisationId,
    int? DivisionStructureId,
    int IndividualId,
    string EmployeeName,
    string EmployeeNumber,
    int JobId,
    int? PositionId,
    int? PositionMatrixId,
    int? JobMatrixId,
    int? StepNumber,
    string? GradeCode,
    string ComponentCode,
    string ComponentName,
    SalaryComponentType ComponentType,
    decimal Rate,
    RemunerationRateType RateType,
    int CurrencyTypeId,
    bool IsPensionable,
    bool IsTaxable,
    bool IsProratable,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive,
    RemunerationRevisionSourceType SourceType,
    string? SourceReference,
    string? Remarks
);

public sealed record RecordRemunerationHistoryInput(
    int IndividualId,
    int JobId,
    int? DivisionStructureId,
    int? PositionId,
    int? PositionMatrixId,
    int? JobMatrixId,
    int? StepNumber,
    string? GradeCode,
    string ComponentCode,
    string ComponentName,
    SalaryComponentType ComponentType,
    decimal Rate,
    RemunerationRateType RateType,
    bool IsPensionable,
    bool IsTaxable,
    bool IsProratable,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    RemunerationRevisionSourceType SourceType,
    string? SourceReference,
    int? SourceEntityId = null,
    string? Remarks = null
);

// --- Remuneration Revision DTOs ---

public sealed record RemunerationRevisionItemDto(
    int RemunerationRevisionItemId,
    string ComponentCode,
    string ComponentName,
    SalaryComponentType ComponentType,
    RemunerationRateType RateType,
    decimal PreviousRate,
    decimal NewRate,
    decimal RateDelta,
    bool WasEligible,
    bool IsEligible,
    bool IsPensionable,
    bool IsTaxable,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo
);

public sealed record RemunerationRevisionDto(
    int RemunerationRevisionId,
    int OrganisationId,
    int IndividualId,
    string EmployeeName,
    int JobId,
    int? PreviousJobId,
    int? PreviousPositionId,
    int? NewPositionId,
    int? PreviousStepNumber,
    int? NewStepNumber,
    string RevisionCode,
    RemunerationRevisionSourceType SourceType,
    string SourceReference,
    DateOnly EffectiveDate,
    bool IsApprovedSourceTransaction,
    RemunerationRevisionStatus Status,
    string? Summary,
    DateTime CreatedAtUtc,
    List<RemunerationRevisionItemDto> Items
);

public sealed record RegisterRemunerationRevisionInput(
    int IndividualId,
    int JobId,
    int? DivisionStructureId,
    int? PreviousJobId,
    int? PreviousPositionId,
    int? NewPositionId,
    int? PreviousStepNumber,
    int? NewStepNumber,
    RemunerationRevisionSourceType SourceType,
    string SourceReference,
    int? SourceEntityId,
    DateOnly EffectiveDate,
    bool IsApprovedSourceTransaction,
    string? Summary,
    List<RegisterRemunerationRevisionItemInput> Items
);

public sealed record RegisterRemunerationRevisionItemInput(
    string ComponentCode,
    string ComponentName,
    SalaryComponentType ComponentType,
    RemunerationRateType RateType,
    decimal PreviousRate,
    decimal NewRate,
    bool WasEligible,
    bool IsEligible,
    bool IsPensionable,
    bool IsTaxable,
    DateOnly? EffectiveTo = null
);

// --- Adjustment Calculation Engine Inputs & Outputs ---

public sealed record RemunerationSegmentInput(
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    decimal Rate,
    RemunerationRateType RateType,
    bool IsEligible,
    bool IsPensionable,
    bool IsTaxable,
    string? SourceReference = null
);

public sealed record ComponentAdjustmentCalculationRequest(
    string ComponentCode,
    string ComponentName,
    SalaryComponentType ComponentType,
    ResolvedComponentPeriod Period,
    SalaryAdjustmentStrategy Strategy,
    AdjustmentCalculationMethod CalculationMethod,
    IReadOnlyList<RemunerationSegmentInput> HistoricalSegments,
    IReadOnlyList<RemunerationSegmentInput> RevisedSegments,
    decimal PreviouslyRecognisedAmount,
    decimal ExistingNonDuplicatedAdjustments,
    decimal BasePaymentAmount = 0m,
    int? EligibleAttendedDays = null,
    int? PreviouslyPaidAttendedDays = null,
    int? WorkingDaysInPeriod = null,
    IReadOnlyDictionary<DateOnly, bool>? WorkingDayCalendar = null,
    decimal EmployeePensionRate = 0.07m,
    decimal EmployerPensionRate = 0.07m,
    bool PensionEligible = true,
    bool IsPensionable = false,
    bool IsTaxable = true,
    decimal MarginalTaxRate = 0m,
    FinancialRoundingMode RoundingMode = FinancialRoundingMode.AwayFromZero,
    int RoundingPrecision = 2,
    string PolicyVersion = "1.0"
);

public sealed record AdjustmentSegmentBreakdown(
    int SegmentOrder,
    DateOnly SegmentStart,
    DateOnly SegmentEnd,
    int PeriodTotalDays,
    int SegmentDays,
    int? EligibleAttendedDays,
    decimal PreviousRate,
    decimal RevisedRate,
    decimal PreviousEntitlement,
    decimal RevisedEntitlement,
    decimal PreviouslyRecognisedAmount,
    decimal SegmentAdjustmentAmount,
    decimal PensionDelta,
    decimal TaxDelta,
    string FormulaDescription
);

public sealed record ComponentAdjustmentCalculationResult(
    string ComponentCode,
    string ComponentName,
    SalaryComponentType ComponentType,
    SalaryAdjustmentStrategy Strategy,
    AdjustmentCalculationMethod CalculationMethod,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    int PeriodTotalDays,
    decimal BasePaymentAmount,
    decimal PreviousTotalEntitlement,
    decimal CorrectTotalEntitlement,
    decimal PreviouslyRecognisedAmount,
    decimal ExistingNonDuplicatedAdjustments,
    decimal OutstandingAdjustmentAmount,
    AdjustmentDirection Direction,
    decimal EmployeePensionDelta,
    decimal EmployerPensionDelta,
    decimal TaxDelta,
    string PolicyVersion,
    List<AdjustmentSegmentBreakdown> Segments
);

public sealed record ManualAdjustmentCalculationRequest(
    string ComponentCode,
    AdjustmentDirection Direction,
    AdjustmentCalculationMethod CalculationMethod,
    decimal Rate,
    decimal Quantity,
    decimal? FixedAmount,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    DateOnly? PeriodStart,
    DateOnly? PeriodEnd,
    decimal? OriginalCalculatedAmount,
    bool IsPensionable,
    bool IsTaxable,
    decimal EmployeePensionRate = 0.07m,
    decimal EmployerPensionRate = 0.07m,
    FinancialRoundingMode RoundingMode = FinancialRoundingMode.AwayFromZero,
    int RoundingPrecision = 2
);

public sealed record ManualAdjustmentPreviewResult(
    decimal CalculatedManualAmount,
    decimal SignedManualAmount,
    decimal OriginalCalculatedAmount,
    decimal FinalPayableAmount,
    decimal EmployeePensionImpact,
    decimal EmployerPensionImpact,
    bool IsPensionable,
    bool IsTaxable,
    AdjustmentRiskLevel RiskLevel,
    bool RequiresSecondApproval,
    string FormulaDescription
);

// --- Payroll Adjustment Entity & Workspace DTOs ---

public sealed record PayrollAdjustmentDetailDto(
    int PayrollAdjustmentDetailId,
    int SegmentOrder,
    DateOnly SegmentStart,
    DateOnly SegmentEnd,
    int PeriodTotalDays,
    int SegmentDays,
    int? EligibleAttendedDays,
    decimal PreviousRate,
    decimal RevisedRate,
    decimal PreviousEntitlement,
    decimal RevisedEntitlement,
    decimal PreviouslyRecognisedAmount,
    decimal SegmentAdjustmentAmount,
    decimal PensionDelta,
    decimal TaxDelta,
    string? FormulaDescription,
    string? PolicyVersion
);

public sealed record PayrollAdjustmentApprovalDto(
    int PayrollAdjustmentApprovalId,
    int ApprovalStep,
    string Action,
    PayrollAdjustmentStatus FromStatus,
    PayrollAdjustmentStatus ToStatus,
    int ActorUserId,
    string? ActorName,
    string? Comment,
    DateTime ActionAtUtc
);

public sealed record PayrollAdjustmentDto(
    int PayrollAdjustmentId,
    int OrganisationId,
    int? DivisionStructureId,
    int JobId,
    int IndividualId,
    string EmployeeNumber,
    string EmployeeName,
    string DepartmentName,
    string PositionTitle,
    int? PayrollRunId,
    int? OriginalPayrollPeriodId,
    int? TargetPayrollPeriodId,
    string? AdjustmentCode,
    string ComponentCode,
    string Description,
    AdjustmentOriginType OriginType,
    AdjustmentDirection Direction,
    AdjustmentCalculationMethod CalculationMethod,
    SalaryAdjustmentStrategy Strategy,
    PayrollAdjustmentStatus Status,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    decimal Rate,
    decimal Quantity,
    decimal OriginalCalculatedAmount,
    decimal ManualAdjustmentAmount,
    decimal FinalPayableAmount,
    decimal SignedAmount,
    bool IsAddition,
    bool IsTaxable,
    bool IsPensionable,
    bool PolicyOverrideRequested,
    int? AdjustmentReasonId,
    string? ReasonText,
    string? Remarks,
    string? SupportingDocumentRef,
    int? OriginalPayrollLineId,
    int? OriginalAdjustmentId,
    int? RemunerationRevisionId,
    AdjustmentRiskLevel RiskLevel,
    string? PolicyVersion,
    int? CreatedByUserId,
    int? VerifiedByUserId,
    int? ApprovedByUserId,
    DateTime CreatedAtUtc,
    DateTime? ApprovedAtUtc,
    List<PayrollAdjustmentDetailDto> Details,
    List<PayrollAdjustmentApprovalDto> Approvals
);

public sealed record CreateManualAdjustmentInput(
    int IndividualId,
    int JobId,
    int? OriginalPayrollPeriodId,
    int? TargetPayrollPeriodId,
    string ComponentCode,
    string Description,
    AdjustmentDirection Direction,
    AdjustmentCalculationMethod CalculationMethod,
    decimal Rate,
    decimal Quantity,
    decimal? Amount,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    int? AdjustmentReasonId,
    string? ReasonText,
    string? Remarks,
    string? SupportingDocumentRef,
    int? OriginalPayrollLineId,
    int? LinkedAutomaticAdjustmentId,
    bool RequestPolicyOverride = false,
    bool? OverrideIsPensionable = null,
    bool? OverrideIsTaxable = null,
    bool SubmitImmediately = false
);

public sealed record PayrollAdjustmentFilter(
    int? OrganisationId = null,
    int? DivisionStructureId = null,
    int? IndividualId = null,
    int? PayrollPeriodId = null,
    string? ComponentCode = null,
    AdjustmentOriginType? OriginType = null,
    PayrollAdjustmentStatus? Status = null,
    string? Search = null
);

public sealed record AdjustmentReasonDto(
    int AdjustmentReasonId,
    int OrganisationId,
    string ReasonCode,
    string ReasonName,
    string? Description,
    AdjustmentOriginType ApplicableOrigin,
    AdjustmentRiskLevel DefaultRiskLevel,
    bool RequiresSupportingDocument,
    bool RequiresSecondApproval,
    bool IsActive
);

public sealed record SaveAdjustmentReasonInput(
    int? AdjustmentReasonId,
    string ReasonCode,
    string ReasonName,
    string? Description,
    AdjustmentOriginType ApplicableOrigin,
    AdjustmentRiskLevel DefaultRiskLevel,
    bool RequiresSupportingDocument,
    bool RequiresSecondApproval,
    bool IsActive = true
);

// --- Reconciliation & Reporting DTOs ---

public sealed record PayrollReconciliationRowDto(
    int IndividualId,
    int JobId,
    string EmployeeNumber,
    string EmployeeName,
    string DepartmentName,
    int PayrollPeriodId,
    string PeriodLabel,
    string ComponentCode,
    string ComponentName,
    decimal PreviousEntitlement,
    decimal RevisedEntitlement,
    decimal AmountAlreadyPaid,
    decimal PendingAdjustmentAmount,
    decimal ApprovedAdjustmentAmount,
    decimal AmountAppliedToPayroll,
    decimal OutstandingBalance
);

public sealed record PayrollAdjustmentDirectoryEmployeeDto(
    int IndividualId,
    int JobId,
    string EmployeeNumber,
    string EmployeeName,
    string DepartmentName,
    string PositionTitle,
    int PendingCount,
    int ApprovedCount,
    decimal NetAdjustmentTotal
);

public sealed record PayrollAdjustmentStaffLookupDto(
    int IndividualId,
    int JobId,
    string EmployeeNumber,
    string EmployeeName,
    string DepartmentName,
    string PositionTitle
);

public sealed record RecentJobChangeStaffDto(
    int IndividualId,
    int JobId,
    int? PreviousJobId,
    string EmployeeNumber,
    string EmployeeName,
    string DepartmentName,
    string ChangeType,
    string? PreviousPositionTitle,
    string NewPositionTitle,
    DateOnly EffectiveDate,
    decimal PreviousBasicSalary,
    decimal NewBasicSalary,
    decimal SalaryDelta,
    bool HasExistingRevision,
    bool HasExistingAdjustment,
    string SourceReference
);

public sealed record PayrollAdjustmentReportResult(
    string ReportType,
    string Title,
    DateTime GeneratedAtUtc,
    List<string> Columns,
    List<Dictionary<string, string>> Rows,
    Dictionary<string, decimal> Totals
);
