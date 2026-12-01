using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Migrations;

[DbContext(typeof(HrmTeContext))]
[Migration("20261201100000_SeedLeadershipAppointmentTypes")]
public partial class SeedLeadershipAppointmentTypes : Migration
{
    private static readonly string[] Names =
    [
        "Minister", "State Minister", "Deputy Minister", "Political Director",
        "Executive Coordinator", "Senior Executive Director", "Board Chair",
        "Board Vice Chair", "Board Member", "Commissioner", "Deputy Commissioner",
        "Special Envoy", "Advisor"
    ];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var name in Names)
        {
            var escaped = name.Replace("'", "''");
            migrationBuilder.Sql($$"""
                IF NOT EXISTS (SELECT 1 FROM [LM_AppointmentTypes] WHERE [Name] = N'{{escaped}}')
                    INSERT INTO [LM_AppointmentTypes] ([Name], [Description], [IsActive])
                    VALUES (N'{{escaped}}', N'Standard leadership appointment type.', 1);
                """);
        }
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var name in Names)
        {
            var escaped = name.Replace("'", "''");
            migrationBuilder.Sql($$"""
                DELETE t FROM [LM_AppointmentTypes] t
                WHERE t.[Name] = N'{{escaped}}'
                  AND NOT EXISTS (SELECT 1 FROM [LM_Appointments] a WHERE a.[LeadershipAppointmentTypeId] = t.[LeadershipAppointmentTypeId]);
                """);
        }
    }
}
