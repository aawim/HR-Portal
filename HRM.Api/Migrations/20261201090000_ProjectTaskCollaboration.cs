using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations;

[DbContext(typeof(HrmTeContext))]
[Migration("20261201090000_ProjectTaskCollaboration")]
public partial class ProjectTaskCollaboration : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "ParentTaskId", table: "PR_ProjectTasks", type: "int", nullable: true);
        migrationBuilder.AddColumn<int>(name: "DurationMinutes", table: "PR_ProjectTasks", type: "int", nullable: true);

        migrationBuilder.CreateTable(
            name: "PR_ProjectTaskComments",
            columns: table => new
            {
                CommentId = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                TaskId = table.Column<int>(type: "int", nullable: false),
                AuthorStaffId = table.Column<int>(type: "int", nullable: false),
                AuthorName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                CommentText = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PR_ProjectTaskComments", x => x.CommentId);
                table.ForeignKey("FK_PR_ProjectTaskComments_PR_ProjectTasks_TaskId", x => x.TaskId, "PR_ProjectTasks", "TaskId", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PR_ProjectTaskDependencies",
            columns: table => new
            {
                TaskId = table.Column<int>(type: "int", nullable: false),
                DependsOnTaskId = table.Column<int>(type: "int", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PR_ProjectTaskDependencies", x => new { x.TaskId, x.DependsOnTaskId });
                table.ForeignKey("FK_PR_ProjectTaskDependencies_Task", x => x.TaskId, "PR_ProjectTasks", "TaskId", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_PR_ProjectTaskDependencies_Dependency", x => x.DependsOnTaskId, "PR_ProjectTasks", "TaskId", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(name: "IX_PR_ProjectTasks_ParentTaskId", table: "PR_ProjectTasks", column: "ParentTaskId");
        migrationBuilder.CreateIndex(name: "IX_PR_ProjectTaskComments_TaskId_CreatedAtUtc", table: "PR_ProjectTaskComments", columns: new[] { "TaskId", "CreatedAtUtc" });
        migrationBuilder.CreateIndex(name: "IX_PR_ProjectTaskDependencies_DependsOnTaskId", table: "PR_ProjectTaskDependencies", column: "DependsOnTaskId");
        migrationBuilder.AddForeignKey(name: "FK_PR_ProjectTasks_ParentTask", table: "PR_ProjectTasks", column: "ParentTaskId", principalTable: "PR_ProjectTasks", principalColumn: "TaskId", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "PR_ProjectTaskComments");
        migrationBuilder.DropTable(name: "PR_ProjectTaskDependencies");
        migrationBuilder.DropForeignKey(name: "FK_PR_ProjectTasks_ParentTask", table: "PR_ProjectTasks");
        migrationBuilder.DropIndex(name: "IX_PR_ProjectTasks_ParentTaskId", table: "PR_ProjectTasks");
        migrationBuilder.DropColumn(name: "ParentTaskId", table: "PR_ProjectTasks");
        migrationBuilder.DropColumn(name: "DurationMinutes", table: "PR_ProjectTasks");
    }
}
