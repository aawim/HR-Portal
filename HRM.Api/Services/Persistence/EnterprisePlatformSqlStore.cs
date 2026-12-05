using System.Text.Json;
using HRM.Core.DTOs.EmploymentPolicies;
using HRM.Core.DTOs.MultiIndustry;
using HRM.Core.DTOs.SaaS;
using HRM.Integrations.Contracts;
using HRM.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HRM.Api.Services.Persistence;

/// <summary>
/// Parameterized SQL Server write-through persistence for the additive SAAS_, INT_, EP_, and MI_ tables.
/// Keeps HrmTeContext core mappings untouched while ensuring durable SQL persistence across restarts.
/// </summary>
public sealed class EnterprisePlatformSqlStore
{
    private readonly IDbContextFactory<HrmTeContext> _dbFactory;
    private readonly ILogger<EnterprisePlatformSqlStore> _logger;

    public EnterprisePlatformSqlStore(
        IDbContextFactory<HrmTeContext> dbFactory,
        ILogger<EnterprisePlatformSqlStore> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task TryPersistInvoiceAsync(InvoiceDto inv, CancellationToken ct = default)
    {
        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            if (!db.Database.IsSqlServer()) return;
            await using var conn = (SqlConnection)db.Database.GetDbConnection();
            await conn.OpenAsync(ct);

            const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.SAAS_Tenants WHERE TenantId = @TenantId)
AND NOT EXISTS (SELECT 1 FROM dbo.SAAS_Invoices WHERE InvoiceNumber = @InvoiceNumber)
BEGIN
    INSERT INTO dbo.SAAS_Invoices
        (TenantId, InvoiceNumber, Status, CurrencyCode, SubtotalAmount, DiscountAmount, TaxAmount, TotalAmount, AmountPaid, PaymentMethod, IssuedAtUtc, DueAtUtc, PaidAtUtc)
    VALUES
        (@TenantId, @InvoiceNumber, @Status, @CurrencyCode, @SubtotalAmount, @DiscountAmount, @TaxAmount, @TotalAmount, @AmountPaid, @PaymentMethod, @IssuedAtUtc, @DueAtUtc, @PaidAtUtc);
END";
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TenantId", inv.TenantId);
            cmd.Parameters.AddWithValue("@InvoiceNumber", inv.InvoiceNumber);
            cmd.Parameters.AddWithValue("@Status", (int)inv.Status);
            cmd.Parameters.AddWithValue("@CurrencyCode", inv.CurrencyCode);
            cmd.Parameters.AddWithValue("@SubtotalAmount", inv.SubtotalAmount);
            cmd.Parameters.AddWithValue("@DiscountAmount", inv.DiscountAmount);
            cmd.Parameters.AddWithValue("@TaxAmount", inv.TaxAmount);
            cmd.Parameters.AddWithValue("@TotalAmount", inv.TotalAmount);
            cmd.Parameters.AddWithValue("@AmountPaid", inv.AmountPaid);
            cmd.Parameters.AddWithValue("@PaymentMethod", inv.PaymentMethod);
            cmd.Parameters.AddWithValue("@IssuedAtUtc", inv.IssuedAtUtc);
            cmd.Parameters.AddWithValue("@DueAtUtc", inv.DueAtUtc);
            cmd.Parameters.AddWithValue("@PaidAtUtc", (object?)inv.PaidAtUtc ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQL write-through skipped for invoice {InvoiceNumber}.", inv.InvoiceNumber);
        }
    }

    public async Task TryPersistOrganisationIndustryProfileAsync(OrganisationIndustryProfileDto profile, CancellationToken ct = default)
    {
        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            if (!db.Database.IsSqlServer()) return;
            await using var conn = (SqlConnection)db.Database.GetDbConnection();
            await conn.OpenAsync(ct);

            const string sql = @"
MERGE dbo.MI_OrganisationIndustryProfiles AS target
USING (SELECT @OrganisationID AS OrganisationID) AS src
ON target.OrganisationID = src.OrganisationID
WHEN MATCHED THEN
    UPDATE SET
        PrimaryProfileCode = @PrimaryProfileCode,
        OwnershipType = @OwnershipType,
        LegalEntityType = @LegalEntityType,
        OperationalActivity = @OperationalActivity,
        OrganisationSize = @OrganisationSize,
        JurisdictionCode = @JurisdictionCode,
        ComplexityLevel = @ComplexityLevel,
        EnabledCapabilitiesJson = @EnabledCapabilitiesJson,
        SimplifiedNavigationEnabled = @SimplifiedNavigationEnabled,
        UpdatedAtUtc = SYSUTCDATETIME()
WHEN NOT MATCHED THEN
    INSERT (OrganisationID, PrimaryProfileCode, OwnershipType, LegalEntityType, OperationalActivity, OrganisationSize, JurisdictionCode, ComplexityLevel, EnabledCapabilitiesJson, SimplifiedNavigationEnabled)
    VALUES (@OrganisationID, @PrimaryProfileCode, @OwnershipType, @LegalEntityType, @OperationalActivity, @OrganisationSize, @JurisdictionCode, @ComplexityLevel, @EnabledCapabilitiesJson, @SimplifiedNavigationEnabled);";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@OrganisationID", profile.OrganisationId);
            cmd.Parameters.AddWithValue("@PrimaryProfileCode", profile.PrimaryProfileCode);
            cmd.Parameters.AddWithValue("@OwnershipType", profile.OwnershipType);
            cmd.Parameters.AddWithValue("@LegalEntityType", profile.LegalEntityType);
            cmd.Parameters.AddWithValue("@OperationalActivity", profile.OperationalActivity);
            cmd.Parameters.AddWithValue("@OrganisationSize", profile.OrganisationSize);
            cmd.Parameters.AddWithValue("@JurisdictionCode", profile.JurisdictionCode);
            cmd.Parameters.AddWithValue("@ComplexityLevel", (int)profile.ComplexityLevel);
            cmd.Parameters.AddWithValue("@EnabledCapabilitiesJson", JsonSerializer.Serialize(profile.EnabledCapabilities));
            cmd.Parameters.AddWithValue("@SimplifiedNavigationEnabled", profile.SimplifiedNavigationEnabled);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQL write-through skipped for OrganisationIndustryProfile Org #{OrgId}.", profile.OrganisationId);
        }
    }

    public async Task TryPersistEmploymentPolicyAsync(EmploymentPolicyDto policy, int actorUserId, CancellationToken ct = default)
    {
        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            if (!db.Database.IsSqlServer()) return;
            await using var conn = (SqlConnection)db.Database.GetDbConnection();
            await conn.OpenAsync(ct);

            const string sql = @"
INSERT INTO dbo.EP_EmploymentPolicies
    (OrganisationID, LegalEntityID, PolicyCode, PolicyName, PolicyType, ScopeLevel, TargetRegime, JurisdictionCode, VersionNumber, Status, EffectiveFrom, EffectiveTo, ParametersJson, CreatedBy)
VALUES
    (@OrganisationID, @LegalEntityID, @PolicyCode, @PolicyName, @PolicyType, @ScopeLevel, @TargetRegime, @JurisdictionCode, @VersionNumber, @Status, @EffectiveFrom, @EffectiveTo, @ParametersJson, @CreatedBy);";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@OrganisationID", policy.OrganisationId);
            cmd.Parameters.AddWithValue("@LegalEntityID", (object?)policy.LegalEntityId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PolicyCode", policy.PolicyCode);
            cmd.Parameters.AddWithValue("@PolicyName", policy.PolicyName);
            cmd.Parameters.AddWithValue("@PolicyType", (int)policy.PolicyType);
            cmd.Parameters.AddWithValue("@ScopeLevel", (int)policy.ScopeLevel);
            cmd.Parameters.AddWithValue("@TargetRegime", (object?)(int?)policy.TargetRegime ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@JurisdictionCode", policy.JurisdictionCode);
            cmd.Parameters.AddWithValue("@VersionNumber", policy.VersionNumber);
            cmd.Parameters.AddWithValue("@Status", (int)policy.Status);
            cmd.Parameters.AddWithValue("@EffectiveFrom", policy.EffectiveFrom.Date);
            cmd.Parameters.AddWithValue("@EffectiveTo", (object?)policy.EffectiveTo?.Date ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ParametersJson", JsonSerializer.Serialize(policy.Parameters));
            cmd.Parameters.AddWithValue("@CreatedBy", actorUserId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQL write-through skipped for EmploymentPolicy {PolicyCode}.", policy.PolicyCode);
        }
    }

    public async Task TryPersistFieldAttendanceEventAsync(FieldAttendanceEventDto evt, CancellationToken ct = default)
    {
        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            if (!db.Database.IsSqlServer()) return;
            await using var conn = (SqlConnection)db.Database.GetDbConnection();
            await conn.OpenAsync(ct);

            const string sql = @"
IF NOT EXISTS (SELECT 1 FROM dbo.MI_FieldAttendanceEvents WHERE EventID = @EventID)
BEGIN
    INSERT INTO dbo.MI_FieldAttendanceEvents
        (EventID, OrganisationID, IndividualID, JobID, DeviceID, EventType, DeviceTimestampUtc, ServerReceiptUtc, GeofenceVerified, CapturedOffline, TripOrAssignmentReference)
    VALUES
        (@EventID, @OrganisationID, @IndividualID, @JobID, @DeviceID, @EventType, @DeviceTimestampUtc, @ServerReceiptUtc, @GeofenceVerified, @CapturedOffline, @TripOrAssignmentReference);
END";
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@EventID", evt.EventId);
            cmd.Parameters.AddWithValue("@OrganisationID", evt.OrganisationId);
            cmd.Parameters.AddWithValue("@IndividualID", evt.IndividualId);
            cmd.Parameters.AddWithValue("@JobID", evt.JobId);
            cmd.Parameters.AddWithValue("@DeviceID", evt.DeviceId);
            cmd.Parameters.AddWithValue("@EventType", evt.EventType);
            cmd.Parameters.AddWithValue("@DeviceTimestampUtc", evt.DeviceTimestampUtc);
            cmd.Parameters.AddWithValue("@ServerReceiptUtc", evt.ServerReceiptUtc);
            cmd.Parameters.AddWithValue("@GeofenceVerified", evt.GeofenceVerified);
            cmd.Parameters.AddWithValue("@CapturedOffline", evt.CapturedOffline);
            cmd.Parameters.AddWithValue("@TripOrAssignmentReference", (object?)evt.TripOrAssignmentReference ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQL write-through skipped for FieldAttendanceEvent {EventId}.", evt.EventId);
        }
    }
}
