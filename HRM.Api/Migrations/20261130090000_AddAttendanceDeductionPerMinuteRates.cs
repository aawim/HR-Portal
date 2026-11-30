using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations;

[DbContext(typeof(HrmTeContext))]
[Migration("20261130090000_AddAttendanceDeductionPerMinuteRates")]
public partial class AddAttendanceDeductionPerMinuteRates : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "LateDeductionRatePerMinute",
            table: "ATD_AttendanceDeductionPolicies",
            type: "decimal(18,4)",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "AbsenceDeductionRatePerMinute",
            table: "ATD_AttendanceDeductionPolicies",
            type: "decimal(18,4)",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "LateDeductionRatePerMinute",
            table: "ATD_AttendanceDeductionPolicies");

        migrationBuilder.DropColumn(
            name: "AbsenceDeductionRatePerMinute",
            table: "ATD_AttendanceDeductionPolicies");
    }
}
