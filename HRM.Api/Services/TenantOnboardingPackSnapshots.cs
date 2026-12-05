using System.Text.Json;
using HRM.Models;
using HRM.OrganisationProvisioning.Contracts;
using HRM.OrganisationProvisioning.Provisioning;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services;

public static class TenantOnboardingPackSnapshots
{
    public sealed class Snapshot
    {
        public List<OrganisationTemplateDto> Templates { get; set; } = [];
        public List<RotationTemplateDto> Rotations { get; set; } = [];
        public List<DefaultAssignmentPolicyDto> Policies { get; set; } = [];
        public List<ProvisioningJobDto> Jobs { get; set; } = [];
    }

    public static async Task RestoreAsync(IDbContextFactory<HrmTeContext> factory, ProvisioningDataStore store, long orgId, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var rows = await db.Set<TenantOnboardingFlow>().AsNoTracking().Where(x => x.OrganisationId != null && (orgId == 0 || x.OrganisationId == orgId)).Select(x => new { x.OrganisationId, x.PackSnapshotJson }).ToListAsync(ct);
        foreach (var row in rows)
        {
        var tenantId = row.OrganisationId!.Value;
        var json = row.PackSnapshotJson;
        if (string.IsNullOrWhiteSpace(json) || json == "{}") continue;
        var snapshot = JsonSerializer.Deserialize<Snapshot>(json)!;
        foreach (var item in snapshot.Templates.Where(x => x.OrganisationId == tenantId)) store.OrganisationTemplates.TryAdd(item.LocalTemplateId, item);
        foreach (var item in snapshot.Rotations.Where(x => x.OrganisationId == tenantId)) store.RotationTemplates.TryAdd(item.RotationTemplateId, item);
        foreach (var item in snapshot.Policies.Where(x => x.OrganisationId == tenantId)) store.AssignmentPolicies.TryAdd(item.PolicyId, item);
        foreach (var item in snapshot.Jobs.Where(x => x.OrganisationId == tenantId)) store.ProvisioningJobs.TryAdd(item.JobId, item);
        store.AdvanceRestoredSequences(snapshot.Templates.Select(x => x.LocalTemplateId).DefaultIfEmpty().Max(), snapshot.Rotations.Select(x => x.RotationTemplateId).DefaultIfEmpty().Max(), snapshot.Policies.Select(x => x.PolicyId).DefaultIfEmpty().Max(), snapshot.Jobs.Select(x => x.JobId).DefaultIfEmpty().Max(), snapshot.Jobs.SelectMany(x => x.Items).Select(x => x.JobItemId).DefaultIfEmpty().Max());
        var codes = snapshot.Jobs.SelectMany(x => x.PackCodes).ToHashSet(StringComparer.OrdinalIgnoreCase);
        store.OrganisationAdoptedPacks.TryAdd(tenantId.ToString(), codes);
        }
    }

    public static async Task SaveAsync(IDbContextFactory<HrmTeContext> factory, ProvisioningDataStore store, long orgId, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var row = await db.Set<TenantOnboardingFlow>().SingleOrDefaultAsync(x => x.OrganisationId == orgId, ct);
        if (row is null) return;
        row.PackSnapshotJson = JsonSerializer.Serialize(new Snapshot {
            Templates = store.OrganisationTemplates.Values.Where(x => x.OrganisationId == orgId).ToList(),
            Rotations = store.RotationTemplates.Values.Where(x => x.OrganisationId == orgId).ToList(),
            Policies = store.AssignmentPolicies.Values.Where(x => x.OrganisationId == orgId).ToList(),
            Jobs = store.ProvisioningJobs.Values.Where(x => x.OrganisationId == orgId).ToList()
        });
        // Cache snapshots do not change the editable onboarding draft version.
        await db.SaveChangesAsync(ct);
    }
}
