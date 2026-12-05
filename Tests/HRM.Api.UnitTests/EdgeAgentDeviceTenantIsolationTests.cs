using HRM.DTOs.EdgeAttendance;
using HRM.DTOs.UserContext;
using HRM.Models;
using HRM.Models.Archives;
using HRM.Models.EdgeAttendance;
using HRM.Services.EdgeAttendance;
using HRM.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HRM.Api.UnitTests;

public sealed class EdgeAgentDeviceTenantIsolationTests
{
    private static (TestDbFactory Factory, EdgeAttendanceIngestionService Ingestion) CreateDbFixture()
    {
        var options = new DbContextOptionsBuilder<HrmTeContext>()
            .UseInMemoryDatabase($"EdgeDeviceIsolation_{Guid.NewGuid():N}")
            .Options;
        var factory = new TestDbFactory(options);

        using (var db = factory.CreateDbContext())
        {
            db.Organisations.AddRange(
                new Organisation { BusinessEntityID = 10, OrganisationName = "Org A Hospital" },
                new Organisation { BusinessEntityID = 20, OrganisationName = "Org B Resort" });

            db.EdgeAttendanceAgents.AddRange(
                new EdgeAttendanceAgent { EdgeAttendanceAgentId = 1, AgentIdentifier = "agent-org-a", OrganisationId = 10, CertificateThumbprint = "AA11", CertificateIssuer = "CN=CA", CertificateNotAfterUtc = DateTime.UtcNow.AddYears(1), IsActive = true },
                new EdgeAttendanceAgent { EdgeAttendanceAgentId = 2, AgentIdentifier = "agent-org-b", OrganisationId = 20, CertificateThumbprint = "BB22", CertificateIssuer = "CN=CA", CertificateNotAfterUtc = DateTime.UtcNow.AddYears(1), IsActive = true });

            db.AttendanceDevices.AddRange(
                new AttendanceDevice { AttendanceDeviceId = 101, OrganisationId = 10, Ipaddress = "10.0.10.5", Port = 4370, Location = "Org A Main Gate", AttendanceClientId = 1, AttendanceDeviceStateId = 1, AttendanceDeviceInOutTypeId = 1 },
                new AttendanceDevice { AttendanceDeviceId = 202, OrganisationId = 20, Ipaddress = "10.0.20.9", Port = 4370, Location = "Org B Pier", AttendanceClientId = 1, AttendanceDeviceStateId = 1, AttendanceDeviceInOutTypeId = 1 });

            db.SaveChanges();
        }

        return (factory, null!);
    }

    [Fact]
    public async Task OrgAdmin_ListDevices_ReturnsOnlyOwnOrganisationDevices()
    {
        var (factory, ingestion) = CreateDbFixture();
        var svc = new EdgeAgentManagementService(factory, new StubUserAccess(orgId: 10, isSuperAdmin: false), ingestion);

        var devices = await svc.ListDevicesAsync();
        Assert.Single(devices);
        Assert.Equal(101, devices[0].Id);
        Assert.Equal(10, devices[0].OrganisationId);

        var agents = await svc.ListAsync();
        Assert.Single(agents);
        Assert.Equal("agent-org-a", agents[0].AgentIdentifier);

        var orgs = await svc.ListOrganisationsAsync();
        Assert.Single(orgs);
        Assert.Equal(10, orgs[0].Id);
    }

    [Fact]
    public async Task OrgAdmin_CannotEditOrHijack_AnotherOrganisationsDeviceById()
    {
        var (factory, ingestion) = CreateDbFixture();
        var svc = new EdgeAgentManagementService(factory, new StubUserAccess(orgId: 10, isSuperAdmin: false), ingestion);

        // Attempt 1: Edit Org B device passing OrganisationId = 20
        var resCrossOrg = await svc.SaveDeviceConfigurationAsync(new EdgeAttendanceDeviceConfigurationInput
        {
            AttendanceDeviceId = 202,
            OrganisationId = 20,
            IpAddress = "10.0.99.99",
            Port = 4370,
            Location = "Tampered"
        });
        Assert.False(resCrossOrg.Success);

        // Attempt 2: IDOR hijack — pass caller's OrganisationId = 10 with Org B's AttendanceDeviceId = 202
        var resHijack = await svc.SaveDeviceConfigurationAsync(new EdgeAttendanceDeviceConfigurationInput
        {
            AttendanceDeviceId = 202,
            OrganisationId = 10,
            IpAddress = "10.0.99.99",
            Port = 4370,
            Location = "Hijacked",
            EdgeAttendanceAgentId = 1
        });
        Assert.False(resHijack.Success);

        // Verify Org B device was not modified
        await using var db = await factory.CreateDbContextAsync();
        var orgBDevice = await db.AttendanceDevices.SingleAsync(d => d.AttendanceDeviceId == 202);
        Assert.Equal(20, orgBDevice.OrganisationId);
        Assert.Equal("10.0.20.9", orgBDevice.Ipaddress);
        Assert.Equal("Org B Pier", orgBDevice.Location);
    }

    [Fact]
    public async Task OrgAdmin_CanEditOwnDevice_And_SuperAdmin_CanListAllOrganisationsDevices()
    {
        var (factory, ingestion) = CreateDbFixture();
        var orgASvc = new EdgeAgentManagementService(factory, new StubUserAccess(orgId: 10, isSuperAdmin: false), ingestion);

        var ok = await orgASvc.SaveDeviceConfigurationAsync(new EdgeAttendanceDeviceConfigurationInput
        {
            AttendanceDeviceId = 101,
            OrganisationId = 10,
            IpAddress = "10.0.10.55",
            Port = 4370,
            Location = "Org A ER Entrance",
            EdgeAttendanceAgentId = 1,
            IsEdgeEnabled = true
        });
        Assert.True(ok.Success);

        var superSvc = new EdgeAgentManagementService(factory, new StubUserAccess(orgId: 10, isSuperAdmin: true), ingestion);
        var allDevices = await superSvc.ListDevicesAsync();
        Assert.Equal(2, allDevices.Count);
    }

    private sealed class TestDbContext(DbContextOptions<HrmTeContext> options) : HrmTeContext(options)
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) { }
    }

    private sealed class TestDbFactory(DbContextOptions<HrmTeContext> options) : IDbContextFactory<HrmTeContext>
    {
        public HrmTeContext CreateDbContext() => new TestDbContext(options);
        public Task<HrmTeContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
    }

    private sealed class StubUserAccess(int orgId, bool isSuperAdmin) : IUserAccessService
    {
        private readonly UserContextDto _ctx = new()
        {
            UserId = 1,
            IndividualId = 1,
            BusinessEntityId = orgId,
            IsSuperAdministrator = isSuperAdmin,
            Organisation = new UserOrganisationDto { OrganisationBusinessEntityId = orgId, OrganisationName = $"Org {orgId}" }
        };

        public Task<UserContextDto?> GetContextAsync() => Task.FromResult<UserContextDto?>(_ctx);
        public Task<UserContextDto> RequireContextAsync() => Task.FromResult(_ctx);
        public Task<int> GetCurrentJobIdAsync() => Task.FromResult(1);
        public Task<int> GetCurrentOrganisationIdAsync() => Task.FromResult(orgId);
        public Task<int> GetCurrentIndividualIdAsync() => Task.FromResult(1);
        public Task<bool> HasPermissionAsync(string permissionKey) => Task.FromResult(permissionKey == "Edge.Agent.Manage");
        public Task<bool> HasUserGroupAsync(string groupName) => Task.FromResult(false);
        public Task<bool> HasAnyUserGroupAsync(params string[] groupNames) => Task.FromResult(false);
        public Task<bool> HasAllUserGroupsAsync(params string[] groupNames) => Task.FromResult(false);
        public Task<bool> HasOrganisationAccessAsync(int organisationId) => Task.FromResult(isSuperAdmin || organisationId == orgId);
        public Task<bool> IsEligibleAsync() => Task.FromResult(true);
        public Task<bool> HasActiveJobAsync() => Task.FromResult(true);
        public Task<UserValidationResultDto> ValidateUserAsync() => Task.FromResult(new UserValidationResultDto());
        public Task<bool> IsInRoleAsync(string roleName) => Task.FromResult(false);
        public Task<bool> CanAccessAdminPortalAsync() => Task.FromResult(true);
    }
}
