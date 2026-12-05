using HRM.Integrations.Contracts;
using HRM.Integrations.Core;
using HRM.Integrations.FileTransfer;
using HRM.Integrations.Infrastructure;
using Xunit;

namespace HRM.Integrations.UnitTests;

public sealed class IntegrationHubUnitTests
{
    [Fact]
    public void AllowlistedMappingEngine_TransformsFieldsSafelyWithoutScriptExecution()
    {
        var engine = new AllowlistedMappingEngine();
        var mapping = new IntegrationMappingDto
        {
            MappingName = "EmployeeToSap",
            Fields =
            [
                new() { SourceField = "EmpNo", TargetField = "PERNR", TransformationType = MappingTransformationType.Trim, IsRequired = true, Sequence = 1 },
                new() { SourceField = "Status", TargetField = "STAT2", TransformationType = MappingTransformationType.CodeLookup, TransformationConfiguration = "{\"Active\":\"3\",\"Terminated\":\"0\"}", Sequence = 2 },
                new() { SourceField = "Salary", TargetField = "BETRG", TransformationType = MappingTransformationType.NumericRound, TransformationConfiguration = "2", Sequence = 3 },
                new() { SourceField = "JoinDate", TargetField = "BEGDA", TransformationType = MappingTransformationType.DateFormat, TransformationConfiguration = "yyyyMMdd", Sequence = 4 },
                new() { SourceField = "MissingField", TargetField = "COMP", TransformationType = MappingTransformationType.StaticDefault, DefaultValue = "1000", Sequence = 5 }
            ]
        };

        var result = engine.ApplyMapping(mapping, new Dictionary<string, object?>
        {
            ["EmpNo"] = "  001234  ",
            ["Status"] = "Active",
            ["Salary"] = 12500.555m,
            ["JoinDate"] = new DateTime(2026, 3, 15)
        }, out var errors);

        Assert.Empty(errors);
        Assert.Equal("001234", result["PERNR"]);
        Assert.Equal("3", result["STAT2"]);
        Assert.Equal(12500.56m, result["BETRG"]);
        Assert.Equal("20260315", result["BEGDA"]);
        Assert.Equal("1000", result["COMP"]);
    }

    [Fact]
    public void CostCentreAllocationValidator_RequiresExact100PercentAndActiveCostCentres()
    {
        var costCentres = new Dictionary<int, FinanceCostCentreDto>
        {
            [1] = new() { CostCentreId = 1, CostCentreCode = "CC-DEV", EffectiveFrom = new DateTime(2025, 1, 1), IsActive = true },
            [2] = new() { CostCentreId = 2, CostCentreCode = "CC-DX", EffectiveFrom = new DateTime(2025, 1, 1), IsActive = true },
            [3] = new() { CostCentreId = 3, CostCentreCode = "CC-ADM", EffectiveFrom = new DateTime(2025, 1, 1), EffectiveTo = new DateTime(2025, 12, 31), IsActive = true }
        };

        var validSplits = new List<JobCostCentreAllocationDto>
        {
            new() { CostCentreId = 1, CostCentreCode = "CC-DEV", AllocationPercentage = 60.00m, EffectiveFrom = new DateTime(2026, 1, 1), IsActive = true },
            new() { CostCentreId = 2, CostCentreCode = "CC-DX", AllocationPercentage = 40.00m, EffectiveFrom = new DateTime(2026, 1, 1), IsActive = true }
        };

        Assert.True(CostCentreAllocationValidator.ValidateAllocations(validSplits, costCentres, new DateTime(2026, 6, 1), out var noErrors));
        Assert.Empty(noErrors);

        var expiredSplit = new List<JobCostCentreAllocationDto>
        {
            new() { CostCentreId = 1, CostCentreCode = "CC-DEV", AllocationPercentage = 60.00m, EffectiveFrom = new DateTime(2026, 1, 1), IsActive = true },
            new() { CostCentreId = 3, CostCentreCode = "CC-ADM", AllocationPercentage = 40.00m, EffectiveFrom = new DateTime(2026, 1, 1), IsActive = true }
        };

        Assert.False(CostCentreAllocationValidator.ValidateAllocations(expiredSplit, costCentres, new DateTime(2026, 6, 1), out var errors));
        Assert.Contains(errors, e => e.Contains("expired or inactive", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SapNumberMigrationPlanner_ImportsValidAndFlagsDuplicatesAndMissing()
    {
        var candidates = new[]
        {
            new SapNumberMigrationCandidate(10, 100, 1, "800001", true),
            new SapNumberMigrationCandidate(11, 101, 1, "800002", true),
            new SapNumberMigrationCandidate(12, 102, 1, "800002", true), // Duplicate across individuals
            new SapNumberMigrationCandidate(13, 103, 1, null, true),     // Missing on active job
            new SapNumberMigrationCandidate(14, 104, 1, "800004", true)  // Already exists -> must not overwrite
        };

        var existing = new[]
        {
            new IntegrationExternalReferenceDto { OrganisationId = 1, IntegrationConnectionId = 5, InternalEntityId = "14", ExternalEntityId = "EXISTING-999", IsActive = true }
        };

        var report = SapNumberMigrationPlanner.PlanMigration(1, 5, "PRD", "1000", candidates, existing);

        Assert.Equal(1, report.ValidMappingsCount);
        Assert.Single(report.ValidMappings);
        Assert.Equal("800001", report.ValidMappings[0].ExternalEntityId);
        Assert.Equal(2, report.DuplicateFlags.Count);
        Assert.Single(report.MissingFlags);
    }

    [Fact]
    public async Task DurableQueue_RetriesTransientErrorsAndDeadLettersPermanentErrors()
    {
        var queue = new DurableIntegrationQueueService();

        var transientJob = await queue.EnqueueAsync(new IntegrationJobDto { OrganisationId = 1, ProviderCode = IntegrationProviderCodes.SapS4HanaCloud, OperationType = "SyncCostCentres", IdempotencyKey = "k-1", MaxRetries = 2 });
        var leased = await queue.TryLeaseNextAsync("worker-1", TimeSpan.FromMinutes(1));
        Assert.NotNull(leased);
        Assert.Equal(transientJob.IntegrationJobId, leased!.IntegrationJobId);

        await queue.ScheduleRetryOrDeadLetterAsync(leased.IntegrationJobId, IntegrationFailureCategory.Connection, "Transient timeout");
        var afterRetry = await queue.GetJobAsync(1, leased.IntegrationJobId);
        Assert.Equal(IntegrationJobStatus.Queued, afterRetry!.Status);
        Assert.Equal(1, afterRetry.RetryCount);

        var permJob = await queue.EnqueueAsync(new IntegrationJobDto { OrganisationId = 1, ProviderCode = IntegrationProviderCodes.SapS4HanaCloud, OperationType = "PostPayroll", IdempotencyKey = "k-2" });
        await queue.ScheduleRetryOrDeadLetterAsync(permJob.IntegrationJobId, IntegrationFailureCategory.Mapping, "Invalid GL account");
        var afterPerm = await queue.GetJobAsync(1, permJob.IntegrationJobId);
        Assert.Equal(IntegrationJobStatus.DeadLettered, afterPerm!.Status);

        var deadLetters = await queue.ListDeadLettersAsync(1);
        Assert.Single(deadLetters);
    }

    [Fact]
    public void SecureFileTransferProvider_GeneratesDeterministicPayrollCsv()
    {
        var batch = new PayrollIntegrationBatchDto
        {
            CompanyCode = "1000",
            FiscalYear = 2026,
            PostingPeriod = 12,
            Lines = [new() { LineNumber = 1, GLAccount = "500100", CostCentreCode = "CC-1000", DebitAmount = 1000.00m, CreditAmount = 0m, CurrencyCode = "USD", LineDescription = "Basic Salary" }]
        };

        var csv = SecureFileTransferProvider.GeneratePayrollJournalCsv(batch);
        Assert.Contains("500100,CC-1000,1000.00,0.00,USD,\"Basic Salary\"", csv);
    }
}
