using System;
using System.IO;
using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations
{
    /// <summary>Creates the TL_ Talent & Performance Management tables and seeds Talent.* permissions. Additive only.</summary>
    [DbContext(typeof(HrmTeContext))]
    [Migration("20261129090000_TalentManagement")]
    public sealed class TalentManagement : Migration
    {
        private static string Script()
        {
            using var stream = typeof(TalentManagement).Assembly.GetManifestResourceStream("HRM.Database.Scripts.20261129_TalentManagement.sql")
                ?? throw new InvalidOperationException("Talent management SQL script is unavailable as an embedded resource.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(Script());

        /// <summary>Intentionally non-destructive: assessment history is never dropped by a rollback.</summary>
        protected override void Down(MigrationBuilder migrationBuilder) { }
    }
}
