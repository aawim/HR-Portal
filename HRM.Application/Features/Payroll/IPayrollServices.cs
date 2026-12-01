using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HRM.Models.Payroll;

namespace HRM.Application.Features.Payroll;

/// <summary>
/// Optional scope for generating a payroll run. When any collection is populated the run only
/// includes active jobs that match at least one selected department, team, individual or job.
/// An empty scope means the whole organisation.
/// </summary>
public sealed record PayrollRunScope(
    int[]? DepartmentStructureIds = null,
    int[]? TeamIds = null,
    int[]? IndividualIds = null,
    int[]? JobIds = null)
{
    public bool IsEmpty =>
        (DepartmentStructureIds?.Length ?? 0) == 0 &&
        (TeamIds?.Length ?? 0) == 0 &&
        (IndividualIds?.Length ?? 0) == 0 &&
        (JobIds?.Length ?? 0) == 0;
}

public interface IPayrollQueueService
{
    Task<long> EnqueueJobAsync(int organisationId, int? payrollRunId, PayrollJobType jobType, string? payloadJson = null, int priority = 100);
    Task<PayrollBackgroundJob?> ClaimNextJobAsync(string workerInstanceId, TimeSpan leaseDuration, CancellationToken cancellationToken = default);
    Task<bool> RenewLeaseAsync(long jobId, string workerInstanceId, long fencingToken, TimeSpan leaseDuration);
    Task CompleteJobAsync(long jobId, string workerInstanceId, long fencingToken);
    Task FailJobAsync(long jobId, string workerInstanceId, long fencingToken, string errorMessage, bool allowRetry = true);
    Task<int> RecoverExpiredJobsAsync();
}

public interface IPayrollSnapshotService
{
    Task<List<EmployeePayrollInputItem>> CreateOrGetRunSnapshotsAsync(int organisationId, int payrollRunId, DateOnly periodStart, DateOnly periodEnd, PayrollRunScope? scope = null);
    Task<List<PayrollInputSnapshot>> GetSnapshotsForRunAsync(int payrollRunId);
}

public interface IPayrollProcessor
{
    Task ProcessRunBatchesAsync(int organisationId, int payrollRunId, PayrollRunScope? scope = null, CancellationToken cancellationToken = default);
    Task ProcessBatchAsync(int organisationId, int payrollRunId, int batchId, CancellationToken cancellationToken = default);
}

public interface IPayrollApprovalService
{
    Task<bool> SubmitForReviewAsync(int organisationId, int payrollRunId, int userId, string? comment);
    Task<bool> ApprovePayrollAsync(int organisationId, int payrollRunId, int userId, string? comment);
    Task<bool> FinalisePayrollAsync(int organisationId, int payrollRunId, int userId, string? comment);
    Task<bool> RejectPayrollAsync(int organisationId, int payrollRunId, int userId, string reason);
}

public interface IPayrollPaymentService
{
    Task<PaymentBatchDto> PreparePaymentBatchAsync(int organisationId, int payrollRunId, string bankCode, string formatCode, int userId);
    Task<string> ExportBankFileAsync(int paymentBatchId, int organisationId, int userId);
    Task<bool> ReconcilePaymentBatchAsync(int paymentBatchId, int organisationId, int userId, string reference);
}

public interface IPayslipService
{
    Task<List<PayslipDto>> GetEmployeePayslipsAsync(int individualId, int organisationId);
    Task<PayslipDto?> GetPayslipDetailAsync(int payrollEmployeeId, int organisationId, int requestingIndividualId, bool isPrivileged);
}
