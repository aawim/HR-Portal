using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using HRM.Application.Contracts.Pages;
using HRM.Application.Features.Payroll;
using HRM.Models.Payroll;

namespace HRM.UI.Services.Payroll;

public interface IPayrollAdjustmentApiClient
{
    Task<List<PayrollAdjustmentDto>> GetAdjustmentsAsync(int? payrollPeriodId = null, int? individualId = null, string? componentCode = null, AdjustmentOriginType? originType = null, PayrollAdjustmentStatus? status = null, string? search = null, CancellationToken ct = default);
    Task<PayrollAdjustmentDto?> GetAdjustmentByIdAsync(int id, CancellationToken ct = default);
    Task<List<PayrollAdjustmentDirectoryEmployeeDto>> GetEmployeeDirectoryAsync(int? payrollPeriodId = null, string? search = null, CancellationToken ct = default);
    Task<List<PayrollAdjustmentStaffLookupDto>> SearchStaffAsync(string? search = null, CancellationToken ct = default);
    Task<List<RecentJobChangeStaffDto>> GetRecentJobChangesAsync(int days = 90, string? search = null, CancellationToken ct = default);
    Task<RemunerationRevisionDto> RegisterRevisionAsync(RegisterRemunerationRevisionInput input, CancellationToken ct = default);
    Task<List<PayrollAdjustmentDto>> EvaluateRevisionAsync(int revisionId, int targetPayrollPeriodId, CancellationToken ct = default);
    Task<ManualAdjustmentPreviewResult> PreviewManualAdjustmentAsync(CreateManualAdjustmentInput input, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> CreateManualAdjustmentAsync(CreateManualAdjustmentInput input, CancellationToken ct = default);
    Task<PayrollAdjustmentDto> TransitionAsync(int id, string action, string? comment = null, int? newTargetPeriodId = null, CancellationToken ct = default);
    Task<int> BatchVerifyAsync(List<int> adjustmentIds, string? comment = null, CancellationToken ct = default);
    Task<int> BatchApproveAsync(List<int> adjustmentIds, string? comment = null, CancellationToken ct = default);
    Task<List<PayComponentPeriodPolicyDto>> GetPeriodPoliciesAsync(CancellationToken ct = default);
    Task<PayComponentPeriodPolicyDto> SavePeriodPolicyAsync(SavePayComponentPeriodPolicyInput input, CancellationToken ct = default);
    Task<List<PayComponentPolicyDto>> GetComponentPoliciesAsync(CancellationToken ct = default);
    Task<PayComponentPolicyDto> SaveComponentPolicyAsync(SavePayComponentPolicyInput input, CancellationToken ct = default);
    Task<List<AdjustmentReasonDto>> GetReasonsAsync(CancellationToken ct = default);
    Task<List<PayrollReconciliationRowDto>> GetReconciliationAsync(int? payrollPeriodId = null, int? individualId = null, CancellationToken ct = default);
    Task<PayrollAdjustmentReportResult> GetReportAsync(string reportType, int? payrollPeriodId = null, int? individualId = null, CancellationToken ct = default);
    Task<string> ExportReportCsvAsync(string reportType, int? payrollPeriodId = null, int? individualId = null, CancellationToken ct = default);
}

public sealed class PayrollAdjustmentApiClient : IPayrollAdjustmentApiClient
{
    private readonly HttpClient _http;
    private readonly PayrollOrganisationSelection _orgSelection;

    public PayrollAdjustmentApiClient(HttpClient http, PayrollOrganisationSelection orgSelection)
    {
        _http = http;
        _orgSelection = orgSelection;
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string url, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        if (_orgSelection.OrganisationId is > 0)
            req.Headers.Add(PayrollOrganisationHeader.Name, _orgSelection.OrganisationId.Value.ToString());
        if (body != null)
            req.Content = JsonContent.Create(body);
        return req;
    }

    private static string ExtractErrorMessage(string raw, int statusCode)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return $"Request failed ({statusCode}).";
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("detail", out var detail) && !string.IsNullOrWhiteSpace(detail.GetString()))
                    return detail.GetString()!;
                if (doc.RootElement.TryGetProperty("title", out var title) && !string.IsNullOrWhiteSpace(title.GetString()))
                    return title.GetString()!;
                if (doc.RootElement.TryGetProperty("message", out var msg) && !string.IsNullOrWhiteSpace(msg.GetString()))
                    return msg.GetString()!;
            }
        }
        catch { }
        return raw;
    }

    private async Task<T> SendAsync<T>(HttpRequestMessage req, CancellationToken ct)
    {
        using var resp = await _http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException(ExtractErrorMessage(err, (int)resp.StatusCode));
        }
        return (await resp.Content.ReadFromJsonAsync<T>(cancellationToken: ct))!;
    }

    public Task<List<PayrollAdjustmentDto>> GetAdjustmentsAsync(
        int? payrollPeriodId = null, int? individualId = null, string? componentCode = null,
        AdjustmentOriginType? originType = null, PayrollAdjustmentStatus? status = null, string? search = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (payrollPeriodId.HasValue) qs.Add($"payrollPeriodId={payrollPeriodId.Value}");
        if (individualId.HasValue) qs.Add($"individualId={individualId.Value}");
        if (!string.IsNullOrWhiteSpace(componentCode)) qs.Add($"componentCode={Uri.EscapeDataString(componentCode)}");
        if (originType.HasValue) qs.Add($"originType={(int)originType.Value}");
        if (status.HasValue) qs.Add($"status={(int)status.Value}");
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search)}");
        var url = "api/v1/payroll-adjustments" + (qs.Count > 0 ? "?" + string.Join("&", qs) : "");
        return SendAsync<List<PayrollAdjustmentDto>>(CreateRequest(HttpMethod.Get, url), ct);
    }

    public async Task<PayrollAdjustmentDto?> GetAdjustmentByIdAsync(int id, CancellationToken ct = default)
    {
        using var resp = await _http.SendAsync(CreateRequest(HttpMethod.Get, $"api/v1/payroll-adjustments/{id}"), ct);
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadFromJsonAsync<PayrollAdjustmentDto>(cancellationToken: ct);
    }

    public Task<List<PayrollAdjustmentDirectoryEmployeeDto>> GetEmployeeDirectoryAsync(int? payrollPeriodId = null, string? search = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (payrollPeriodId.HasValue) qs.Add($"payrollPeriodId={payrollPeriodId.Value}");
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search)}");
        var url = "api/v1/payroll-adjustments/directory" + (qs.Count > 0 ? "?" + string.Join("&", qs) : "");
        return SendAsync<List<PayrollAdjustmentDirectoryEmployeeDto>>(CreateRequest(HttpMethod.Get, url), ct);
    }

    public Task<List<PayrollAdjustmentStaffLookupDto>> SearchStaffAsync(string? search = null, CancellationToken ct = default)
    {
        var url = "api/v1/payroll-adjustments/staff-lookup" +
                  (!string.IsNullOrWhiteSpace(search) ? $"?search={Uri.EscapeDataString(search.Trim())}" : "");
        return SendAsync<List<PayrollAdjustmentStaffLookupDto>>(CreateRequest(HttpMethod.Get, url), ct);
    }

    public Task<List<RecentJobChangeStaffDto>> GetRecentJobChangesAsync(int days = 90, string? search = null, CancellationToken ct = default)
    {
        var qs = new List<string> { $"days={days}" };
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search.Trim())}");
        var url = "api/v1/payroll-adjustments/recent-job-changes?" + string.Join("&", qs);
        return SendAsync<List<RecentJobChangeStaffDto>>(CreateRequest(HttpMethod.Get, url), ct);
    }

    public Task<RemunerationRevisionDto> RegisterRevisionAsync(RegisterRemunerationRevisionInput input, CancellationToken ct = default)
        => SendAsync<RemunerationRevisionDto>(CreateRequest(HttpMethod.Post, "api/v1/payroll-adjustments/revisions", input), ct);

    public Task<List<PayrollAdjustmentDto>> EvaluateRevisionAsync(int revisionId, int targetPayrollPeriodId, CancellationToken ct = default)
        => SendAsync<List<PayrollAdjustmentDto>>(CreateRequest(HttpMethod.Post, $"api/v1/payroll-adjustments/revisions/{revisionId}/evaluate?targetPayrollPeriodId={targetPayrollPeriodId}"), ct);

    public Task<ManualAdjustmentPreviewResult> PreviewManualAdjustmentAsync(CreateManualAdjustmentInput input, CancellationToken ct = default)
        => SendAsync<ManualAdjustmentPreviewResult>(CreateRequest(HttpMethod.Post, "api/v1/payroll-adjustments/manual/preview", input), ct);

    public Task<PayrollAdjustmentDto> CreateManualAdjustmentAsync(CreateManualAdjustmentInput input, CancellationToken ct = default)
        => SendAsync<PayrollAdjustmentDto>(CreateRequest(HttpMethod.Post, "api/v1/payroll-adjustments/manual", input), ct);

    public Task<PayrollAdjustmentDto> TransitionAsync(int id, string action, string? comment = null, int? newTargetPeriodId = null, CancellationToken ct = default)
        => SendAsync<PayrollAdjustmentDto>(CreateRequest(HttpMethod.Post, $"api/v1/payroll-adjustments/{id}/{action}", new { Comment = comment, NewTargetPeriodId = newTargetPeriodId }), ct);

    public Task<int> BatchVerifyAsync(List<int> adjustmentIds, string? comment = null, CancellationToken ct = default)
        => SendAsync<int>(CreateRequest(HttpMethod.Post, "api/v1/payroll-adjustments/batch/verify", new { AdjustmentIds = adjustmentIds, Comment = comment }), ct);

    public Task<int> BatchApproveAsync(List<int> adjustmentIds, string? comment = null, CancellationToken ct = default)
        => SendAsync<int>(CreateRequest(HttpMethod.Post, "api/v1/payroll-adjustments/batch/approve", new { AdjustmentIds = adjustmentIds, Comment = comment }), ct);

    public Task<List<PayComponentPeriodPolicyDto>> GetPeriodPoliciesAsync(CancellationToken ct = default)
        => SendAsync<List<PayComponentPeriodPolicyDto>>(CreateRequest(HttpMethod.Get, "api/v1/payroll-adjustments/policies/periods"), ct);

    public Task<PayComponentPeriodPolicyDto> SavePeriodPolicyAsync(SavePayComponentPeriodPolicyInput input, CancellationToken ct = default)
        => SendAsync<PayComponentPeriodPolicyDto>(CreateRequest(HttpMethod.Post, "api/v1/payroll-adjustments/policies/periods", input), ct);

    public Task<List<PayComponentPolicyDto>> GetComponentPoliciesAsync(CancellationToken ct = default)
        => SendAsync<List<PayComponentPolicyDto>>(CreateRequest(HttpMethod.Get, "api/v1/payroll-adjustments/policies/components"), ct);

    public Task<PayComponentPolicyDto> SaveComponentPolicyAsync(SavePayComponentPolicyInput input, CancellationToken ct = default)
        => SendAsync<PayComponentPolicyDto>(CreateRequest(HttpMethod.Post, "api/v1/payroll-adjustments/policies/components", input), ct);

    public Task<List<AdjustmentReasonDto>> GetReasonsAsync(CancellationToken ct = default)
        => SendAsync<List<AdjustmentReasonDto>>(CreateRequest(HttpMethod.Get, "api/v1/payroll-adjustments/reasons"), ct);

    public Task<List<PayrollReconciliationRowDto>> GetReconciliationAsync(int? payrollPeriodId = null, int? individualId = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (payrollPeriodId.HasValue) qs.Add($"payrollPeriodId={payrollPeriodId.Value}");
        if (individualId.HasValue) qs.Add($"individualId={individualId.Value}");
        var url = "api/v1/payroll-adjustments/reconciliation" + (qs.Count > 0 ? "?" + string.Join("&", qs) : "");
        return SendAsync<List<PayrollReconciliationRowDto>>(CreateRequest(HttpMethod.Get, url), ct);
    }

    public Task<PayrollAdjustmentReportResult> GetReportAsync(string reportType, int? payrollPeriodId = null, int? individualId = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (payrollPeriodId.HasValue) qs.Add($"payrollPeriodId={payrollPeriodId.Value}");
        if (individualId.HasValue) qs.Add($"individualId={individualId.Value}");
        var url = $"api/v1/payroll-adjustments/reports/{Uri.EscapeDataString(reportType)}" + (qs.Count > 0 ? "?" + string.Join("&", qs) : "");
        return SendAsync<PayrollAdjustmentReportResult>(CreateRequest(HttpMethod.Get, url), ct);
    }

    public async Task<string> ExportReportCsvAsync(string reportType, int? payrollPeriodId = null, int? individualId = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (payrollPeriodId.HasValue) qs.Add($"payrollPeriodId={payrollPeriodId.Value}");
        if (individualId.HasValue) qs.Add($"individualId={individualId.Value}");
        var url = $"api/v1/payroll-adjustments/reports/{Uri.EscapeDataString(reportType)}/csv" + (qs.Count > 0 ? "?" + string.Join("&", qs) : "");
        using var resp = await _http.SendAsync(CreateRequest(HttpMethod.Get, url), ct);
        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(err) ? $"Request failed ({(int)resp.StatusCode})." : err);
        }
        return await resp.Content.ReadAsStringAsync(ct);
    }
}
