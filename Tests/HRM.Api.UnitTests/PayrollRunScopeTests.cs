using HRM.Application.Contracts.Pages;
using HRM.Application.Features.Payroll;
using HRM.Application.Transport;
using HRM.Models;
using HRM.Models.Payroll;
using Xunit;

namespace HRM.Api.UnitTests;

public sealed class PayrollRunScopeTests
{
    private static readonly DateOnly PeriodStart = new(2026, 11, 1);
    private static readonly DateOnly PeriodEnd = new(2026, 11, 30);

    [Fact]
    public async Task Scope_selects_union_of_departments_teams_individuals_and_jobs()
    {
        var factory = Seed();
        var service = new HRM.Services.Payroll.PayrollSnapshotService(
            factory,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<HRM.Services.Payroll.PayrollSnapshotService>.Instance);

        async Task<int[]> RunAsync(int runId, PayrollRunScope? scope)
        {
            var items = await service.CreateOrGetRunSnapshotsAsync(10, runId, PeriodStart, PeriodEnd, scope);
            return items.Select(i => i.IndividualId).OrderBy(id => id).ToArray();
        }

        // No scope -> every active job in the organisation.
        Assert.Equal(new[] { 100, 101, 102, 103 }, await RunAsync(1, null));

        // Department only. Department 1 contains individuals 100 and 103.
        Assert.Equal(new[] { 100, 103 },
            await RunAsync(2, new PayrollRunScope(DepartmentStructureIds: new[] { 1 })));

        // Team only. Team 1's active member is individual 102 (who sits in department 3).
        Assert.Equal(new[] { 102 },
            await RunAsync(3, new PayrollRunScope(TeamIds: new[] { 1 })));

        // Individually selected employee.
        Assert.Equal(new[] { 101 },
            await RunAsync(4, new PayrollRunScope(IndividualIds: new[] { 101 })));

        // Specific job.
        Assert.Equal(new[] { 103 },
            await RunAsync(5, new PayrollRunScope(JobIds: new[] { 203 })));

        // Union: department 1 plus team 1 -> 100, 102, 103 (no duplicates, 101 excluded).
        Assert.Equal(new[] { 100, 102, 103 },
            await RunAsync(6, new PayrollRunScope(DepartmentStructureIds: new[] { 1 }, TeamIds: new[] { 1 })));
    }

    [Fact]
    public async Task Empty_scope_is_treated_as_whole_organisation()
    {
        var factory = Seed();
        var service = new HRM.Services.Payroll.PayrollSnapshotService(
            factory,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<HRM.Services.Payroll.PayrollSnapshotService>.Instance);

        var items = await service.CreateOrGetRunSnapshotsAsync(
            10, 7, PeriodStart, PeriodEnd, new PayrollRunScope());

        Assert.Equal(new[] { 100, 101, 102, 103 },
            items.Select(i => i.IndividualId).OrderBy(id => id).ToArray());
    }

    [Fact]
    public void Payroll_scope_endpoints_are_registered_for_the_api_proxy()
    {
        var contract = typeof(IEnterprisePayroll);
        var descriptor = new ApiOperationDescriptor(contract);

        var queue = descriptor.Resolve(
            nameof(IEnterprisePayroll.QueueCalculationAsync),
            new[]
            {
                new ApiArgument(typeof(int), 1),
                new ApiArgument(typeof(PayrollRunScope), new PayrollRunScope())
            });
        var queueEndpoint = ApiEndpointCatalog.Resolve(contract, queue);
        Assert.Equal("POST", queueEndpoint.Verb);
        Assert.Equal("/api/v1/enterprise-payroll/queue-calculation", queueEndpoint.Path);

        var scopeOptions = descriptor.Resolve(
            nameof(IEnterprisePayroll.GetRunScopeOptionsAsync),
            Array.Empty<ApiArgument>());
        var scopeEndpoint = ApiEndpointCatalog.Resolve(contract, scopeOptions);
        Assert.Equal("GET", scopeEndpoint.Verb);
        Assert.Equal("/api/v1/enterprise-payroll/get-run-scope-options", scopeEndpoint.Path);
    }

    private static QueryFactory Seed()
    {
        var factory = new QueryFactory(ignoreTransactions: true);
        using (var db = factory.CreateDbContext())
        {
            db.Individuals.AddRange(
                new Individual { BusinessEntityId = 100, FirstNameEnglish = "Alpha", LastNameEnglish = "A" },
                new Individual { BusinessEntityId = 101, FirstNameEnglish = "Bravo", LastNameEnglish = "B" },
                new Individual { BusinessEntityId = 102, FirstNameEnglish = "Charlie", LastNameEnglish = "C" },
                new Individual { BusinessEntityId = 103, FirstNameEnglish = "Delta", LastNameEnglish = "D" });

            db.Staffs.AddRange(
                new Staff { IndividualId = 100, EmployeeNumber = "EMP-100" },
                new Staff { IndividualId = 101, EmployeeNumber = "EMP-101" },
                new Staff { IndividualId = 102, EmployeeNumber = "EMP-102" },
                new Staff { IndividualId = 103, EmployeeNumber = "EMP-103" });

            // Department 1: individuals 100 and 103. Department 2: 101. Department 3: 102.
            db.Jobs.AddRange(
                new Job { JobId = 200, IndividualID = 100, OrganisationID = 10, OrganisationStructureId = 1, JobTypeId = 1, JobStateId = 4, BasicSalary = 10000m, JoinedDate = new DateTime(2026, 1, 1) },
                new Job { JobId = 201, IndividualID = 101, OrganisationID = 10, OrganisationStructureId = 2, JobTypeId = 1, JobStateId = 4, BasicSalary = 10000m, JoinedDate = new DateTime(2026, 1, 1) },
                new Job { JobId = 202, IndividualID = 102, OrganisationID = 10, OrganisationStructureId = 3, JobTypeId = 1, JobStateId = 4, BasicSalary = 10000m, JoinedDate = new DateTime(2026, 1, 1) },
                new Job { JobId = 203, IndividualID = 103, OrganisationID = 10, OrganisationStructureId = 1, JobTypeId = 1, JobStateId = 4, BasicSalary = 10000m, JoinedDate = new DateTime(2026, 1, 1) });

            db.Teams.Add(new Team { TeamId = 1, OrganisationId = 10, Name = "Team A", IsValid = true });
            db.TeamStaffs.Add(new TeamStaff
            {
                TeamId = 1,
                StaffId = 102,
                IsValid = true,
                StartDate = new DateTime(2026, 1, 1)
            });

            db.PayrollPeriods.Add(new PayrollPeriod
            {
                PayrollPeriodId = 1,
                OrganisationId = 10,
                PeriodYear = 2026,
                PeriodMonth = 11,
                PeriodStartDate = PeriodStart,
                PeriodEndDate = PeriodEnd,
                AttendanceCutoffDate = new DateOnly(2026, 11, 20),
                AdjustmentCutoffDate = new DateOnly(2026, 11, 22),
                PaymentDate = new DateOnly(2026, 11, 28)
            });

            for (int runId = 1; runId <= 7; runId++)
            {
                db.PayrollRuns.Add(new PayrollRun
                {
                    PayrollRunId = runId,
                    OrganisationId = 10,
                    PayrollPeriodId = 1,
                    RunType = PayrollRunType.RegularMonthly,
                    Status = PayrollRunStatus.Draft,
                    Title = $"Scope test run {runId}"
                });
            }

            db.SaveChanges();
        }
        return factory;
    }
}
