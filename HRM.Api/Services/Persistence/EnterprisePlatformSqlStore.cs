using System.Text.Json;
using HRM.Application.Interfaces.EmploymentPolicies;
using HRM.Application.Interfaces.MultiIndustry;
using HRM.Core.DTOs.EmploymentPolicies;
using HRM.Core.DTOs.MultiIndustry;
using HRM.Core.DTOs.SaaS;
using HRM.Integrations.Contracts;
using HRM.Integrations.Infrastructure;
using HRM.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HRM.Api.Services.Persistence;

/// <summary>
/// Parameterized SQL Server read/write persistence and startup hydration for the additive
/// SAAS_, INT_, EP_, and MI_ tables. Keeps HrmTeContext core mappings untouched while ensuring
/// durable SQL persistence across HRM.Api restarts.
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

    /// <summary>
    /// Hydrates persisted organisation industry profiles, employment policies, and salary bands
    /// from SQL Server on API startup so state survives restarts.
    /// </summary>
    public async Task HydrateOnStartupAsync(
        IIndustryProfileService industryProfiles,
        IEmploymentPolicyService policyService,
        ICommercialEmploymentService commercialService,
        CancellationToken ct = default)
    {
        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            if (!db.Database.IsSqlServer()) return;
            await using var conn = (SqlConnection)db.Database.GetDbConnection();
            await conn.OpenAsync(ct);

            // 1. Hydrate MI_OrganisationIndustryProfiles
            if (await TableExistsAsync(conn, "MI_OrganisationIndustryProfiles", ct))
            {
                await using var cmd = new SqlCommand(
                    "SELECT OrganisationID, PrimaryProfileCode, OwnershipType, LegalEntityType, OperationalActivity, OrganisationSize, JurisdictionCode, ComplexityLevel, EnabledCapabilitiesJson, SimplifiedNavigationEnabled FROM dbo.MI_OrganisationIndustryProfiles",
                    conn);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    var orgId = reader.GetInt32(0);
                    var capsJson = reader.IsDBNull(8) ? "[]" : reader.GetString(8);
                    var caps = JsonSerializer.Deserialize<List<string>>(capsJson) ?? [];
                    industryProfiles.AssignProfile(orgId, new OrganisationIndustryProfileDto
                    {
                        OrganisationId = orgId,
                        PrimaryProfileCode = reader.GetString(1),
                        OwnershipType = reader.GetString(2),
                        LegalEntityType = reader.GetString(3),
                        OperationalActivity = reader.GetString(4),
                        OrganisationSize = reader.GetString(5),
                        JurisdictionCode = reader.GetString(6),
                        ComplexityLevel = (ConfigurationComplexityLevel)reader.GetInt32(7),
                        EnabledCapabilities = new HashSet<string>(caps, StringComparer.OrdinalIgnoreCase),
                        SimplifiedNavigationEnabled = reader.GetBoolean(9)
                    }, preserveExistingCapabilities: false);
                }
            }

            // 2. Hydrate EP_CorporateSalaryBands
            if (await TableExistsAsync(conn, "EP_CorporateSalaryBands", ct))
            {
                await using var cmd = new SqlCommand(
                    "SELECT OrganisationID, GradeCode, GradeName, JobFamily, GradeCategory, ProgressionMode, MinimumSalary, MidpointSalary, MaximumSalary, CurrencyCode, BonusEligible, OvertimeEligible, IncrementEligible, EffectiveFrom, EffectiveTo, IsApproved FROM dbo.EP_CorporateSalaryBands",
                    conn);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    commercialService.SaveSalaryBand(reader.GetInt32(0), new CorporateSalaryBandDto
                    {
                        GradeCode = reader.GetString(1),
                        GradeName = reader.GetString(2),
                        JobFamily = reader.IsDBNull(3) ? "" : reader.GetString(3),
                        GradeCategory = reader.GetString(4),
                        ProgressionMode = (SalaryProgressionMode)reader.GetInt32(5),
                        MinimumSalary = reader.GetDecimal(6),
                        MidpointSalary = reader.GetDecimal(7),
                        MaximumSalary = reader.GetDecimal(8),
                        CurrencyCode = reader.GetString(9),
                        BonusEligible = reader.GetBoolean(10),
                        OvertimeEligible = reader.GetBoolean(11),
                        IncrementEligible = reader.GetBoolean(12),
                        EffectiveFrom = reader.GetDateTime(13),
                        EffectiveTo = reader.IsDBNull(14) ? null : reader.GetDateTime(14),
                        IsApproved = reader.GetBoolean(15)
                    });
                }
            }

            // 3. Hydrate EP_EmploymentPolicies
            if (await TableExistsAsync(conn, "EP_EmploymentPolicies", ct))
            {
                await using var cmd = new SqlCommand(
                    "SELECT OrganisationID, LegalEntityID, PolicyCode, PolicyName, PolicyType, ScopeLevel, TargetRegime, JurisdictionCode, VersionNumber, Status, EffectiveFrom, EffectiveTo, ParametersJson FROM dbo.EP_EmploymentPolicies",
                    conn);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    var orgId = reader.GetInt32(0);
                    var paramsJson = reader.IsDBNull(12) ? "{}" : reader.GetString(12);
                    var parameters = JsonSerializer.Deserialize<Dictionary<string, string>>(paramsJson) ?? new(StringComparer.OrdinalIgnoreCase);
                    var status = (PolicyStatus)reader.GetInt32(9);

                    var draft = await policyService.CreateOrUpdateDraftAsync(orgId, new EmploymentPolicyDto
                    {
                        LegalEntityId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                        PolicyCode = reader.GetString(2),
                        PolicyName = reader.GetString(3),
                        PolicyType = (EmploymentPolicyType)reader.GetInt32(4),
                        ScopeLevel = (PolicyScopeLevel)reader.GetInt32(5),
                        TargetRegime = reader.IsDBNull(6) ? null : (EmploymentRegimeType)reader.GetInt32(6),
                        JurisdictionCode = reader.GetString(7),
                        VersionNumber = reader.GetInt32(8),
                        EffectiveFrom = reader.GetDateTime(10),
                        EffectiveTo = reader.IsDBNull(11) ? null : reader.GetDateTime(11),
                        Parameters = parameters
                    }, actorUserId: 0, ct);

                    if (status == PolicyStatus.Active)
                    {
                        try { await policyService.ActivatePolicyAsync(orgId, draft.PolicyId, actorUserId: 0, ct); }
                        catch { /* Leave as draft if statutory constraints changed. */ }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Startup hydration for enterprise platform tables skipped.");
        }
    }

    private static async Task<bool> TableExistsAsync(SqlConnection conn, string tableName, CancellationToken ct)
    {
        await using var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(@Table, 'U') IS NOT NULL THEN 1 ELSE 0 END", conn);
        cmd.Parameters.AddWithValue("@Table", $"dbo.{tableName}");
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) == 1;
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

    public async Task TryPersistSalaryBandAsync(CorporateSalaryBandDto band, CancellationToken ct = default)
    {
        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            if (!db.Database.IsSqlServer()) return;
            await using var conn = (SqlConnection)db.Database.GetDbConnection();
            await conn.OpenAsync(ct);

            const string sql = @"
INSERT INTO dbo.EP_CorporateSalaryBands
    (OrganisationID, GradeCode, GradeName, JobFamily, GradeCategory, ProgressionMode, MinimumSalary, MidpointSalary, MaximumSalary, CurrencyCode, BonusEligible, OvertimeEligible, IncrementEligible, EffectiveFrom, EffectiveTo, IsApproved)
VALUES
    (@OrganisationID, @GradeCode, @GradeName, @JobFamily, @GradeCategory, @ProgressionMode, @MinimumSalary, @MidpointSalary, @MaximumSalary, @CurrencyCode, @BonusEligible, @OvertimeEligible, @IncrementEligible, @EffectiveFrom, @EffectiveTo, @IsApproved);";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@OrganisationID", band.OrganisationId);
            cmd.Parameters.AddWithValue("@GradeCode", band.GradeCode);
            cmd.Parameters.AddWithValue("@GradeName", band.GradeName);
            cmd.Parameters.AddWithValue("@JobFamily", (object?)band.JobFamily ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@GradeCategory", band.GradeCategory);
            cmd.Parameters.AddWithValue("@ProgressionMode", (int)band.ProgressionMode);
            cmd.Parameters.AddWithValue("@MinimumSalary", band.MinimumSalary);
            cmd.Parameters.AddWithValue("@MidpointSalary", band.MidpointSalary);
            cmd.Parameters.AddWithValue("@MaximumSalary", band.MaximumSalary);
            cmd.Parameters.AddWithValue("@CurrencyCode", band.CurrencyCode);
            cmd.Parameters.AddWithValue("@BonusEligible", band.BonusEligible);
            cmd.Parameters.AddWithValue("@OvertimeEligible", band.OvertimeEligible);
            cmd.Parameters.AddWithValue("@IncrementEligible", band.IncrementEligible);
            cmd.Parameters.AddWithValue("@EffectiveFrom", band.EffectiveFrom.Date);
            cmd.Parameters.AddWithValue("@EffectiveTo", (object?)band.EffectiveTo?.Date ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@IsApproved", band.IsApproved);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQL write-through skipped for SalaryBand {GradeCode}.", band.GradeCode);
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
