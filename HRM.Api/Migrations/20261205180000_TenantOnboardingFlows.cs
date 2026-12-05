using HRM.Models;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HRM.Migrations;

[DbContext(typeof(HrmTeContext))]
[Migration("20261205180000_TenantOnboardingFlows")]
public sealed class TenantOnboardingFlows : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE dbo.TO_TenantOnboardingFlows (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            Version bigint NOT NULL,
            PayloadJson nvarchar(max) NOT NULL,
            Status nvarchar(40) NOT NULL,
            CreatedByUserId int NOT NULL,
            OrganisationId int NULL,
            AdministratorUserId int NULL,
            UpdatedAtUtc datetime2 NOT NULL,
            IdentityVerifiedAtUtc datetime2 NULL,
            SetupCompletedAtUtc datetime2 NULL,
            SetupProgressJson nvarchar(max) NOT NULL,
            PackSnapshotJson nvarchar(max) NOT NULL
        );
        CREATE UNIQUE INDEX IX_TO_TenantOnboardingFlows_OrganisationId ON dbo.TO_TenantOnboardingFlows(OrganisationId) WHERE OrganisationId IS NOT NULL;
        CREATE INDEX IX_TO_TenantOnboardingFlows_AdministratorUserId ON dbo.TO_TenantOnboardingFlows(AdministratorUserId);
        """);
    protected override void Down(MigrationBuilder m) => throw new NotSupportedException("Preserve tenant onboarding and identity audit records.");
}
