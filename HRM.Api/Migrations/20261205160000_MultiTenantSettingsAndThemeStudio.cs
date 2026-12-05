using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations
{
    [DbContext(typeof(HrmTeContext))]
    [Migration("20261205160000_MultiTenantSettingsAndThemeStudio")]
    public partial class MultiTenantSettingsAndThemeStudio : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var script = LoadEmbeddedScript("HRM.Database.Scripts.20261205_MultiTenantSettingsAndThemeStudio.sql");
            migrationBuilder.Sql(script);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("PRINT 'MultiTenantSettingsAndThemeStudio Down(): non-destructive rollback (SET_* tables preserved).';");
        }

        private static string LoadEmbeddedScript(string resourceName)
        {
            var assembly = typeof(MultiTenantSettingsAndThemeStudio).Assembly;
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Embedded SQL script '{resourceName}' not found.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
