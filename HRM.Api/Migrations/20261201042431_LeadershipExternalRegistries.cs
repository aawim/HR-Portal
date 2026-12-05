using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace HRM.Migrations;

public partial class LeadershipExternalRegistries : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<int>("IndividualId", "LM_Appointments", "int", nullable: true, oldClrType: typeof(int), oldType: "int");
        migrationBuilder.AlterColumn<int>("AppointingOrganisationId", "LM_Appointments", "int", nullable: true, oldClrType: typeof(int), oldType: "int");
        migrationBuilder.AddColumn<int>("LeadershipPersonId", "LM_Appointments", "int", nullable: true);
        migrationBuilder.AddColumn<int>("AppointingAuthorityId", "LM_Appointments", "int", nullable: true);
        migrationBuilder.CreateTable("LM_LeadershipPeople", table => new
        {
            LeadershipPersonId = table.Column<int>("int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
            FullName = table.Column<string>("nvarchar(200)", maxLength: 200, nullable: false),
            Identifier = table.Column<string>("nvarchar(100)", maxLength: 100, nullable: true),
            Email = table.Column<string>("nvarchar(254)", maxLength: 254, nullable: true),
            LinkedIndividualId = table.Column<int>("int", nullable: true),
            IsActive = table.Column<bool>("bit", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_LM_LeadershipPeople", x => x.LeadershipPersonId);
            table.ForeignKey("FK_LM_LeadershipPeople_BE_Individuals_LinkedIndividualId", x => x.LinkedIndividualId, "BE_Individuals", "BusinessEntityId", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateTable("LM_AppointingAuthorities", table => new
        {
            LeadershipAppointingAuthorityId = table.Column<int>("int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
            Name = table.Column<string>("nvarchar(200)", maxLength: 200, nullable: false),
            AuthorityType = table.Column<string>("nvarchar(100)", maxLength: 100, nullable: false),
            LinkedOrganisationId = table.Column<int>("int", nullable: true),
            IsActive = table.Column<bool>("bit", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_LM_AppointingAuthorities", x => x.LeadershipAppointingAuthorityId);
            table.ForeignKey("FK_LM_AppointingAuthorities_Organisations_LinkedOrganisationId", x => x.LinkedOrganisationId, "Organisations", "BusinessEntityID", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateTable("LM_ResponsibilityTypes", table => new
        {
            LeadershipResponsibilityTypeId = table.Column<int>("int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
            Name = table.Column<string>("nvarchar(50)", maxLength: 50, nullable: false),
            Description = table.Column<string>("nvarchar(500)", maxLength: 500, nullable: true),
            IsActive = table.Column<bool>("bit", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_LM_ResponsibilityTypes", x => x.LeadershipResponsibilityTypeId));
        migrationBuilder.Sql("""
            INSERT INTO LM_LeadershipPeople (FullName, Identifier, Email, LinkedIndividualId, IsActive)
            SELECT DISTINCT LTRIM(RTRIM(COALESCE(i.FirstNameEnglish, '') + ' ' + COALESCE(i.LastNameEnglish, ''))), NULL, NULL, a.IndividualId, 1
            FROM LM_Appointments a INNER JOIN BE_Individuals i ON i.BusinessEntityId = a.IndividualId WHERE a.IndividualId IS NOT NULL;
            INSERT INTO LM_AppointingAuthorities (Name, AuthorityType, LinkedOrganisationId, IsActive)
            SELECT DISTINCT o.OrganisationName, 'Organisation', a.AppointingOrganisationId, 1
            FROM LM_Appointments a INNER JOIN Organisations o ON o.BusinessEntityID = a.AppointingOrganisationId WHERE a.AppointingOrganisationId IS NOT NULL;
            UPDATE a SET LeadershipPersonId = p.LeadershipPersonId FROM LM_Appointments a INNER JOIN LM_LeadershipPeople p ON p.LinkedIndividualId = a.IndividualId;
            UPDATE a SET AppointingAuthorityId = x.LeadershipAppointingAuthorityId FROM LM_Appointments a INNER JOIN LM_AppointingAuthorities x ON x.LinkedOrganisationId = a.AppointingOrganisationId;
            """);
        migrationBuilder.InsertData("LM_ResponsibilityTypes", new[] { "Name", "Description", "IsActive" }, new object[,]
        {
            { "Responsible Authority", "Primary organisational responsibility.", true },
            { "Oversight", "Oversight and accountability responsibility.", true },
            { "Policy Direction", "Policy direction responsibility.", true },
            { "Administrative Coordination", "Administrative coordination responsibility.", true },
            { "Board Oversight", "Board-level oversight responsibility.", true }
        });
        migrationBuilder.CreateIndex("IX_LM_LeadershipPeople_FullName", "LM_LeadershipPeople", "FullName");
        migrationBuilder.CreateIndex("IX_LM_LeadershipPeople_LinkedIndividualId", "LM_LeadershipPeople", "LinkedIndividualId");
        migrationBuilder.CreateIndex("IX_LM_AppointingAuthorities_Name", "LM_AppointingAuthorities", "Name", unique: true);
        migrationBuilder.CreateIndex("IX_LM_AppointingAuthorities_LinkedOrganisationId", "LM_AppointingAuthorities", "LinkedOrganisationId");
        migrationBuilder.CreateIndex("IX_LM_ResponsibilityTypes_Name", "LM_ResponsibilityTypes", "Name", unique: true);
        migrationBuilder.CreateIndex("IX_LM_Appointments_LeadershipPersonId", "LM_Appointments", "LeadershipPersonId");
        migrationBuilder.CreateIndex("IX_LM_Appointments_AppointingAuthorityId", "LM_Appointments", "AppointingAuthorityId");
        migrationBuilder.AddForeignKey("FK_LM_Appointments_LM_LeadershipPeople_LeadershipPersonId", "LM_Appointments", "LeadershipPersonId", "LM_LeadershipPeople", principalColumn: "LeadershipPersonId", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey("FK_LM_Appointments_LM_AppointingAuthorities_AppointingAuthorityId", "LM_Appointments", "AppointingAuthorityId", "LM_AppointingAuthorities", principalColumn: "LeadershipAppointingAuthorityId", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_LM_Appointments_LM_LeadershipPeople_LeadershipPersonId", "LM_Appointments");
        migrationBuilder.DropForeignKey("FK_LM_Appointments_LM_AppointingAuthorities_AppointingAuthorityId", "LM_Appointments");
        migrationBuilder.DropIndex("IX_LM_Appointments_LeadershipPersonId", "LM_Appointments");
        migrationBuilder.DropIndex("IX_LM_Appointments_AppointingAuthorityId", "LM_Appointments");
        migrationBuilder.DropColumn("LeadershipPersonId", "LM_Appointments");
        migrationBuilder.DropColumn("AppointingAuthorityId", "LM_Appointments");
        migrationBuilder.DropTable("LM_ResponsibilityTypes");
        migrationBuilder.DropTable("LM_LeadershipPeople");
        migrationBuilder.DropTable("LM_AppointingAuthorities");
    }
}
