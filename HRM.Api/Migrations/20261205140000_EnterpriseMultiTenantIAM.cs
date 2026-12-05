using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations
{
    [DbContext(typeof(HrmTeContext))]
    [Migration("20261205140000_EnterpriseMultiTenantIAM")]
    public partial class EnterpriseMultiTenantIAM : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var script = LoadEmbeddedScript("HRM.Database.Scripts.20261205_EnterpriseMultiTenantIAM.sql");
            migrationBuilder.Sql(script);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Non-destructive rollback policy: preserve IAM audit & membership tables by default.
            // To perform a clean test-environment teardown, drop IAM_* tables in reverse FK order.
            migrationBuilder.Sql("PRINT 'EnterpriseMultiTenantIAM Down(): non-destructive rollback (IAM_* tables preserved).';");
        }

        private static string LoadEmbeddedScript(string resourceName)
        {
            var assembly = typeof(EnterpriseMultiTenantIAM).Assembly;
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Embedded SQL script '{resourceName}' not found.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
