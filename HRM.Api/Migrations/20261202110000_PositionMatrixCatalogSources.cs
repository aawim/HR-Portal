using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations;

/// <summary>Allows Legacy and Custom matrices to be based on a Positions catalogue entry.</summary>
[DbContext(typeof(HrmTeContext))]
[Migration("20261202110000_PositionMatrixCatalogSources")]
public partial class PositionMatrixCatalogSources : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH('dbo.PF_PositionMatrix','SourcePositionID') IS NULL
                ALTER TABLE dbo.PF_PositionMatrix ADD SourcePositionID int NULL;
            ALTER TABLE dbo.PF_PositionMatrix ALTER COLUMN JobMatrixID int NULL;
            ALTER TABLE dbo.PF_PositionMatrix ALTER COLUMN JobTitleID int NULL;
            IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name='FK_PF_PositionMatrix_SourcePosition')
                ALTER TABLE dbo.PF_PositionMatrix WITH CHECK ADD CONSTRAINT FK_PF_PositionMatrix_SourcePosition FOREIGN KEY(SourcePositionID) REFERENCES dbo.Positions(PositionID);
            IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Positions') AND name='UX_Positions_PositionMatrixID')
                DROP INDEX UX_Positions_PositionMatrixID ON dbo.Positions;
            IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.PF_PositionMatrix') AND name='IX_PF_PositionMatrix_SourcePositionID')
                CREATE INDEX IX_PF_PositionMatrix_SourcePositionID ON dbo.PF_PositionMatrix(SourcePositionID);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) => throw new System.NotSupportedException("This data-preserving position-matrix migration is forward only.");
}
