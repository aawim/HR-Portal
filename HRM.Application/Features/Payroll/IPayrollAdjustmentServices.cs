using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HRM.Models.Payroll;

namespace HRM.Application.Features.Payroll;

/// <summary>
/// Resolves component-specific calculation periods independently of the payroll payment period.
/// </summary>
public interface IPayComponentPeriodResolver
{
    ResolvedComponentPeriod ResolvePeriod(
        string componentCode,
        int paymentYear,
        int paymentMonth,
        PayComponentPeriodPolicy? policy = null,
        IReadOnlySet<DateOnly>? holidays = null);

    PeriodContiguityValidationResult ValidateSuccessivePeriods(
        PayComponentPeriodPolicy policy,
        int year,
        int month);

    List<ResolvedComponentPeriod> ResolvePeriodsInRange(
        string componentCode,
        DateOnly effectiveFrom,
        DateOnly throughDate,
        PayComponentPeriodPolicy? policy = null,
        IReadOnlySet<DateOnly>? holidays = null);
}

/// <summary>
/// Pure deterministic calculation engine for salary revisions, prorated adjustments, attendance allowances, and manual previews.
/// </summary>
public interface IPayrollAdjustmentCalculator
{
    ComponentAdjustmentCalculationResult CalculateComponentAdjustment(ComponentAdjustmentCalculationRequest request);

    ManualAdjustmentPreviewResult PreviewManualAdjustment(
        ManualAdjustmentCalculationRequest request,
        PayComponentPolicy? componentPolicy = null);

    decimal ApplyRounding(decimal value, FinancialRoundingMode mode, int precision = 2);
}

/// <summary>
/// Manages effective-dated remuneration history at employee, job, and position levels without overwriting history.
/// </summary>
public interface IRemunerationHistoryService
{
    Task<List<EmployeeRemunerationHistoryDto>> GetEmployeeHistoryAsync(
        int organisationId, int individualId, int? jobId = null, string? componentCode = null, CancellationToken ct = default);

    Task<EmployeeRemunerationHistoryDto> RecordRemunerationAsync(
        int organisationId, RecordRemunerationHistoryInput input, int actorUserId, CancellationToken ct = default);

    Task<List<EmployeeRemunerationHistory>> GetEffectiveRemunerationForRangeAsync(
        int organisationId, int individualId, int jobId, string componentCode, DateOnly rangeStart, DateOnly rangeEnd, CancellationToken ct = default);
}

/// <summary>
/// Detects and records remuneration revisions from HR transactions, Job/Position Matrix changes, step progressions, and outbox events.
/// </summary>
public interface IRemunerationRevisionService
{
    Task<RemunerationRevisionDto> RegisterRevisionAsync(
        int organisationId, RegisterRemunerationRevisionInput input, int actorUserId, CancellationToken ct = default);

    Task<List<RemunerationRevisionDto>> GetRevisionsAsync(
        int organisationId, int? individualId = null, RemunerationRevisionStatus? status = null, CancellationToken ct = default);

    Task<List<PayrollAdjustmentDto>> EvaluateRevisionAndGenerateAdjustmentsAsync(
        int organisationId, int revisionId, int targetPayrollPeriodId, int actorUserId, CancellationToken ct = default);

    Task<int> ProcessPendingOutboxEventsAsync(int organisationId, int targetPayrollPeriodId, int actorUserId, CancellationToken ct = default);
}

/// <summary>
/// Manages the full 12-state lifecycle, maker-checker approvals, reversals, and idempotency of payroll adjustments.
/// </summary>
public interface IPayrollAdjustmentService
{
    Task<List<PayrollAdjustmentDto>> GetAdjustmentsAsync(int organisationId, PayrollAdjustmentFilter filter, CancellationToken ct = default);
    Task<PayrollAdjustmentDto?> GetAdjustmentByIdAsync(int organisationId, int adjustmentId, CancellationToken ct = default);
    Task<List<PayrollAdjustmentDirectoryEmployeeDto>> GetEmployeeDirectoryAsync(int organisationId, int? payrollPeriodId = null, string? search = null, CancellationToken ct = default);

    Task<PayrollAdjustmentDto> SubmitAsync(int organisationId, int adjustmentId, int actorUserId, string? comment = null, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> MoveToUnderReviewAsync(int organisationId, int adjustmentId, int actorUserId, string? comment = null, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> ReturnForCorrectionAsync(int organisationId, int adjustmentId, int actorUserId, string reason, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> VerifyAsync(int organisationId, int adjustmentId, int actorUserId, string? comment = null, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> ApproveAsync(int organisationId, int adjustmentId, int actorUserId, string? comment = null, bool canOverridePolicy = false, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> RejectAsync(int organisationId, int adjustmentId, int actorUserId, string reason, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> DeferAsync(int organisationId, int adjustmentId, int newTargetPeriodId, int actorUserId, string? comment = null, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> CancelAsync(int organisationId, int adjustmentId, int actorUserId, string reason, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> ReverseFinalisedAsync(int organisationId, int adjustmentId, int targetPayrollPeriodId, int actorUserId, string reason, CancellationToken ct = default);

    Task<int> BatchVerifyAsync(int organisationId, IReadOnlyList<int> adjustmentIds, int actorUserId, string? comment = null, CancellationToken ct = default);
    Task<int> BatchApproveAsync(int organisationId, IReadOnlyList<int> adjustmentIds, int actorUserId, string? comment = null, bool canOverridePolicy = false, CancellationToken ct = default);

    Task<List<PayComponentPeriodPolicyDto>> GetPeriodPoliciesAsync(int organisationId, CancellationToken ct = default);
    Task<PayComponentPeriodPolicyDto> SavePeriodPolicyAsync(int organisationId, SavePayComponentPeriodPolicyInput input, int actorUserId, CancellationToken ct = default);
    Task<List<PayComponentPolicyDto>> GetComponentPoliciesAsync(int organisationId, CancellationToken ct = default);
    Task<PayComponentPolicyDto> SaveComponentPolicyAsync(int organisationId, SavePayComponentPolicyInput input, int actorUserId, CancellationToken ct = default);
    Task<List<AdjustmentReasonDto>> GetReasonsAsync(int organisationId, CancellationToken ct = default);
    Task<AdjustmentReasonDto> SaveReasonAsync(int organisationId, SaveAdjustmentReasonInput input, int actorUserId, CancellationToken ct = default);
}

/// <summary>
/// Dedicated manual payroll adjustment service with live calculation preview and non-destructive layering over automatic calculations.
/// </summary>
public interface IManualPayrollAdjustmentService
{
    Task<ManualAdjustmentPreviewResult> PreviewAsync(int organisationId, CreateManualAdjustmentInput input, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> CreateManualAdjustmentAsync(int organisationId, CreateManualAdjustmentInput input, int actorUserId, bool canRequestPolicyOverride = false, CancellationToken ct = default);
}

/// <summary>
/// Performs multi-period retroactive payroll recalculation and draft adjustment reconciliation without creating duplicates.
/// </summary>
public interface IRetroactivePayrollService
{
    Task<List<PayrollAdjustmentDto>> RecalculateRetroactiveRangeAsync(
        int organisationId,
        int individualId,
        int jobId,
        DateOnly effectiveFrom,
        int targetPayrollPeriodId,
        int actorUserId,
        SalaryAdjustmentStrategy? strategyOverride = null,
        CancellationToken ct = default);
}

/// <summary>
/// Provides employee/organisation reconciliation views and structured reporting/exports.
/// </summary>
public interface IPayrollReconciliationService
{
    Task<List<PayrollReconciliationRowDto>> GetReconciliationAsync(
        int organisationId, int? payrollPeriodId = null, int? individualId = null, int? divisionStructureId = null, CancellationToken ct = default);

    Task<PayrollAdjustmentReportResult> GenerateReportAsync(
        int organisationId, string reportType, PayrollAdjustmentFilter filter, CancellationToken ct = default);

    Task<string> ExportReportCsvAsync(
        int organisationId, string reportType, PayrollAdjustmentFilter filter, CancellationToken ct = default);
}
