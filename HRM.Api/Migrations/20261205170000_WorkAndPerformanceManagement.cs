using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations
{
    [DbContext(typeof(HrmTeContext))]
    [Migration("20261205170000_WorkAndPerformanceManagement")]
    public partial class WorkAndPerformanceManagement : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var script = LoadEmbeddedScript("HRM.Database.Scripts.20261205_WorkAndPerformanceManagement.sql");
            migrationBuilder.Sql(script);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("PRINT 'WorkAndPerformanceManagement Down(): non-destructive rollback (WM_* tables preserved).';");
        }

        private static string LoadEmbeddedScript(string resourceName)
        {
            var assembly = typeof(WorkAndPerformanceManagement).Assembly;
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Embedded SQL script '{resourceName}' not found.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
