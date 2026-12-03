using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HRM.Application.Features.Payroll;
using HRM.Models;
using HRM.Models.Payroll;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services.Payroll;

public sealed class PayrollReconciliationService : IPayrollReconciliationService
{
    private readonly IDbContextFactory<HrmTeContext> _factory;

    public PayrollReconciliationService(IDbContextFactory<HrmTeContext> factory)
    {
        _factory = factory;
    }

    public async Task<List<PayrollReconciliationRowDto>> GetReconciliationAsync(
        int organisationId, int? payrollPeriodId = null, int? individualId = null, int? divisionStructureId = null, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var adjQuery = db.PayrollAdjustments
            .AsNoTracking()
            .Include(a => a.Details)
            .Where(a => a.OrganisationId == organisationId &&
                        a.Status != PayrollAdjustmentStatus.Cancelled &&
                        a.Status != PayrollAdjustmentStatus.Rejected);

        if (payrollPeriodId.HasValue)
            adjQuery = adjQuery.Where(a => a.TargetPayrollPeriodId == payrollPeriodId.Value || a.OriginalPayrollPeriodId == payrollPeriodId.Value);
        if (individualId.HasValue)
            adjQuery = adjQuery.Where(a => a.IndividualId == individualId.Value);
        if (divisionStructureId.HasValue)
            adjQuery = adjQuery.Where(a => a.DivisionStructureId == divisionStructureId.Value);

        var adjustments = await adjQuery.ToListAsync(ct);
        if (adjustments.Count == 0) return [];

        var periodIds = adjustments
            .Select(a => a.TargetPayrollPeriodId ?? a.OriginalPayrollPeriodId ?? 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        var periods = await db.PayrollPeriods.AsNoTracking()
            .Where(p => periodIds.Contains(p.PayrollPeriodId))
            .ToDictionaryAsync(p => p.PayrollPeriodId, p => $"{p.PeriodYear}-{p.PeriodMonth:D2}", ct);

        var indIds = adjustments.Select(a => a.IndividualId).Distinct().ToList();
        var inds = await db.Individuals.AsNoTracking()
            .Where(i => indIds.Contains(i.BusinessEntityId))
            .ToDictionaryAsync(i => i.BusinessEntityId, i => (i.FirstNameEnglish + " " + i.LastNameEnglish).Trim(), ct);
        var staffs = await db.Staffs.AsNoTracking()
            .Where(s => indIds.Contains(s.IndividualId))
            .ToDictionaryAsync(s => s.IndividualId, s => s.EmployeeNumber, ct);

        var rows = new List<PayrollReconciliationRowDto>();

        foreach (var g in adjustments.GroupBy(a => new
        {
            a.IndividualId,
            a.JobId,
            PeriodId = a.TargetPayrollPeriodId ?? a.OriginalPayrollPeriodId ?? 0,
            a.ComponentCode
        }))
        {
            var items = g.ToList();
            decimal prevEnt = items.SelectMany(x => x.Details).Sum(d => d.PreviousEntitlement);
            decimal revEnt = items.SelectMany(x => x.Details).Sum(d => d.RevisedEntitlement);
            decimal alreadyPaid = items.SelectMany(x => x.Details).Sum(d => d.PreviouslyRecognisedAmount);

            decimal pending = items
                .Where(x => x.Status is PayrollAdjustmentStatus.Draft or PayrollAdjustmentStatus.Submitted
                    or PayrollAdjustmentStatus.UnderReview or PayrollAdjustmentStatus.ReturnedForCorrection
                    or PayrollAdjustmentStatus.Verified or PayrollAdjustmentStatus.Deferred)
                .Sum(x => x.IsAddition ? x.Amount : -x.Amount);

            decimal approved = items
                .Where(x => x.Status == PayrollAdjustmentStatus.Approved)
                .Sum(x => x.IsAddition ? x.Amount : -x.Amount);

            decimal applied = items
                .Where(x => x.Status is PayrollAdjustmentStatus.AppliedToPayroll or PayrollAdjustmentStatus.Finalised)
                .Sum(x => x.IsAddition ? x.Amount : -x.Amount);

            decimal totalExpectedDelta = revEnt != 0m || prevEnt != 0m
                ? (revEnt - prevEnt)
                : (pending + approved + applied);

            decimal outstanding = totalExpectedDelta - applied;

            rows.Add(new PayrollReconciliationRowDto(
                IndividualId: g.Key.IndividualId,
                JobId: g.Key.JobId,
                EmployeeNumber: staffs.GetValueOrDefault(g.Key.IndividualId) ?? $"EMP-{g.Key.IndividualId}",
                EmployeeName: inds.GetValueOrDefault(g.Key.IndividualId) ?? $"Staff #{g.Key.IndividualId}",
                DepartmentName: "General",
                PayrollPeriodId: g.Key.PeriodId,
                PeriodLabel: periods.GetValueOrDefault(g.Key.PeriodId) ?? "Unassigned",
                ComponentCode: g.Key.ComponentCode,
                ComponentName: items.First().Description,
                PreviousEntitlement: prevEnt,
                RevisedEntitlement: revEnt,
                AmountAlreadyPaid: alreadyPaid,
                PendingAdjustmentAmount: pending,
                ApprovedAdjustmentAmount: approved,
                AmountAppliedToPayroll: applied,
                OutstandingBalance: outstanding
            ));
        }

        return rows.OrderBy(r => r.EmployeeName).ThenBy(r => r.ComponentCode).ToList();
    }

    public async Task<PayrollAdjustmentReportResult> GenerateReportAsync(
        int organisationId, string reportType, PayrollAdjustmentFilter filter, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        string normalized = (reportType ?? "PayrollAdjustmentRegister").Trim();
        var columns = new List<string>();
        var rows = new List<Dictionary<string, string>>();
        var totals = new Dictionary<string, decimal>();

        if (normalized.Equals("SalaryRevisionReport", StringComparison.OrdinalIgnoreCase))
        {
            columns.AddRange(["Revision Code", "Employee ID", "Job ID", "Source", "Effective Date", "Status", "Components", "Approved Source"]);
            var revisions = await db.RemunerationRevisions.AsNoTracking()
                .Include(r => r.Items)
                .Where(r => r.OrganisationId == organisationId &&
                            (!filter.IndividualId.HasValue || r.IndividualId == filter.IndividualId.Value))
                .OrderByDescending(r => r.EffectiveDate)
                .ToListAsync(ct);

            foreach (var r in revisions)
            {
                rows.Add(new Dictionary<string, string>
                {
                    ["Revision Code"] = r.RevisionCode,
                    ["Employee ID"] = r.IndividualId.ToString(),
                    ["Job ID"] = r.JobId.ToString(),
                    ["Source"] = r.SourceType.ToString(),
                    ["Effective Date"] = r.EffectiveDate.ToString("yyyy-MM-dd"),
                    ["Status"] = r.Status.ToString(),
                    ["Components"] = string.Join(", ", r.Items.Select(i => $"{i.ComponentCode}: {i.PreviousRate:N2} -> {i.NewRate:N2}")),
                    ["Approved Source"] = r.IsApprovedSourceTransaction ? "Yes" : "No"
                });
            }
            totals["Total Revisions"] = revisions.Count;
            return new PayrollAdjustmentReportResult(normalized, "Salary Revision Report", DateTime.UtcNow, columns, rows, totals);
        }

        if (normalized.Equals("EmployeeRemunerationHistory", StringComparison.OrdinalIgnoreCase))
        {
            columns.AddRange(["Employee ID", "Job ID", "Component", "Rate", "Rate Type", "Effective From", "Effective To", "Pensionable", "Taxable", "Source"]);
            var history = await db.EmployeeRemunerationHistories.AsNoTracking()
                .Where(h => h.OrganisationId == organisationId &&
                            (!filter.IndividualId.HasValue || h.IndividualId == filter.IndividualId.Value) &&
                            (string.IsNullOrWhiteSpace(filter.ComponentCode) || h.ComponentCode == filter.ComponentCode))
                .OrderByDescending(h => h.EffectiveFrom)
                .ToListAsync(ct);

            foreach (var h in history)
            {
                rows.Add(new Dictionary<string, string>
                {
                    ["Employee ID"] = h.IndividualId.ToString(),
                    ["Job ID"] = h.JobId.ToString(),
                    ["Component"] = $"{h.ComponentCode} - {h.ComponentName}",
                    ["Rate"] = h.Rate.ToString("N2", CultureInfo.InvariantCulture),
                    ["Rate Type"] = h.RateType.ToString(),
                    ["Effective From"] = h.EffectiveFrom.ToString("yyyy-MM-dd"),
                    ["Effective To"] = h.EffectiveTo?.ToString("yyyy-MM-dd") ?? "Open",
                    ["Pensionable"] = h.IsPensionable ? "Yes" : "No",
                    ["Taxable"] = h.IsTaxable ? "Yes" : "No",
                    ["Source"] = h.SourceType.ToString()
                });
            }
            totals["Total Records"] = history.Count;
            return new PayrollAdjustmentReportResult(normalized, "Employee Remuneration History", DateTime.UtcNow, columns, rows, totals);
        }

        if (normalized.Equals("OrganisationPayrollReconciliationReport", StringComparison.OrdinalIgnoreCase))
        {
            columns.AddRange(["Employee No", "Employee", "Period", "Component", "Previous Entitlement", "Revised Entitlement", "Already Paid", "Pending", "Approved", "Applied", "Outstanding"]);
            var recon = await GetReconciliationAsync(organisationId, filter.PayrollPeriodId, filter.IndividualId, filter.DivisionStructureId, ct);
            foreach (var r in recon)
            {
                rows.Add(new Dictionary<string, string>
                {
                    ["Employee No"] = r.EmployeeNumber,
                    ["Employee"] = r.EmployeeName,
                    ["Period"] = r.PeriodLabel,
                    ["Component"] = r.ComponentCode,
                    ["Previous Entitlement"] = r.PreviousEntitlement.ToString("N2", CultureInfo.InvariantCulture),
                    ["Revised Entitlement"] = r.RevisedEntitlement.ToString("N2", CultureInfo.InvariantCulture),
                    ["Already Paid"] = r.AmountAlreadyPaid.ToString("N2", CultureInfo.InvariantCulture),
                    ["Pending"] = r.PendingAdjustmentAmount.ToString("N2", CultureInfo.InvariantCulture),
                    ["Approved"] = r.ApprovedAdjustmentAmount.ToString("N2", CultureInfo.InvariantCulture),
                    ["Applied"] = r.AmountAppliedToPayroll.ToString("N2", CultureInfo.InvariantCulture),
                    ["Outstanding"] = r.OutstandingBalance.ToString("N2", CultureInfo.InvariantCulture)
                });
            }
            totals["Total Outstanding"] = recon.Sum(x => x.OutstandingBalance);
            totals["Total Applied"] = recon.Sum(x => x.AmountAppliedToPayroll);
            return new PayrollAdjustmentReportResult(normalized, "Organisation Payroll Reconciliation Report", DateTime.UtcNow, columns, rows, totals);
        }

        // Adjustment-based reports: PayrollAdjustmentRegister, ManualAdjustmentReport, SalaryArrearsReport,
        // OverpaymentAndRecoveryReport, PensionAdjustmentReport, PayrollVarianceReport, PendingApprovalReport
        var query = db.PayrollAdjustments.AsNoTracking()
            .Include(a => a.Details)
            .Where(a => a.OrganisationId == organisationId);

        if (filter.DivisionStructureId.HasValue)
            query = query.Where(a => a.DivisionStructureId == filter.DivisionStructureId.Value);
        if (filter.IndividualId.HasValue)
            query = query.Where(a => a.IndividualId == filter.IndividualId.Value);
        if (filter.PayrollPeriodId.HasValue)
            query = query.Where(a => a.TargetPayrollPeriodId == filter.PayrollPeriodId.Value || a.OriginalPayrollPeriodId == filter.PayrollPeriodId.Value);
        if (!string.IsNullOrWhiteSpace(filter.ComponentCode))
            query = query.Where(a => a.ComponentCode == filter.ComponentCode);
        if (filter.OriginType.HasValue)
            query = query.Where(a => a.OriginType == filter.OriginType.Value);
        if (filter.Status.HasValue)
            query = query.Where(a => a.Status == filter.Status.Value);

        string title = normalized switch
        {
            "ManualAdjustmentReport" => "Manual Adjustment Report",
            "SalaryArrearsReport" => "Salary Arrears Report",
            "OverpaymentAndRecoveryReport" => "Overpayment and Recovery Report",
            "PensionAdjustmentReport" => "Pension Adjustment Report",
            "PayrollVarianceReport" => "Payroll Variance Report",
            "PendingApprovalReport" => "Pending Approval Report",
            _ => "Payroll Adjustment Register"
        };

        if (normalized.Equals("ManualAdjustmentReport", StringComparison.OrdinalIgnoreCase))
            query = query.Where(a => a.OriginType == AdjustmentOriginType.ManualAdjustment);
        else if (normalized.Equals("SalaryArrearsReport", StringComparison.OrdinalIgnoreCase))
            query = query.Where(a => a.IsAddition && (a.OriginType == AdjustmentOriginType.RetroactiveCorrection || a.OriginType == AdjustmentOriginType.AutomaticRevision));
        else if (normalized.Equals("OverpaymentAndRecoveryReport", StringComparison.OrdinalIgnoreCase))
            query = query.Where(a => !a.IsAddition);
        else if (normalized.Equals("PensionAdjustmentReport", StringComparison.OrdinalIgnoreCase))
            query = query.Where(a => a.IsPensionable || a.ComponentCode.Contains("PEN"));
        else if (normalized.Equals("PendingApprovalReport", StringComparison.OrdinalIgnoreCase))
            query = query.Where(a => a.Status == PayrollAdjustmentStatus.Submitted || a.Status == PayrollAdjustmentStatus.UnderReview || a.Status == PayrollAdjustmentStatus.Verified);

        var items = await query.OrderByDescending(a => a.CreatedAtUtc).ToListAsync(ct);

        columns.AddRange(["Code", "Employee ID", "Component", "Description", "Origin", "Status", "Signed Amount", "Pension Delta", "Risk", "Created UTC"]);
        decimal netSum = 0m;
        decimal pensionSum = 0m;

        foreach (var a in items)
        {
            decimal signed = a.IsAddition ? a.Amount : -a.Amount;
            decimal penDelta = a.Details.Sum(d => d.PensionDelta);
            netSum += signed;
            pensionSum += penDelta;

            rows.Add(new Dictionary<string, string>
            {
                ["Code"] = a.AdjustmentCode ?? $"ADJ-{a.PayrollAdjustmentId}",
                ["Employee ID"] = a.IndividualId.ToString(),
                ["Component"] = a.ComponentCode,
                ["Description"] = a.Description,
                ["Origin"] = a.OriginType.ToString(),
                ["Status"] = a.Status.ToString(),
                ["Signed Amount"] = signed.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture),
                ["Pension Delta"] = penDelta.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture),
                ["Risk"] = a.RiskLevel.ToString(),
                ["Created UTC"] = a.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm")
            });
        }

        totals["Count"] = items.Count;
        totals["Net Adjustment Total"] = netSum;
        totals["Total Pension Delta"] = pensionSum;

        return new PayrollAdjustmentReportResult(normalized, title, DateTime.UtcNow, columns, rows, totals);
    }

    public async Task<string> ExportReportCsvAsync(
        int organisationId, string reportType, PayrollAdjustmentFilter filter, CancellationToken ct = default)
    {
        var report = await GenerateReportAsync(organisationId, reportType, filter, ct);
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", report.Columns.Select(EscapeCsv)));
        foreach (var row in report.Rows)
        {
            sb.AppendLine(string.Join(",", report.Columns.Select(c => EscapeCsv(row.GetValueOrDefault(c, "")))));
        }
        return sb.ToString();
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
