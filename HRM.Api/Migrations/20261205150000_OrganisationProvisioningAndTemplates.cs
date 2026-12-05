using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations
{
    [DbContext(typeof(HrmTeContext))]
    [Migration("20261205150000_OrganisationProvisioningAndTemplates")]
    public partial class OrganisationProvisioningAndTemplates : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var script = LoadEmbeddedScript("HRM.Database.Scripts.20261205_OrganisationProvisioningAndTemplates.sql");
            migrationBuilder.Sql(script);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("PRINT 'OrganisationProvisioningAndTemplates Down(): non-destructive rollback (CFG_* and WP_* tables preserved).';");
        }

        private static string LoadEmbeddedScript(string resourceName)
        {
            var assembly = typeof(OrganisationProvisioningAndTemplates).Assembly;
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Embedded SQL script '{resourceName}' not found.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
