using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations;

public partial class HelpdeskBotResources : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "LanguageCode", table: "HD_HelpdeskArticles", maxLength: 10, nullable: false, defaultValue: "en");
        migrationBuilder.CreateTable(name: "HD_BotResources", columns: table => new
        {
            Id = table.Column<int>(nullable: false).Annotation("SqlServer:Identity", "1, 1"), OrganisationId = table.Column<int>(nullable: true), Title = table.Column<string>(maxLength: 250, nullable: false), ContentType = table.Column<string>(maxLength: 120, nullable: false), Status = table.Column<string>(maxLength: 20, nullable: false), SourceText = table.Column<string>(nullable: false), SourceUrl = table.Column<string>(maxLength: 1000, nullable: true), Version = table.Column<string>(maxLength: 100, nullable: true), IsVerified = table.Column<bool>(nullable: false), ProcessingError = table.Column<string>(maxLength: 2000, nullable: true), CreatedAtUtc = table.Column<DateTime>(nullable: false), IndexedAtUtc = table.Column<DateTime>(nullable: true)
        }, constraints: table => { table.PrimaryKey("PK_HD_BotResources", x => x.Id); table.ForeignKey("FK_HD_BotResources_Organisations_OrganisationId", x => x.OrganisationId, "Organisations", "BusinessEntityID", onDelete: ReferentialAction.Restrict); });
        migrationBuilder.CreateTable(name: "HD_BotResourceChunks", columns: table => new { Id = table.Column<long>(nullable: false).Annotation("SqlServer:Identity", "1, 1"), ResourceId = table.Column<int>(nullable: false), Sequence = table.Column<int>(nullable: false), Heading = table.Column<string>(maxLength: 500, nullable: false), Keywords = table.Column<string>(maxLength: 2000, nullable: false), Content = table.Column<string>(nullable: false) }, constraints: table => { table.PrimaryKey("PK_HD_BotResourceChunks", x => x.Id); table.ForeignKey("FK_HD_BotResourceChunks_HD_BotResources_ResourceId", x => x.ResourceId, "HD_BotResources", "Id", onDelete: ReferentialAction.Cascade); });
        migrationBuilder.CreateIndex("IX_HD_BotResources_OrganisationId_Status", "HD_BotResources", new[] { "OrganisationId", "Status" }); migrationBuilder.CreateIndex("IX_HD_BotResourceChunks_ResourceId_Sequence", "HD_BotResourceChunks", new[] { "ResourceId", "Sequence" }, unique: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder) => throw new NotSupportedException("Helpdesk knowledge resources are retained for audit.");
}
