using System.IO;
using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations;

/// <summary>
/// Additive, idempotent EF Core migration provisioning the PeopleAxis Commercial SaaS (SAAS_),
/// Enterprise Integration Hub & SAP (INT_), Commercial/SOE Employment Policy Framework (EP_),
/// and Universal Multi-Industry HCM (MI_) physical tables.
/// Preserves all existing DHR/HRM tables and data.
/// </summary>
[DbContext(typeof(HrmTeContext))]
[Migration("20261205120000_PeopleAxisEnterprisePlatformAndMultiIndustry")]
public sealed class PeopleAxisEnterprisePlatformAndMultiIndustry : Migration
{
    private static readonly string[] ScriptResources =
    [
        "HRM.Database.Scripts.20261205_PeopleAxisSaaSPlatform.sql",
        "HRM.Database.Scripts.20261205_EnterpriseIntegrationHub.sql",
        "HRM.Database.Scripts.20261205_SoeCommercialEmploymentFramework.sql",
        "HRM.Database.Scripts.20261205_UniversalMultiIndustryHCM.sql"
    ];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        var assembly = typeof(PeopleAxisEnterprisePlatformAndMultiIndustry).Assembly;
        foreach (var resourceName in ScriptResources)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Embedded migration script '{resourceName}' was not found.");
            using var reader = new StreamReader(stream);
            var sql = reader.ReadToEnd();
            if (!string.IsNullOrWhiteSpace(sql))
            {
                migrationBuilder.Sql(sql);
            }
        }
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Non-destructive rollback policy: additive enterprise tables are not dropped automatically
        // in Down() to protect financial, audit, subscription, and employment policy history.
    }
}
