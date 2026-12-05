using HRM.DTOs.Organisation;
using HRM.DTOs.UserContext;
using HRM.Services;
using HRM.Services.Interfaces;
using HRM.Models;
using HRM.Models.WorkPlanning;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HRM.Api.UnitTests;

public sealed class TenantOnboardingFlowTests
{
    private static TenantOnboardingFlowDto Valid() => new()
    {
        Organisation = new() { Name = "New tenant", RegistrationNumber = "TENANT-01" },
        IndustryCode = "GOVERNMENT", DepartmentName = "Administration",
        IdentityNumber = "A123456", FirstName = "First", LastName = "Administrator",
        DateOfBirth = new DateTime(1990, 1, 1), GenderTypeId = 1, NationalityId = 1,
        Email = "admin@example.test", JobTypeId = 1, PositionId = 1,
        JoinedDate = DateTime.Today, GrantAdminPortal = true,
        OrganisationPermissionIds = [1, 2], AdministratorPermissionIds = [1]
    };

    [Fact]
    public void New_tenant_does_not_require_an_existing_staff_or_user_id()
    {
        var draft = Valid();
        draft.ValidateActivation();
        Assert.Null(draft.AdministratorUserId);
        Assert.Null(draft.JobId);
        Assert.Equal(0, draft.Organisation.Id);
    }

    [Fact]
    public void Administrator_cannot_receive_permissions_outside_the_tenant_ceiling()
    {
        var draft = Valid();
        draft.AdministratorPermissionIds.Add(999);
        Assert.Throws<InvalidOperationException>(draft.ValidateActivation);
    }

    [Theory]
    [InlineData("identity")]
    [InlineData("department")]
    [InlineData("industry")]
    [InlineData("email")]
    [InlineData("job")]
    [InlineData("portal")]
    [InlineData("future-job")]
    public void Activation_refuses_incomplete_login_prerequisites(string missing)
    {
        var draft = Valid();
        switch (missing)
        {
            case "identity": draft.IdentityNumber = ""; break;
            case "department": draft.DepartmentName = ""; break;
            case "industry": draft.IndustryCode = ""; break;
            case "email": draft.Email = "not-an-email"; break;
            case "job": draft.JobTypeId = 0; break;
            case "portal": draft.GrantAdminPortal = false; break;
            case "future-job": draft.JoinedDate = DateTime.Today.AddDays(1); break;
        }
        Assert.Throws<InvalidOperationException>(draft.ValidateActivation);
    }

    [Fact]
    public async Task A_context_flag_without_an_explicit_platform_grant_cannot_read_tenant_drafts()
    {
        var access = StubProxy.For<IUserAccessService>((method, _) => method == "RequireContextAsync"
            ? Task.FromResult(new UserContextDto { UserId = 1, IsSuperAdministrator = true })
            : throw new Exception(method));
        var service = new TenantOnboardingFlowService(new QueryFactory(), access, null!);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ListAsync(default));
    }

    [Fact]
    public async Task Activation_creates_connected_first_administrator_and_retry_does_not_duplicate_records()
    {
        var factory = new QueryFactory(ignoreTransactions: true);
        await using (var db = factory.CreateDbContext())
        {
            db.Organisations.Add(new() { BusinessEntityID = 10, OrganisationName = "Platform" });
            db.UserOrganisations.Add(new() { UserOrganisationID = 1, BusinessEntityID = 10 });
            db.Users.Add(new() { UserId = 1, BusinessEntityID = 100, Username = "platform", IsActive = true, LocalUserStateId = 1, UserOrganisationId = 1, AdminPortalAccessEnabled = true, AdminPortalAccessOrganisationId = 1 });
            db.Jobs.Add(new() { JobId = 10, IndividualID = 100, OrganisationID = 10, JobStateId = 4, JoinedDate = DateTime.Today.AddDays(-1) });
            db.Roles.AddRange(new() { RoleID = 1, RoleKey = "Super.Admin.Manage", Name = "Platform" }, new() { RoleID = 2, RoleKey = "Admin", Name = "Tenant Admin", ContextId = 1 });
            db.UserRoles.Add(new() { UserId = 1, UserOrganisationId = 1, RoleId = 1, IsActive = true });
            db.BusinessEntityTypes.AddRange(new() { BusinessEntityTypeId = 1, TypeName = "Organisation" }, new() { BusinessEntityTypeId = 2, TypeName = "Individual" });
            db.OrganisationTypes.Add(new() { OrganisationTypeId = 1, TypeName = "Tenant" });
            db.OrganisationStructureTypes.Add(new() { OrganisationStructureTypeId = 1, TypeName = "Department" });
            db.Countries.Add(new() { CountryId = 1, NameEnglish = "Maldives" });
            db.JobTypes.Add(new() { JobTypeId = 1, TypeName = "Permanent" });
            db.PositionFrameworks.Add(new() { FrameworkId = 1, Code = "CUSTOM", Name = "Custom", IsActive = true });
            db.Positions.Add(new() { PositionId = 1, Name = "Administrator", PositionFrameworkId = 1, IsGlobal = true, IsActive = true });
            await db.SaveChangesAsync();
        }
        var access = new FakeAccess();
        var logs = StubProxy.For<IOperationLogService>((method, _) => method == "CreateAsync" ? Task.FromResult(new OperationLog { OperationLogId = 9 }) : throw new Exception(method));
        var service = new TenantOnboardingFlowService(factory, access, logs);
        var draft = Valid();
        draft.Organisation.TypeId = 1; draft.Organisation.CountryId = 1; draft.DepartmentTypeId = 1;
        draft.OrganisationPermissionIds = [2]; draft.AdministratorPermissionIds = [2];
        draft = await service.SaveAsync(draft, default);
        var first = await service.ActivateAsync(draft.Id, default);
        var retry = await service.ActivateAsync(draft.Id, default);
        Assert.Equal(first.AdministratorUserId, retry.AdministratorUserId);
        await using var verify = factory.CreateDbContext();
        Assert.Equal(2, await verify.Organisations.CountAsync());
        var administrator = await verify.Users.SingleAsync(x => x.UserId == first.AdministratorUserId);
        Assert.True(administrator.IsActive);
        Assert.True(administrator.AdminPortalAccessEnabled);
        var job = await verify.Jobs.SingleAsync(x => x.OrganisationID == first.Organisation.Id);
        Assert.Equal(administrator.BusinessEntityID, job.IndividualID);
        Assert.Equal(4, job.JobStateId);
        var assignment = await verify.Set<ScopeScheduleAssignment>().SingleAsync();
        Assert.Equal(first.Organisation.Id, assignment.OrganisationId);
        Assert.Equal(31, assignment.WorkingDaysMask);
        var template = await verify.WorkTemplates.SingleAsync();
        Assert.Equal(new TimeOnly(8, 0), template.DefaultStartTime);
        Assert.Equal(new TimeOnly(14, 0), template.DefaultEndTime);
        Assert.Null((await verify.Set<TenantOnboardingFlow>().SingleAsync()).IdentityVerifiedAtUtc);

        // The first tenant administrator can delegate locally without a pre-existing workflow.
        var flow = await verify.Set<TenantOnboardingFlow>().SingleAsync();
        flow.Status = "Activated";
        verify.Users.Add(new() { UserId = 20, BusinessEntityID = 200, Username = "other-staff", IsActive = true, LocalUserStateId = 1, UserOrganisationId = administrator.UserOrganisationId });
        verify.Jobs.Add(new() { JobId = 20, IndividualID = 200, OrganisationID = first.Organisation.Id, OrganisationStructureId = job.OrganisationStructureId, JobTypeId = 1, JobStateId = 4, JoinedDate = DateTime.Today });
        verify.JobPositions.Add(new() { JobPositionId = 20, JobId = 20, PositionId = 20, JobPositionStateId = 4, FromDate = DateTime.Today });
        await verify.SaveChangesAsync();
        var tenantAccess = new FakeAccess { Organisation = first.Organisation.Id, Actor = new UserContextDto { UserId = administrator.UserId, IndividualId = administrator.BusinessEntityID } };
        tenantAccess.Permissions.Add("Admin");
        var contexts = StubProxy.For<IUserContextService>((method, _) => method == "InvalidateAsync" ? Task.CompletedTask : throw new Exception(method));
        var grants = new AdminAccessGrantService(factory, tenantAccess, logs, null!, contexts);
        var result = await grants.SubmitAsync(first.Organisation.Id, 20, [], [2], "Delegate tenant administration");
        Assert.True(result.Success, result.Message);
        await using var delegated = factory.CreateDbContext();
        Assert.True((await delegated.Users.SingleAsync(x => x.UserId == 20)).AdminPortalAccessEnabled);
        var outsideCeiling = await grants.SubmitAsync(first.Organisation.Id, 20, [], [1], "Attempt platform escalation");
        Assert.False(outsideCeiling.Success);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => grants.SubmitAsync(10, 1, [], [2], "Attempt cross-tenant grant"));
    }

    [Fact]
    public async Task Pack_state_survives_restart_without_reusing_imported_template_identifiers()
    {
        var factory = new QueryFactory();
        await using (var db = factory.CreateDbContext())
        {
            db.Set<TenantOnboardingFlow>().Add(new() { Id = Guid.NewGuid(), OrganisationId = 99, Status = "Activated" });
            await db.SaveChangesAsync();
        }
        var original = new HRM.OrganisationProvisioning.Provisioning.ProvisioningDataStore();
        original.OrganisationTemplates[7000] = new() { LocalTemplateId = 7000, OrganisationId = 99, TemplateCode = "TENANT-99", TemplateName = "Tenant template" };
        await TenantOnboardingPackSnapshots.SaveAsync(factory, original, 99, default);
        var restarted = new HRM.OrganisationProvisioning.Provisioning.ProvisioningDataStore();
        await TenantOnboardingPackSnapshots.RestoreAsync(factory, restarted, 0, default);
        Assert.Equal(99, restarted.OrganisationTemplates[7000].OrganisationId);
        Assert.True(restarted.NextLocalTemplateId() > 7000);
        Assert.DoesNotContain(restarted.OrganisationTemplates.Values, x => x.TemplateCode == "TENANT-99" && x.OrganisationId != 99);
    }
}
