using HRM.Core.Constants;
using HRM.IdentityAccess.Authorization;
using HRM.IdentityAccess.Contracts;
using HRM.IdentityAccess.Contracts.Interfaces;
using HRM.IdentityAccess.Delegation;
using HRM.OrganisationProvisioning.Contracts;
using HRM.OrganisationProvisioning.Contracts.Interfaces;
using HRM.OrganisationProvisioning.Provisioning;
using HRM.OrganisationProvisioning.ProvisioningHandlers;
using Xunit;

namespace HRM.OrganisationProvisioning.Tests;

public sealed class OrganisationProvisioningTests
{
    private static (OrganisationProvisioningService Service, IamAdministrationService Iam, ProvisioningDataStore Store) CreateFixture()
    {
        var iamStore = new IamDataStore();
        var evaluator = new EnterprisePermissionEvaluator(iamStore);
        var iam = new IamAdministrationService(iamStore, evaluator);

        iam.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 1, Email = "super@peopleaxis.com", DisplayName = "Platform Super", IsPlatformSuperAdmin = true, MfaEnrolled = true });
        iam.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 100, Email = "adminA@hospital.com", DisplayName = "Hospital A Admin", IsPlatformSuperAdmin = false, MfaEnrolled = true });
        iam.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 200, Email = "adminB@resort.com", DisplayName = "Resort B Admin", IsPlatformSuperAdmin = false, MfaEnrolled = true });

        iam.UpsertOrganisationConfig(1, new OrganisationIamConfigDto
        {
            OrganisationId = 10,
            OrganisationName = "Hospital A",
            SubscriptionActive = true,
            EnabledEntitlements = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { FeatureKeys.CoreEmployees, FeatureKeys.TimeAttendance, FeatureKeys.LeaveManagement, FeatureKeys.PayrollProcessing }
        });
        iam.UpsertOrganisationConfig(1, new OrganisationIamConfigDto
        {
            OrganisationId = 20,
            OrganisationName = "Resort B (No Payroll)",
            SubscriptionActive = true,
            EnabledEntitlements = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { FeatureKeys.CoreEmployees, FeatureKeys.TimeAttendance, FeatureKeys.LeaveManagement }
        });

        var store = new ProvisioningDataStore();
        IProvisioningHandler[] handlers =
        [
            new WorkTemplateProvisioningHandler(store),
            new DutyTemplateProvisioningHandler(store),
            new RotationTemplateProvisioningHandler(store),
            new AttendancePolicyProvisioningHandler(store),
            new WorkflowTemplateProvisioningHandler(store),
            new PayrollConfigurationProvisioningHandler(store),
            new LeaveConfigurationProvisioningHandler(store),
            new RoleTemplateProvisioningHandler(store, iam)
        ];

        var service = new OrganisationProvisioningService(store, handlers, iam);
        return (service, iam, store);
    }

    [Fact]
    public async Task HospitalPack_AndMultiPack_DeduplicatesAndProvisionsIdempotently()
    {
        var (svc, _, _) = CreateFixture();

        // Adopt Healthcare Essentials + Security Operations (both reference WT_MORNING_SHIFT, WT_NIGHT_SHIFT, ATT_CROSS_MIDNIGHT)
        var preview = await svc.PreviewProvisioningAsync(new ProvisioningContext
        {
            OrganisationId = 10,
            ActorUserId = 100,
            PackCodes = ["HEALTHCARE_ESSENTIALS", "SECURITY_OPERATIONS"]
        });

        Assert.True(preview.Validation.IsValid);
        Assert.Equal(preview.NewTemplateCodes.Count, preview.NewTemplateCodes.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains("WT_MORNING_SHIFT", preview.NewTemplateCodes);
        Assert.Contains("WT_NIGHT_SHIFT", preview.NewTemplateCodes);
        Assert.Contains("ROT_NURSING_8DAY", preview.NewTemplateCodes);

        var job1 = await svc.ExecuteProvisioningAsync(new ProvisioningContext
        {
            OrganisationId = 10,
            ActorUserId = 100,
            IdempotencyKey = "idem-hosp-001",
            PackCodes = ["HEALTHCARE_ESSENTIALS", "SECURITY_OPERATIONS"]
        });

        var localCountAfterFirst = svc.ListOrganisationTemplates(10).Count;
        Assert.True(localCountAfterFirst >= 10);
        Assert.Contains(svc.ListRotationTemplates(10), r => r.Code == "ROT_NURSING_8DAY");

        // Re-running with same IdempotencyKey returns exact same job without duplicates
        var jobReplay = await svc.ExecuteProvisioningAsync(new ProvisioningContext
        {
            OrganisationId = 10,
            ActorUserId = 100,
            IdempotencyKey = "idem-hosp-001",
            PackCodes = ["HEALTHCARE_ESSENTIALS", "SECURITY_OPERATIONS"]
        });
        Assert.Equal(job1.JobId, jobReplay.JobId);

        // Re-running with a new key reuses existing configurations instead of duplicating
        var job2 = await svc.ExecuteProvisioningAsync(new ProvisioningContext
        {
            OrganisationId = 10,
            ActorUserId = 100,
            IdempotencyKey = "idem-hosp-002",
            PackCodes = ["HEALTHCARE_ESSENTIALS"]
        });
        Assert.Equal(localCountAfterFirst, svc.ListOrganisationTemplates(10).Count);
        Assert.Equal(job2.TotalItems, job2.SkippedItems);
    }

    [Fact]
    public async Task Rollback_RemovesUnusedTemplates_ButPreservesOperationallyReferencedTemplates()
    {
        var (svc, _, _) = CreateFixture();
        var job = await svc.ExecuteProvisioningAsync(new ProvisioningContext
        {
            OrganisationId = 10,
            ActorUserId = 100,
            PackCodes = ["HEALTHCARE_ESSENTIALS"]
        });

        var morning = svc.ListOrganisationTemplates(10).First(t => t.TemplateCode == "WT_MORNING_SHIFT");
        svc.MarkTemplateOperationallyReferenced(10, morning.LocalTemplateId, assignedEmployeeCount: 14);

        var rollback = await svc.RollbackProvisioningJobAsync(100, 10, job.JobId);
        Assert.True(rollback.RemovedUnusedCount > 0);
        Assert.Equal(1, rollback.PreservedReferencedCount);
        Assert.Contains(svc.ListOrganisationTemplates(10), t => t.LocalTemplateId == morning.LocalTemplateId);
    }

    [Fact]
    public void ThreeWayComparison_PreservesLocalCustomisations_AndSupportsSelectiveUpgrade()
    {
        var (svc, _, _) = CreateFixture();

        // Org 10 imports Morning Shift v1 (07:00-15:00, Break 30m, Grace 5m) and customises to 07:30-15:30, Break 45m
        var local = svc.ImportGlobalTemplate(100, 10, "WT_MORNING_SHIFT");
        svc.CustomiseOrganisationTemplate(100, 10, local.LocalTemplateId, "Hospital A Morning Shift", new Dictionary<string, string>
        {
            ["StartTime"] = "07:30",
            ["EndTime"] = "15:30",
            ["BreakDuration"] = "45 minutes",
            ["GracePeriod"] = "5 minutes"
        });

        // Platform publishes Global v2 (07:00-15:00, Break 60m, Grace 10m)
        var draftV2 = svc.CreateNewGlobalTemplateDraftVersion(1, local.GlobalTemplateId!.Value, new Dictionary<string, string>
        {
            ["StartTime"] = "07:00",
            ["EndTime"] = "15:00",
            ["BreakDuration"] = "60 minutes",
            ["GracePeriod"] = "10 minutes"
        }, "Updated grace period and break guidance");
        svc.PublishGlobalTemplateVersion(1, local.GlobalTemplateId.Value, draftV2.VersionNumber);

        // Local settings MUST NOT be silently overwritten!
        var refreshed = svc.ListOrganisationTemplates(10).First(t => t.LocalTemplateId == local.LocalTemplateId);
        Assert.Equal("07:30", refreshed.CurrentLocalSettings["StartTime"]);
        Assert.Equal(CustomisationStatus.UpdateAvailable, refreshed.CustomisationStatus);

        // Immutable published version cannot be re-published
        Assert.Throws<InvalidOperationException>(() => svc.PublishGlobalTemplateVersion(1, local.GlobalTemplateId.Value, 2));

        // 3-way compare + selectively adopt ONLY GracePeriod
        var diff = svc.CompareTemplateWithLatestGlobal(10, local.LocalTemplateId);
        Assert.True(diff.Fields.First(f => f.SettingKey == "StartTime").IsLocallyCustomised);
        Assert.False(diff.Fields.First(f => f.SettingKey == "GracePeriod").IsLocallyCustomised);

        var upgraded = svc.ApplySelectiveUpgrade(100, 10, local.LocalTemplateId, ["GracePeriod"]);
        Assert.Equal("07:30", upgraded.CurrentLocalSettings["StartTime"]);
        Assert.Equal("45 minutes", upgraded.CurrentLocalSettings["BreakDuration"]);
        Assert.Equal("10 minutes", upgraded.CurrentLocalSettings["GracePeriod"]);
    }

    [Fact]
    public void DefaultAssignmentPolicies_RespectIndividualOverride_AndDetectConflicts()
    {
        var (svc, _, _) = CreateFixture();

        svc.SaveAssignmentPolicy(100, 10, new DefaultAssignmentPolicyDto
        {
            PolicyName = "Emergency Nursing Policy",
            RotationTemplateCode = "ROT_NURSING_8DAY",
            ArrangementLabel = "Emergency Nursing Rotation",
            AssignmentMode = AssignmentMode.DraftRoster,
            Priority = 100,
            Conditions = [new() { Field = "Department", Value = "Emergency" }, new() { Field = "JobFamily", Value = "Nursing" }]
        });

        var sim = svc.SimulateAssignmentPolicies(10,
        [
            new() { EmployeeId = 1, EmployeeName = "Nurse A", Department = "Emergency", JobFamily = "Nursing" },
            new() { EmployeeId = 2, EmployeeName = "Nurse B", Department = "Emergency", JobFamily = "Nursing", HasApprovedIndividualArrangement = true, ExistingArrangement = "Medical Accommodation" }
        ]);

        Assert.Equal("Emergency Nursing Rotation", sim[0].RecommendedArrangement);
        Assert.Equal(AssignmentMode.DraftRoster, sim[0].RecommendedMode);
        Assert.True(sim[1].PreservedIndividualOverride);
        Assert.Equal("Medical Accommodation", sim[1].RecommendedArrangement);

        // Add conflicting equally-ranked policy -> must flag HasConflict instead of arbitrary pick
        svc.SaveAssignmentPolicy(100, 10, new DefaultAssignmentPolicyDto
        {
            PolicyName = "Competing Emergency Nursing Policy",
            WorkTemplateCode = "WT_LONG_DAY",
            ArrangementLabel = "12h Long Day",
            AssignmentMode = AssignmentMode.DraftRoster,
            Priority = 100,
            Conditions = [new() { Field = "Department", Value = "Emergency" }, new() { Field = "JobFamily", Value = "Nursing" }]
        });

        var conflictSim = svc.SimulateAssignmentPolicies(10, [new() { EmployeeId = 1, EmployeeName = "Nurse A", Department = "Emergency", JobFamily = "Nursing" }]);
        Assert.True(conflictSim[0].HasConflict);
    }

    [Fact]
    public async Task Security_TenantIsolation_PlatformProtection_UnlicensedSkipping_AndRoleSafety()
    {
        var (svc, _, _) = CreateFixture();

        // Org Admin cannot create global templates
        Assert.Throws<UnauthorizedAccessException>(() => svc.CreateGlobalTemplate(100, new GlobalTemplateDto { TemplateCode = "ROGUE", TemplateName = "Rogue", Category = TemplateCategory.WorkTemplate }, new()));

        // Unsafe SQL/script payload blocked
        Assert.Throws<InvalidOperationException>(() => svc.CreateGlobalTemplate(1, new GlobalTemplateDto { TemplateCode = "XSS", TemplateName = "XSS", Category = TemplateCategory.WorkTemplate }, new() { ["Note"] = "<script>alert(1)</script>" }));

        // Org 20 (Resort B) does NOT have FeatureKeys.PayrollProcessing -> PAY_SHIFT_ALLOWANCE must be skipped
        var jobB = await svc.ExecuteProvisioningAsync(new ProvisioningContext { OrganisationId = 20, ActorUserId = 200, PackCodes = ["HOSPITALITY_OPERATIONS"] });
        var payItem = jobB.Items.First(i => i.TemplateCode == "PAY_SHIFT_ALLOWANCE");
        Assert.Equal(ProvisioningItemStatus.Skipped, payItem.Status);

        // Tenant isolation: Org 10 admin cannot customise Org 20's local template
        var orgBTemplate = svc.ListOrganisationTemplates(20).First();
        Assert.Throws<UnauthorizedAccessException>(() => svc.CustomiseOrganisationTemplate(100, 10, orgBTemplate.LocalTemplateId, "Hijacked", new()));

        // Role template handler blocks platform.* permissions
        var evilRole = svc.CreateGlobalTemplate(1, new GlobalTemplateDto { TemplateCode = "ROLE_EVIL", TemplateName = "Evil Role", Category = TemplateCategory.RoleTemplate }, new() { ["Permissions"] = "employees.view,platform.organisations.manage" });
        svc.PublishGlobalTemplateVersion(1, evilRole.GlobalTemplateId, 1);

        var evilJob = await svc.ExecuteProvisioningAsync(new ProvisioningContext { OrganisationId = 10, ActorUserId = 100, SelectedTemplateCodes = ["ROLE_EVIL"] });
        Assert.Equal(ProvisioningItemStatus.Failed, evilJob.Items[0].Status);
    }
}
