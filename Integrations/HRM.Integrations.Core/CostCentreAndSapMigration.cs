using HRM.Integrations.Contracts;

namespace HRM.Integrations.Core;

public static class CostCentreAllocationValidator
{
    public static bool ValidateAllocations(
        IReadOnlyCollection<JobCostCentreAllocationDto> allocations,
        IReadOnlyDictionary<int, FinanceCostCentreDto> costCentres,
        DateTime effectiveDate,
        out List<string> errors)
    {
        errors = [];
        if (allocations.Count == 0)
        {
            errors.Add("At least one active cost centre allocation is required.");
            return false;
        }

        var active = allocations.Where(a =>
            a.IsActive &&
            a.EffectiveFrom.Date <= effectiveDate.Date &&
            (!a.EffectiveTo.HasValue || a.EffectiveTo.Value.Date >= effectiveDate.Date)).ToList();

        if (active.Count == 0)
        {
            errors.Add($"No cost centre allocation is effective on {effectiveDate:yyyy-MM-dd}.");
            return false;
        }

        decimal total = 0m;
        foreach (var alloc in active)
        {
            if (alloc.AllocationPercentage <= 0m || alloc.AllocationPercentage > 100m)
            {
                errors.Add($"Allocation percentage for cost centre {alloc.CostCentreCode} must be between 0.01% and 100%.");
            }

            if (!costCentres.TryGetValue(alloc.CostCentreId, out var cc))
            {
                errors.Add($"Cost centre ID {alloc.CostCentreId} was not found.");
            }
            else if (!cc.IsActive || cc.EffectiveFrom.Date > effectiveDate.Date || (cc.EffectiveTo.HasValue && cc.EffectiveTo.Value.Date < effectiveDate.Date))
            {
                errors.Add($"Cost centre '{cc.CostCentreCode}' is expired or inactive on {effectiveDate:yyyy-MM-dd}.");
            }

            total += alloc.AllocationPercentage;
        }

        if (total != 100.00m)
        {
            errors.Add($"Cost centre allocations must total exactly 100.00% (actual: {total:0.00}%).");
        }

        return errors.Count == 0;
    }
}

/// <summary>
/// Controlled migration planner for importing valid legacy Jobs.SAPNumber values into
/// IntegrationExternalReferences without overwriting existing mappings or ignoring duplicates.
/// </summary>
public static class SapNumberMigrationPlanner
{
    public static SapNumberMigrationReport PlanMigration(
        int organisationId,
        int integrationConnectionId,
        string? externalSystemCode,
        string? externalCompanyCode,
        IEnumerable<SapNumberMigrationCandidate> candidates,
        IReadOnlyCollection<IntegrationExternalReferenceDto> existingReferences)
    {
        var report = new SapNumberMigrationReport();
        var orgCandidates = candidates.Where(c => c.OrganisationId == organisationId).ToList();

        var existingByInternal = existingReferences
            .Where(r => r.OrganisationId == organisationId && r.IntegrationConnectionId == integrationConnectionId && r.IsActive)
            .ToDictionary(r => r.InternalEntityId, StringComparer.OrdinalIgnoreCase);

        var sapNumberGroups = orgCandidates
            .Where(c => !string.IsNullOrWhiteSpace(c.LegacySapNumber))
            .GroupBy(c => c.LegacySapNumber!.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        foreach (var candidate in orgCandidates)
        {
            var internalKey = candidate.JobId.ToString();
            if (existingByInternal.ContainsKey(internalKey))
            {
                // Never automatically overwrite existing external references.
                continue;
            }

            if (string.IsNullOrWhiteSpace(candidate.LegacySapNumber))
            {
                if (candidate.IsActiveJob)
                {
                    report.MissingFlags.Add($"Job #{candidate.JobId} (Individual #{candidate.IndividualId}) has no legacy SAPNumber.");
                }
                continue;
            }

            var trimmed = candidate.LegacySapNumber.Trim();
            var matches = sapNumberGroups[trimmed];
            if (matches.Select(m => m.IndividualId).Distinct().Count() > 1)
            {
                report.DuplicateFlags.Add($"SAPNumber '{trimmed}' is assigned to multiple individuals (Job #{candidate.JobId}); flagged for manual review.");
                continue;
            }

            if (matches.Count > 1 && matches.Count(m => m.IsActiveJob) > 1)
            {
                report.AmbiguousFlags.Add($"SAPNumber '{trimmed}' appears on multiple active jobs for Individual #{candidate.IndividualId}; flagged for manual review.");
                continue;
            }

            report.ValidMappings.Add(new IntegrationExternalReferenceDto
            {
                OrganisationId = organisationId,
                IntegrationConnectionId = integrationConnectionId,
                EntityType = "Job",
                InternalEntityId = internalKey,
                ExternalEntityId = trimmed,
                ExternalEntityType = "PERNR",
                ExternalSystemCode = externalSystemCode,
                ExternalCompanyCode = externalCompanyCode,
                EffectiveFrom = DateTime.UtcNow.Date,
                IsActive = true
            });
        }

        report.ValidMappingsCount = report.ValidMappings.Count;
        return report;
    }
}
