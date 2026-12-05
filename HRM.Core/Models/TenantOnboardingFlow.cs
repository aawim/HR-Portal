namespace HRM.Models;

public sealed class TenantOnboardingFlow
{
    public Guid Id { get; set; }
    public long Version { get; set; }
    public string PayloadJson { get; set; } = "{}";
    public string Status { get; set; } = "Draft";
    public int CreatedByUserId { get; set; }
    public int? OrganisationId { get; set; }
    public int? AdministratorUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? IdentityVerifiedAtUtc { get; set; }
    public DateTime? SetupCompletedAtUtc { get; set; }
    public string SetupProgressJson { get; set; } = "[]";
    public string PackSnapshotJson { get; set; } = "{}";
}
