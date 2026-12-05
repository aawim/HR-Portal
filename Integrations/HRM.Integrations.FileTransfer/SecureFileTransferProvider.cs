using System.Globalization;
using System.Text;
using HRM.Integrations.Contracts;

namespace HRM.Integrations.FileTransfer;

public sealed class SecureFileTransferProvider : IIntegrationProvider
{
    public string ProviderCode => IntegrationProviderCodes.Sftp;

    public IntegrationProviderDescriptor Descriptor => new(
        ProviderCode,
        "Secure SFTP / CSV & XML File Exchange",
        "FileTransfer",
        "SSH-key authenticated SFTP and structured CSV/XML batch exchange for air-gapped or file-based ERP interfaces.",
        [IntegrationCapabilities.EmployeeMasterData, IntegrationCapabilities.PayrollPosting, IntegrationCapabilities.Attendance, IntegrationCapabilities.Budget]);

    public Task<IntegrationConnectionResult> TestConnectionAsync(IntegrationConnectionContext context, CancellationToken cancellationToken = default)
        => Task.FromResult(new IntegrationConnectionResult
        {
            IsSuccess = context.Connection.UseSimulator,
            IsSimulated = context.Connection.UseSimulator,
            Status = context.Connection.UseSimulator ? "Connected (Simulated)" : "SftpCredentialsRequired",
            Message = context.Connection.UseSimulator
                ? "[SIMULATOR] SFTP SSH-key handshake verified."
                : "Configure SFTP host, port, and SSH key secret reference before live transfer.",
            DiscoveredCapabilities = Descriptor.SupportedCapabilities
        });

    public Task<IntegrationExecutionResult> ExecuteAsync(IntegrationExecutionContext context, CancellationToken cancellationToken = default)
        => Task.FromResult(new IntegrationExecutionResult
        {
            IsSuccess = context.Connection.UseSimulator,
            IsSimulated = context.Connection.UseSimulator,
            ExternalTransactionId = context.Connection.UseSimulator ? $"SIM-SFTP-{DateTime.UtcNow:yyyyMMddHHmmss}" : null,
            ErrorMessage = context.Connection.UseSimulator ? null : "Live SFTP credentials not configured."
        });

    public static string GeneratePayrollJournalCsv(PayrollIntegrationBatchDto batch)
    {
        var sb = new StringBuilder();
        sb.AppendLine("LineNumber,CompanyCode,FiscalYear,PostingPeriod,GLAccount,CostCentre,Debit,Credit,Currency,Description");
        foreach (var line in batch.Lines)
        {
            var desc = line.LineDescription.Replace("\"", "\"\"");
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture,
                $"{line.LineNumber},{batch.CompanyCode},{batch.FiscalYear},{batch.PostingPeriod},{line.GLAccount},{line.CostCentreCode},{line.DebitAmount:0.00},{line.CreditAmount:0.00},{line.CurrencyCode},\"{desc}\""));
        }
        return sb.ToString();
    }
}
