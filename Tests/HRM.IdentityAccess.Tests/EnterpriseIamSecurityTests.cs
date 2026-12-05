using HRM.Core.Constants;
using HRM.IdentityAccess.Authorization;
using HRM.IdentityAccess.Contracts;
using HRM.IdentityAccess.Delegation;
using Xunit;

namespace HRM.IdentityAccess.Tests;

public sealed class EnterpriseIamSecurityTests
{
    private static (IamDataStore Store, EnterprisePermissionEvaluator Evaluator, IamAdministrationService Admin) CreateFixture()
    {
        var store = new IamDataStore();
        var evaluator = new EnterprisePermissionEvaluator(store);
        var admin = new IamAdministrationService(store, evaluator);

        // Platform Super Admin (#1)
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 1, Email = "super@peopleaxis.com", DisplayName = "Platform Super", IsPlatformSuperAdmin = true, MfaEnrolled = true });

        // Provision Org 10 (Org A) & Org 20 (Org B)
        admin.UpsertOrganisationConfig(1, new OrganisationIamConfigDto
        {
            OrganisationId = 10,
            OrganisationName = "Org A Resort",
            AdministrationMode = AdministrationMode.Delegated,
            SubscriptionActive = true,
            EnabledEntitlements = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { FeatureKeys.CoreEmployees, FeatureKeys.TimeAttendance, FeatureKeys.LeaveManagement, FeatureKeys.PayrollProcessing }
        });
        admin.UpsertOrganisationConfig(1, new OrganisationIamConfigDto
        {
            OrganisationId = 20,
            OrganisationName = "Org B Corporate",
            AdministrationMode = AdministrationMode.Delegated,
            SubscriptionActive = true,
            EnabledEntitlements = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { FeatureKeys.CoreEmployees, FeatureKeys.TimeAttendance }
        });

        admin.ProvisionDefaultRolesFromTemplates(1, 10);
        admin.ProvisionDefaultRolesFromTemplates(1, 20);

        // Org A Owner (#100) & Org B Owner (#200)
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 100, Email = "ownerA@orga.com", DisplayName = "Owner A", MfaEnrolled = true });
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 200, Email = "ownerB@orgb.com", DisplayName = "Owner B", MfaEnrolled = true });

        admin.CreateOrUpdateMembership(1, new OrganisationMembershipDto { UserId = 100, OrganisationId = 10, UserDisplayName = "Owner A", UserEmail = "ownerA@orga.com", IsOrganisationOwner = true, AdminPortalEnabled = true });
        admin.CreateOrUpdateMembership(1, new OrganisationMembershipDto { UserId = 200, OrganisationId = 20, UserDisplayName = "Owner B", UserEmail = "ownerB@orgb.com", IsOrganisationOwner = true, AdminPortalEnabled = true });

        return (store, evaluator, admin);
    }

    [Fact]
    public void OrgA_Admin_CannotViewOrModify_OrgB_Users_OrAssign_OrgB_Roles()
    {
        var (_, _, admin) = CreateFixture();
        var orgBMembers = admin.ListOrganisationMemberships(200, 20);
        var orgBRole = admin.ListRoles(20).First(r => r.RoleCode == "HR_OFFICER");

        Assert.Throws<UnauthorizedAccessException>(() => admin.ListOrganisationMemberships(100, 20));
        Assert.Throws<UnauthorizedAccessException>(() => admin.ChangeMembershipStatus(100, 20, orgBMembers[0].MembershipId, MembershipStatus.Suspended, "Cross-tenant attack"));

        var empA = admin.CreateOrUpdateMembership(100, new OrganisationMembershipDto { UserId = 101, OrganisationId = 10, UserDisplayName = "Emp A", UserEmail = "empa@orga.com" });
        Assert.Throws<UnauthorizedAccessException>(() => admin.AssignRoleToMembership(100, 10, empA.MembershipId, orgBRole.RoleId, []));
    }

    [Fact]
    public void OrgAdmin_CannotGrant_PlatformPermissions_OrModify_ProtectedRoles()
    {
        var (_, _, admin) = CreateFixture();
        Assert.Throws<UnauthorizedAccessException>(() => admin.CreateCustomRole(100, 10, new IamRoleDto
        {
            RoleCode = "SNEAKY_SUPER",
            RoleName = "Sneaky Super",
            PermissionCodes = ["platform.organisations.manage"]
        }));

        var protectedOrgAdminRole = admin.ListRoles(10).First(r => r.IsProtected);
        Assert.Throws<UnauthorizedAccessException>(() => admin.UpdateCustomRole(100, 10, protectedOrgAdminRole));
    }

    [Fact]
    public void Admin_CannotSelfElevate_OrIndirectlyEscalate_ViaRoleModification()
    {
        var (_, _, admin) = CreateFixture();
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 105, Email = "hr@orga.com", DisplayName = "HR Delegated", MfaEnrolled = true });
        var hrMem = admin.CreateOrUpdateMembership(100, new OrganisationMembershipDto { UserId = 105, OrganisationId = 10, UserDisplayName = "HR Delegated", UserEmail = "hr@orga.com", AdminPortalEnabled = true });

        var hrRole = admin.CreateCustomRole(100, 10, new IamRoleDto { RoleCode = "HR_DELEGATED", RoleName = "HR Delegated", PermissionCodes = ["users.view", "users.assign_roles", "roles.view", "roles.update", "employees.view"] });
        admin.AssignRoleToMembership(100, 10, hrMem.MembershipId, hrRole.RoleId, [new DataAccessScopeDto { OrganisationId = 10, ScopeType = DataAccessScopeType.Organisation }]);

        var payrollRole = admin.ListRoles(10).First(r => r.RoleCode == "PAYROLL_ADMIN");

        // Cannot assign payroll role to self
        Assert.Throws<UnauthorizedAccessException>(() => admin.AssignRoleToMembership(105, 10, hrMem.MembershipId, payrollRole.RoleId, []));

        // Indirect privilege escalation: cannot edit own role to add payroll.approve
        Assert.Throws<UnauthorizedAccessException>(() => admin.UpdateCustomRole(105, 10, new IamRoleDto
        {
            RoleId = hrRole.RoleId,
            RoleName = hrRole.RoleName,
            PermissionCodes = ["users.view", "roles.update", "payroll.approve"]
        }));
    }

    [Fact]
    public async Task DepartmentScope_Isolated_And_NeverCombinedWithBroaderUnrelatedRoleScope()
    {
        var (_, evaluator, admin) = CreateFixture();
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 110, Email = "deptmgr@orga.com", DisplayName = "Dept 10 Mgr", MfaEnrolled = true });
        var mem = admin.CreateOrUpdateMembership(100, new OrganisationMembershipDto { UserId = 110, OrganisationId = 10, UserDisplayName = "Dept 10 Mgr", UserEmail = "deptmgr@orga.com" });

        // Role 1: attendance.approve scoped ONLY to Department 500
        var deptRole = admin.CreateCustomRole(100, 10, new IamRoleDto { RoleCode = "DEPT_ATT_APPROVER", RoleName = "Dept Att Approver", PermissionCodes = ["attendance.view", "attendance.approve"] });
        admin.AssignRoleToMembership(100, 10, mem.MembershipId, deptRole.RoleId, [new DataAccessScopeDto { OrganisationId = 10, ScopeType = DataAccessScopeType.Department, TargetEntityId = 500, TargetLabel = "IT Dept" }]);

        // Role 2: employees.view scoped to ENTIRE Organisation
        var directoryRole = admin.CreateCustomRole(100, 10, new IamRoleDto { RoleCode = "ORG_DIRECTORY", RoleName = "Org Directory", PermissionCodes = ["employees.view"] });
        admin.AssignRoleToMembership(100, 10, mem.MembershipId, directoryRole.RoleId, [new DataAccessScopeDto { OrganisationId = 10, ScopeType = DataAccessScopeType.Organisation, TargetLabel = "Entire Org" }]);

        // Allowed: attendance.approve on Dept 500
        Assert.True(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 110, OrganisationId = 10, PermissionCode = "attendance.approve", RequiredScopeType = DataAccessScopeType.Department, TargetEntityId = 500, MfaVerified = true }));

        // DENIED: attendance.approve on Dept 999 (must NOT inherit Organisation scope from directoryRole!)
        Assert.False(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 110, OrganisationId = 10, PermissionCode = "attendance.approve", RequiredScopeType = DataAccessScopeType.Department, TargetEntityId = 999, MfaVerified = true }));

        // Allowed: employees.view on Dept 999 (covered by directoryRole's Organisation scope)
        Assert.True(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 110, OrganisationId = 10, PermissionCode = "employees.view", RequiredScopeType = DataAccessScopeType.Department, TargetEntityId = 999, MfaVerified = true }));
    }

    [Fact]
    public async Task PayrollOfficer_CannotApprovePayroll_And_SeparationOfDuties_Enforced()
    {
        var (_, evaluator, admin) = CreateFixture();
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 112, Email = "pay@orga.com", DisplayName = "Payroll Officer", MfaEnrolled = true });
        var mem = admin.CreateOrUpdateMembership(100, new OrganisationMembershipDto { UserId = 112, OrganisationId = 10, UserDisplayName = "Payroll Officer", UserEmail = "pay@orga.com" });

        var officerRole = admin.ListRoles(10).First(r => r.RoleCode == "PAYROLL_OFFICER");
        var approverRole = admin.ListRoles(10).First(r => r.RoleCode == "PAYROLL_ADMIN");

        admin.AssignRoleToMembership(100, 10, mem.MembershipId, officerRole.RoleId, [new DataAccessScopeDto { OrganisationId = 10, ScopeType = DataAccessScopeType.Organisation }]);

        Assert.True(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 112, OrganisationId = 10, PermissionCode = "payroll.process", MfaVerified = true }));
        Assert.False(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 112, OrganisationId = 10, PermissionCode = "payroll.approve", MfaVerified = true }));

        // Mandatory SoD blocks assigning payroll.approve to same user holding payroll.process
        Assert.Throws<InvalidOperationException>(() => admin.AssignRoleToMembership(100, 10, mem.MembershipId, approverRole.RoleId, [new DataAccessScopeDto { OrganisationId = 10, ScopeType = DataAccessScopeType.Organisation }]));
    }

    [Fact]
    public async Task UnlicensedModule_RemainsDenied_EvenWhenRoleGrantsPermission()
    {
        var (_, evaluator, admin) = CreateFixture();
        // Org 20 does NOT have FeatureKeys.PayrollProcessing in EnabledEntitlements
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 201, Email = "pay@orgb.com", DisplayName = "Pay B", MfaEnrolled = true });
        var mem = admin.CreateOrUpdateMembership(200, new OrganisationMembershipDto { UserId = 201, OrganisationId = 20, UserDisplayName = "Pay B", UserEmail = "pay@orgb.com" });
        var officerRole = admin.ListRoles(20).First(r => r.RoleCode == "PAYROLL_OFFICER");
        admin.AssignRoleToMembership(200, 20, mem.MembershipId, officerRole.RoleId, [new DataAccessScopeDto { OrganisationId = 20, ScopeType = DataAccessScopeType.Organisation }]);

        Assert.False(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 201, OrganisationId = 20, PermissionCode = "payroll.view", MfaVerified = true }));
    }

    [Fact]
    public async Task SuspendingOneOrgMembership_RevokesOnlyThatOrg_AndPreservesOtherOrgMembership()
    {
        var (_, evaluator, admin) = CreateFixture();
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 300, Email = "multi@peopleaxis.com", DisplayName = "Multi-Org User", MfaEnrolled = true });

        var memA = admin.CreateOrUpdateMembership(100, new OrganisationMembershipDto { UserId = 300, OrganisationId = 10, UserDisplayName = "Multi-Org User", UserEmail = "multi@peopleaxis.com" });
        var memB = admin.CreateOrUpdateMembership(200, new OrganisationMembershipDto { UserId = 300, OrganisationId = 20, UserDisplayName = "Multi-Org User", UserEmail = "multi@peopleaxis.com" });

        var empA = admin.ListRoles(10).First(r => r.RoleCode == "EMPLOYEE");
        var empB = admin.ListRoles(20).First(r => r.RoleCode == "EMPLOYEE");
        admin.AssignRoleToMembership(100, 10, memA.MembershipId, empA.RoleId, [new DataAccessScopeDto { OrganisationId = 10, ScopeType = DataAccessScopeType.Organisation }]);
        admin.AssignRoleToMembership(200, 20, memB.MembershipId, empB.RoleId, [new DataAccessScopeDto { OrganisationId = 20, ScopeType = DataAccessScopeType.Organisation }]);

        // Suspend Org A membership only
        admin.ChangeMembershipStatus(100, 10, memA.MembershipId, MembershipStatus.Suspended, "Left Org A");

        Assert.False(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 300, OrganisationId = 10, PermissionCode = "employees.view", MfaVerified = true }));
        Assert.True(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 300, OrganisationId = 20, PermissionCode = "employees.view", MfaVerified = true }));
    }

    [Fact]
    public async Task RevokedPermissions_ImmediatelyInvalidateExistingSession()
    {
        var (_, evaluator, admin) = CreateFixture();
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 120, Email = "sess@orga.com", DisplayName = "Session User", MfaEnrolled = true });
        var mem = admin.CreateOrUpdateMembership(100, new OrganisationMembershipDto { UserId = 120, OrganisationId = 10, UserDisplayName = "Session User", UserEmail = "sess@orga.com" });
        var role = admin.ListRoles(10).First(r => r.RoleCode == "HR_OFFICER");
        var assignment = admin.AssignRoleToMembership(100, 10, mem.MembershipId, role.RoleId, [new DataAccessScopeDto { OrganisationId = 10, ScopeType = DataAccessScopeType.Organisation }]);

        var session = admin.CreateSession(120, 10, "local", mfaVerified: true);
        Assert.True(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 120, OrganisationId = 10, PermissionCode = "employees.update", SessionId = session.SessionId, MfaVerified = true }));

        // Revoke role -> bumps PermissionVersion -> existing session immediately rejected
        admin.RevokeRoleFromMembership(100, 10, assignment.MembershipRoleId, "Role removed");
        Assert.False(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 120, OrganisationId = 10, PermissionCode = "employees.update", SessionId = session.SessionId, MfaVerified = true }));
        Assert.False(admin.ValidateSession(session.SessionId, 120, 10));
    }

    [Fact]
    public async Task TemporaryAccess_AutomaticallyExpires_And_InvitationsAreSingleUseAndExpire()
    {
        var (_, evaluator, admin) = CreateFixture();
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 130, Email = "temp@orga.com", DisplayName = "Temp User", MfaEnrolled = true });
        var mem = admin.CreateOrUpdateMembership(100, new OrganisationMembershipDto { UserId = 130, OrganisationId = 10, UserDisplayName = "Temp User", UserEmail = "temp@orga.com" });

        var now = DateTime.UtcNow;
        admin.GrantTemporaryAccess(100, 10, new TemporaryAccessGrantDto
        {
            TargetMembershipId = mem.MembershipId,
            RequestedByUserId = 130,
            Reason = "Quarter-end audit export",
            PermissionCodes = ["audit.view"],
            Scopes = [new DataAccessScopeDto { OrganisationId = 10, ScopeType = DataAccessScopeType.Organisation }],
            StartsAtUtc = now.AddMinutes(-5),
            ExpiresAtUtc = now.AddMinutes(30),
            RequiresMfa = true
        });

        Assert.True(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 130, OrganisationId = 10, PermissionCode = "audit.view", MfaVerified = true, EvaluationTimeUtc = now }));
        Assert.False(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 130, OrganisationId = 10, PermissionCode = "audit.view", MfaVerified = true, EvaluationTimeUtc = now.AddHours(1) }));

        // Single-use invitation
        var empRole = admin.ListRoles(10).First(r => r.RoleCode == "EMPLOYEE");
        var invite = admin.CreateInvitation(100, 10, "newbie@orga.com", "Newbie", MembershipType.Employee, [empRole.RoleId], []);
        Assert.NotEqual(invite.OneTimeRawToken, invite.Invitation.TokenHash);

        var redeemed = admin.RedeemInvitation(invite.OneTimeRawToken, 131, "newbie@orga.com");
        Assert.Equal(10, redeemed.OrganisationId);

        // Replay must fail
        Assert.Throws<InvalidOperationException>(() => admin.RedeemInvitation(invite.OneTimeRawToken, 131, "newbie@orga.com"));
    }

    [Fact]
    public void LastOrganisationOwner_Protected_UntilOwnershipTransfer()
    {
        var (_, _, admin) = CreateFixture();
        var ownerMem = admin.ListOrganisationMemberships(100, 10).First(m => m.IsOrganisationOwner);

        // Cannot suspend the last active owner
        Assert.Throws<InvalidOperationException>(() => admin.ChangeMembershipStatus(100, 10, ownerMem.MembershipId, MembershipStatus.Suspended, "Accidental removal"));

        // Transfer ownership to second member, then suspension succeeds
        var successor = admin.CreateOrUpdateMembership(100, new OrganisationMembershipDto { UserId = 140, OrganisationId = 10, UserDisplayName = "New Owner", UserEmail = "newowner@orga.com" });
        admin.TransferOrganisationOwnership(100, 10, ownerMem.MembershipId, successor.MembershipId, "BOARD-RES-2026-01");

        var suspended = admin.ChangeMembershipStatus(140, 10, ownerMem.MembershipId, MembershipStatus.Suspended, "Post-handover offboarding");
        Assert.Equal(MembershipStatus.Suspended, suspended.Status);
    }

    [Fact]
    public async Task ControlledSupportAccess_RequiresOwnerApproval_IsReadOnlyDefault_And_DemoIsolated()
    {
        var (_, evaluator, admin) = CreateFixture();

        // Platform SuperAdmin has NO automatic operational access to Org 10 employees
        Assert.False(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 1, OrganisationId = 10, PermissionCode = "employees.view", MfaVerified = true }));

        var req = admin.RequestSupportAccess(1, 10, "SUP-2026-8841", "Troubleshoot attendance sync", ["employees.view", "employees.update"], [new DataAccessScopeDto { OrganisationId = 10, ScopeType = DataAccessScopeType.Organisation }], durationHours: 2);
        Assert.Equal(SupportAccessStatus.PendingOwnerApproval, req.Status);

        // Still denied before Org Owner approves
        Assert.False(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 1, OrganisationId = 10, PermissionCode = "employees.view", MfaVerified = true }));

        // Org Owner approves -> read-only view allowed, write update still blocked by ReadOnlyDefault
        admin.ApproveSupportAccess(100, 10, req.RequestId, true);
        Assert.True(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 1, OrganisationId = 10, PermissionCode = "employees.view", MfaVerified = true }));
        Assert.False(await evaluator.HasPermissionAsync(new PermissionEvaluationContext { UserId = 1, OrganisationId = 10, PermissionCode = "employees.update", MfaVerified = true }));

        // Demo isolation: demo user can NEVER access production Org 10
        admin.ProvisionDemoOrganisation(1, 9001, "Demo Sandbox");
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 900, Email = "demo@sandbox.com", DisplayName = "Demo Admin", IsDemoAccount = true, MfaEnrolled = true });
        Assert.Throws<UnauthorizedAccessException>(() => admin.CreateOrUpdateMembership(1, new OrganisationMembershipDto { UserId = 900, OrganisationId = 10, UserDisplayName = "Demo Admin", UserEmail = "demo@sandbox.com" }));
    }

    [Fact]
    public void MakerChecker_BlocksSelfApproval_And_OrgSwitch_EnforcesMfaStepUp()
    {
        var (_, _, admin) = CreateFixture();
        var req = admin.SubmitAccessRequest(100, 10, 1000, "OwnershipTransfer", "{}", "Need transfer");
        Assert.Throws<UnauthorizedAccessException>(() => admin.DecideAccessRequest(100, 10, req.AccessRequestId, true, "Self approve"));

        // Enforce MFA on Org 20 and verify SwitchOrganisation requires MFA_STEP_UP when unverified
        admin.SaveAuthPolicy(200, 20, new IamAuthPolicyDto { OrganisationId = 20, RequireMfaForAll = true, MinPasswordLength = 12, MaxFailedLogins = 5, SessionDurationMinutes = 480 });
        var switchBlocked = admin.SwitchOrganisation(200, 20, "local", mfaVerified: false);
        Assert.False(switchBlocked.Succeeded);
        Assert.True(switchBlocked.RequiresAdditionalAuth);
        Assert.Equal("MFA_STEP_UP", switchBlocked.RequiredAuthAction);
    }

    [Fact]
    public void ServiceAccount_NonInteractive_And_ExternalTransfer_DoesNotLeakPermissions()
    {
        var (_, _, admin) = CreateFixture();
        var svc = admin.CreateServiceAccount(100, 10, "AttendanceEdgeAgent-OrgA", "Biometric punch sync", ["attendance.adjust"]);
        Assert.False(svc.Account.AllowInteractiveLogin);
        Assert.NotEqual(svc.OneTimeRawSecret, svc.Account.SecretHash);

        // External transfer from Org 10 to Org 20 revokes Org 10 membership and carries ZERO Org 10 roles
        admin.UpsertGlobalUser(new GlobalUserIdentityDto { UserId = 400, Email = "transfer@orga.com", DisplayName = "Transfer Emp", MfaEnrolled = true });
        var srcMem = admin.OnboardEmployeeIdentity(100, 10, 400, 4001, "transfer@orga.com", "Transfer Emp", departmentId: 10);
        var dstMem = admin.ProcessExternalTransfer(1, 10, 20, 400, "Inter-company transfer");

        Assert.Equal(MembershipStatus.Revoked, admin.ListUserMemberships(400).First(m => m.MembershipId == srcMem.MembershipId).Status);
        Assert.Equal(MembershipStatus.Active, dstMem.Status);
        Assert.Empty(admin.ListMembershipRoleAssignments(20, dstMem.MembershipId));

        // Legacy migration report flags ambiguous records safely
        var report = admin.GenerateLegacyMigrationReport(120, 2, 10, 108, ["User #44 has conflicting org mappings"]);
        Assert.False(report.SafeToApply);
        Assert.Equal(1, report.AmbiguousMappingsFlagged);
    }
}
