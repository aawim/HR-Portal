using HRM.Core.Constants;
using HRM.IdentityAccess.Contracts;

namespace HRM.IdentityAccess.Permissions;

public static class MasterPermissionCatalogue
{
    public static IReadOnlyList<IamPermissionDto> All { get; } = BuildCatalogue();

    public static IReadOnlyDictionary<string, IamPermissionDto> ByCode { get; } =
        All.ToDictionary(p => p.PermissionCode, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<RoleTemplateDto> DefaultTemplates { get; } = BuildTemplates();

    public static IReadOnlyList<SeparationOfDutyRuleDto> MandatoryPlatformSodRules { get; } =
    [
        new SeparationOfDutyRuleDto
        {
            RuleId = 1,
            OrganisationId = null,
            RuleName = "Payroll Processor vs Final Approver",
            ConflictingPermissionA = "payroll.process",
            ConflictingPermissionB = "payroll.approve",
            IsMandatoryPlatformRule = true,
            IsActive = true
        },
        new SeparationOfDutyRuleDto
        {
            RuleId = 2,
            OrganisationId = null,
            RuleName = "Security Auditor vs Audit Policy Administrator",
            ConflictingPermissionA = "audit.view",
            ConflictingPermissionB = "security.manage",
            IsMandatoryPlatformRule = false,
            IsActive = true
        }
    ];

    private static List<IamPermissionDto> BuildCatalogue()
    {
        var orgScopes = new List<DataAccessScopeType>
        {
            DataAccessScopeType.Organisation, DataAccessScopeType.Subsidiary, DataAccessScopeType.Division,
            DataAccessScopeType.Region, DataAccessScopeType.Branch, DataAccessScopeType.Department,
            DataAccessScopeType.Section, DataAccessScopeType.Team, DataAccessScopeType.Project, DataAccessScopeType.OwnRecords
        };

        return
        [
            // Platform-protected permissions (NEVER delegatable to Organisation Admins)
            new() { PermissionCode = "platform.organisations.manage", PermissionName = "Manage Platform Organisations", ModuleCode = "Platform", ResourceCode = "Organisations", ActionCode = "Manage", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.Critical, IsSystemPermission = true, IsDelegatable = false, RequiresMfa = true },
            new() { PermissionCode = "platform.subscriptions.manage", PermissionName = "Manage Platform Subscriptions", ModuleCode = "Platform", ResourceCode = "Subscriptions", ActionCode = "Manage", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.Critical, IsSystemPermission = true, IsDelegatable = false, RequiresMfa = true },
            new() { PermissionCode = "platform.admin_mode.manage", PermissionName = "Change Organisation Administration Mode", ModuleCode = "Platform", ResourceCode = "AdministrationMode", ActionCode = "Manage", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.Critical, IsSystemPermission = true, IsDelegatable = false, RequiresMfa = true },
            new() { PermissionCode = "platform.support.request", PermissionName = "Request Controlled Support Access", ModuleCode = "Platform", ResourceCode = "SupportAccess", ActionCode = "Request", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.High, IsSystemPermission = true, IsDelegatable = false, RequiresMfa = true },
            new() { PermissionCode = "platform.audit.view", PermissionName = "View Platform Audit Logs", ModuleCode = "Platform", ResourceCode = "Audit", ActionCode = "View", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.High, IsSystemPermission = true, IsDelegatable = false, RequiresMfa = true },

            // User Management (Core platform capability - no paid add-on required)
            new() { PermissionCode = "users.view", PermissionName = "View Organisation Users", ModuleCode = "User Management", ResourceCode = "Users", ActionCode = "View", RiskLevel = PermissionRiskLevel.Low, ApplicableScopes = orgScopes },
            new() { PermissionCode = "users.create", PermissionName = "Create Organisation Users", ModuleCode = "User Management", ResourceCode = "Users", ActionCode = "Create", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["users.view"], ApplicableScopes = orgScopes },
            new() { PermissionCode = "users.invite", PermissionName = "Invite Organisation Users", ModuleCode = "User Management", ResourceCode = "Users", ActionCode = "Invite", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["users.view"], ApplicableScopes = orgScopes },
            new() { PermissionCode = "users.update", PermissionName = "Update Organisation Users", ModuleCode = "User Management", ResourceCode = "Users", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["users.view"], ApplicableScopes = orgScopes },
            new() { PermissionCode = "users.activate", PermissionName = "Activate User Memberships", ModuleCode = "User Management", ResourceCode = "Users", ActionCode = "Activate", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["users.view"], ApplicableScopes = orgScopes },
            new() { PermissionCode = "users.deactivate", PermissionName = "Suspend or Revoke Memberships", ModuleCode = "User Management", ResourceCode = "Users", ActionCode = "Delete", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["users.view"], ApplicableScopes = orgScopes },
            new() { PermissionCode = "users.assign_roles", PermissionName = "Assign Roles to Memberships", ModuleCode = "User Management", ResourceCode = "Users", ActionCode = "AssignRoles", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["users.view", "roles.view"], RequiresMfa = true, ApplicableScopes = orgScopes },
            new() { PermissionCode = "users.revoke_roles", PermissionName = "Revoke Roles from Memberships", ModuleCode = "User Management", ResourceCode = "Users", ActionCode = "RevokeRoles", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["users.view", "roles.view"], ApplicableScopes = orgScopes },
            new() { PermissionCode = "users.manage_sessions", PermissionName = "View and Revoke Active Sessions", ModuleCode = "User Management", ResourceCode = "Sessions", ActionCode = "Manage", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["users.view"], ApplicableScopes = orgScopes },

            // Roles & Permissions
            new() { PermissionCode = "roles.view", PermissionName = "View Organisation Roles", ModuleCode = "Roles & Permissions", ResourceCode = "Roles", ActionCode = "View", RiskLevel = PermissionRiskLevel.Low },
            new() { PermissionCode = "roles.create", PermissionName = "Create Custom Roles", ModuleCode = "Roles & Permissions", ResourceCode = "Roles", ActionCode = "Create", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["roles.view"], RequiresMfa = true },
            new() { PermissionCode = "roles.update", PermissionName = "Modify Custom Roles", ModuleCode = "Roles & Permissions", ResourceCode = "Roles", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["roles.view"], RequiresMfa = true },
            new() { PermissionCode = "roles.clone", PermissionName = "Clone Roles", ModuleCode = "Roles & Permissions", ResourceCode = "Roles", ActionCode = "Clone", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["roles.view"] },
            new() { PermissionCode = "roles.deactivate", PermissionName = "Deactivate Roles", ModuleCode = "Roles & Permissions", ResourceCode = "Roles", ActionCode = "Delete", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["roles.view"] },
            new() { PermissionCode = "roles.assign_permissions", PermissionName = "Assign Permissions to Roles", ModuleCode = "Roles & Permissions", ResourceCode = "Roles", ActionCode = "AssignPermissions", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["roles.view", "permissions.view"], RequiresMfa = true },
            new() { PermissionCode = "permissions.view", PermissionName = "View Permission Catalogue", ModuleCode = "Roles & Permissions", ResourceCode = "Permissions", ActionCode = "View", RiskLevel = PermissionRiskLevel.Low },
            new() { PermissionCode = "permissions.delegate", PermissionName = "Configure Delegated Administration", ModuleCode = "Roles & Permissions", ResourceCode = "Delegation", ActionCode = "Delegate", RiskLevel = PermissionRiskLevel.Critical, DependsOnCodes = ["roles.view", "permissions.view"], RequiresApproval = true, RequiresMfa = true },

            // Employees
            new() { PermissionCode = "employees.view", PermissionName = "View Employees", ModuleCode = "Employees", ResourceCode = "Employees", ActionCode = "View", RiskLevel = PermissionRiskLevel.Low, RequiredFeatureKey = FeatureKeys.CoreEmployees, ApplicableScopes = orgScopes },
            new() { PermissionCode = "employees.create", PermissionName = "Create Employees", ModuleCode = "Employees", ResourceCode = "Employees", ActionCode = "Create", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["employees.view"], RequiredFeatureKey = FeatureKeys.CoreEmployees, ApplicableScopes = orgScopes },
            new() { PermissionCode = "employees.update", PermissionName = "Edit Employees", ModuleCode = "Employees", ResourceCode = "Employees", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["employees.view"], RequiredFeatureKey = FeatureKeys.CoreEmployees, ApplicableScopes = orgScopes },
            new() { PermissionCode = "employees.export", PermissionName = "Export Employee Data", ModuleCode = "Employees", ResourceCode = "Employees", ActionCode = "Export", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["employees.view"], RequiredFeatureKey = FeatureKeys.CoreEmployees, ApplicableScopes = orgScopes },

            // Attendance
            new() { PermissionCode = "attendance.view", PermissionName = "View Attendance", ModuleCode = "Attendance", ResourceCode = "Attendance", ActionCode = "View", RiskLevel = PermissionRiskLevel.Low, RequiredFeatureKey = FeatureKeys.TimeAttendance, ApplicableScopes = orgScopes },
            new() { PermissionCode = "attendance.adjust", PermissionName = "Adjust Attendance Records", ModuleCode = "Attendance", ResourceCode = "Attendance", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["attendance.view"], RequiredFeatureKey = FeatureKeys.TimeAttendance, ApplicableScopes = orgScopes },
            new() { PermissionCode = "attendance.approve", PermissionName = "Approve Attendance & Overtime", ModuleCode = "Attendance", ResourceCode = "Attendance", ActionCode = "Approve", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["attendance.view"], RequiredFeatureKey = FeatureKeys.TimeAttendance, ApplicableScopes = orgScopes },
            new() { PermissionCode = "attendance.export", PermissionName = "Export Attendance Reports", ModuleCode = "Attendance", ResourceCode = "Attendance", ActionCode = "Export", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["attendance.view"], RequiredFeatureKey = FeatureKeys.TimeAttendance, ApplicableScopes = orgScopes },

            // Leave
            new() { PermissionCode = "leave.view", PermissionName = "View Leave Requests", ModuleCode = "Leave", ResourceCode = "Leave", ActionCode = "View", RiskLevel = PermissionRiskLevel.Low, RequiredFeatureKey = FeatureKeys.LeaveManagement, ApplicableScopes = orgScopes },
            new() { PermissionCode = "leave.manage", PermissionName = "Manage Leave Policies & Balances", ModuleCode = "Leave", ResourceCode = "Leave", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["leave.view"], RequiredFeatureKey = FeatureKeys.LeaveManagement, ApplicableScopes = orgScopes },
            new() { PermissionCode = "leave.approve", PermissionName = "Approve Leave Requests", ModuleCode = "Leave", ResourceCode = "Leave", ActionCode = "Approve", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["leave.view"], RequiredFeatureKey = FeatureKeys.LeaveManagement, ApplicableScopes = orgScopes },

            // Payroll (Subscription-gated via FeatureKeys.PayrollProcessing)
            new() { PermissionCode = "payroll.view", PermissionName = "View Payroll", ModuleCode = "Payroll", ResourceCode = "Payroll", ActionCode = "View", RiskLevel = PermissionRiskLevel.High, RequiredFeatureKey = FeatureKeys.PayrollProcessing, ApplicableScopes = orgScopes },
            new() { PermissionCode = "payroll.process", PermissionName = "Process Payroll Runs", ModuleCode = "Payroll", ResourceCode = "Payroll", ActionCode = "Create", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["payroll.view"], RequiredFeatureKey = FeatureKeys.PayrollProcessing, RequiresMfa = true, ApplicableScopes = orgScopes },
            new() { PermissionCode = "payroll.adjust", PermissionName = "Adjust Payroll Items", ModuleCode = "Payroll", ResourceCode = "Payroll", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["payroll.view"], RequiredFeatureKey = FeatureKeys.PayrollProcessing, RequiresMfa = true, ApplicableScopes = orgScopes },
            new() { PermissionCode = "payroll.approve", PermissionName = "Final Approve Payroll Runs", ModuleCode = "Payroll", ResourceCode = "Payroll", ActionCode = "Approve", RiskLevel = PermissionRiskLevel.Critical, DependsOnCodes = ["payroll.view"], RequiredFeatureKey = FeatureKeys.PayrollProcessing, RequiresApproval = true, RequiresMfa = true, ApplicableScopes = orgScopes },
            new() { PermissionCode = "payroll.export", PermissionName = "Export Payroll Bank Files", ModuleCode = "Payroll", ResourceCode = "Payroll", ActionCode = "Export", RiskLevel = PermissionRiskLevel.Critical, DependsOnCodes = ["payroll.view"], RequiredFeatureKey = FeatureKeys.PayrollProcessing, RequiresMfa = true, ApplicableScopes = orgScopes },

            // Recruitment
            new() { PermissionCode = "recruitment.view", PermissionName = "View Recruitment", ModuleCode = "Recruitment", ResourceCode = "Recruitment", ActionCode = "View", RiskLevel = PermissionRiskLevel.Low, RequiredFeatureKey = FeatureKeys.RecruitmentManagement, ApplicableScopes = orgScopes },
            new() { PermissionCode = "recruitment.manage", PermissionName = "Manage Vacancies & Candidates", ModuleCode = "Recruitment", ResourceCode = "Recruitment", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["recruitment.view"], RequiredFeatureKey = FeatureKeys.RecruitmentManagement, ApplicableScopes = orgScopes },
            new() { PermissionCode = "recruitment.approve", PermissionName = "Approve Hiring Offers", ModuleCode = "Recruitment", ResourceCode = "Recruitment", ActionCode = "Approve", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["recruitment.view"], RequiredFeatureKey = FeatureKeys.RecruitmentManagement, ApplicableScopes = orgScopes },

            // Security & Audit (Core platform capability)
            new() { PermissionCode = "security.manage", PermissionName = "Manage Organisation Security & Auth Policies", ModuleCode = "Security & Audit", ResourceCode = "Security", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.Critical, RequiresMfa = true },
            new() { PermissionCode = "security.review", PermissionName = "Conduct Periodic Access Reviews", ModuleCode = "Security & Audit", ResourceCode = "AccessReviews", ActionCode = "Approve", RiskLevel = PermissionRiskLevel.High },
            new() { PermissionCode = "audit.view", PermissionName = "View Organisation Security Audit Logs", ModuleCode = "Security & Audit", ResourceCode = "Audit", ActionCode = "View", RiskLevel = PermissionRiskLevel.Medium },
            new() { PermissionCode = "audit.export", PermissionName = "Export Organisation Audit Logs", ModuleCode = "Security & Audit", ResourceCode = "Audit", ActionCode = "Export", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["audit.view"] },

            // Platform Provisioning & Global Template Library (Platform-protected)
            new() { PermissionCode = "platform.industries.view", PermissionName = "View Industry Catalogue", ModuleCode = "Platform", ResourceCode = "Industries", ActionCode = "View", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.Low, IsSystemPermission = true, IsDelegatable = false },
            new() { PermissionCode = "platform.industries.manage", PermissionName = "Manage Industry Catalogue", ModuleCode = "Platform", ResourceCode = "Industries", ActionCode = "Manage", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.High, IsSystemPermission = true, IsDelegatable = false, RequiresMfa = true },
            new() { PermissionCode = "platform.templates.view", PermissionName = "View Global Template Library", ModuleCode = "Platform", ResourceCode = "Templates", ActionCode = "View", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.Low, IsSystemPermission = true, IsDelegatable = false },
            new() { PermissionCode = "platform.templates.publish", PermissionName = "Publish Global Templates", ModuleCode = "Platform", ResourceCode = "Templates", ActionCode = "Publish", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.Critical, IsSystemPermission = true, IsDelegatable = false, RequiresMfa = true },
            new() { PermissionCode = "platform.packs.publish", PermissionName = "Publish Industry Solution Packs", ModuleCode = "Platform", ResourceCode = "SolutionPacks", ActionCode = "Publish", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.Critical, IsSystemPermission = true, IsDelegatable = false, RequiresMfa = true },
            new() { PermissionCode = "platform.provisioning.execute", PermissionName = "Execute & Monitor Platform Provisioning", ModuleCode = "Platform", ResourceCode = "Provisioning", ActionCode = "Execute", Scope = PermissionScope.Platform, RiskLevel = PermissionRiskLevel.High, IsSystemPermission = true, IsDelegatable = false },

            // Organisation Template Centre & Default Work Arrangement Policies
            new() { PermissionCode = "organisation.templates.view", PermissionName = "View Organisation Templates", ModuleCode = "Template Centre", ResourceCode = "Templates", ActionCode = "View", RiskLevel = PermissionRiskLevel.Low },
            new() { PermissionCode = "organisation.templates.import", PermissionName = "Import Global Templates", ModuleCode = "Template Centre", ResourceCode = "Templates", ActionCode = "Create", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["organisation.templates.view"] },
            new() { PermissionCode = "organisation.templates.customise", PermissionName = "Customise Organisation Templates", ModuleCode = "Template Centre", ResourceCode = "Templates", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.Medium, DependsOnCodes = ["organisation.templates.view"] },
            new() { PermissionCode = "organisation.templates.upgrade", PermissionName = "Upgrade Organisation Templates", ModuleCode = "Template Centre", ResourceCode = "Templates", ActionCode = "Approve", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["organisation.templates.view"] },
            new() { PermissionCode = "organisation.packs.adopt", PermissionName = "Adopt Industry Solution Packs", ModuleCode = "Template Centre", ResourceCode = "SolutionPacks", ActionCode = "Create", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["organisation.templates.view"] },
            new() { PermissionCode = "organisation.provisioning.execute", PermissionName = "Execute Organisation Provisioning", ModuleCode = "Template Centre", ResourceCode = "Provisioning", ActionCode = "Execute", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["organisation.packs.adopt"] },
            new() { PermissionCode = "workplanning.assignment_policies.view", PermissionName = "View Default Assignment Policies", ModuleCode = "Work Planning", ResourceCode = "AssignmentPolicies", ActionCode = "View", RiskLevel = PermissionRiskLevel.Low },
            new() { PermissionCode = "workplanning.assignment_policies.manage", PermissionName = "Create, Simulate & Apply Assignment Policies", ModuleCode = "Work Planning", ResourceCode = "AssignmentPolicies", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.High, DependsOnCodes = ["workplanning.assignment_policies.view"] },

            // Work & Performance Management
            new() { PermissionCode = "workmanagement.access", PermissionName = "Access Work Management", ModuleCode = "Work & Performance", ResourceCode = "WorkManagement", ActionCode = "View", RiskLevel = PermissionRiskLevel.Low },
            new() { PermissionCode = "workplans.manage_own", PermissionName = "Manage Own Work Plan", ModuleCode = "Work & Performance", ResourceCode = "WorkPlans", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.Low },
            new() { PermissionCode = "workplans.approve", PermissionName = "Approve Team Work Plans", ModuleCode = "Work & Performance", ResourceCode = "WorkPlans", ActionCode = "Approve", RiskLevel = PermissionRiskLevel.Medium },
            new() { PermissionCode = "workitems.assign", PermissionName = "Assign Team Work Items", ModuleCode = "Work & Performance", ResourceCode = "WorkItems", ActionCode = "Create", RiskLevel = PermissionRiskLevel.Medium },
            new() { PermissionCode = "workverification.batch_approve", PermissionName = "Verify & Batch-Approve Work Contributions", ModuleCode = "Work & Performance", ResourceCode = "Verification", ActionCode = "Approve", RiskLevel = PermissionRiskLevel.High },
            new() { PermissionCode = "workcapture.rules.manage", PermissionName = "Configure & Simulate Work Capture Rules", ModuleCode = "Work & Performance", ResourceCode = "CaptureRules", ActionCode = "Edit", RiskLevel = PermissionRiskLevel.High },
            new() { PermissionCode = "workevaluation.close", PermissionName = "Close Evaluation Period & Freeze Snapshot", ModuleCode = "Work & Performance", ResourceCode = "Evaluations", ActionCode = "Approve", RiskLevel = PermissionRiskLevel.Critical, RequiresMfa = true },
        ];
    }

    private static List<RoleTemplateDto> BuildTemplates() =>
    [
        new()
        {
            TemplateCode = "ORG_ADMIN",
            TemplateName = "Organisation Administrator",
            Version = 1,
            Description = "Independent organisation-level user, role, delegation, and security administrator.",
            PermissionCodes =
            [
                "users.view", "users.create", "users.invite", "users.update", "users.activate", "users.deactivate",
                "users.assign_roles", "users.revoke_roles", "users.manage_sessions",
                "roles.view", "roles.create", "roles.update", "roles.clone", "roles.deactivate", "roles.assign_permissions",
                "permissions.view", "permissions.delegate",
                "employees.view", "employees.create", "employees.update",
                "attendance.view", "leave.view", "security.manage", "security.review", "audit.view"
            ],
            DefaultScopeType = DataAccessScopeType.Organisation
        },
        new()
        {
            TemplateCode = "HR_ADMIN",
            TemplateName = "HR Administrator",
            Version = 1,
            Description = "Manages workforce records, onboarding, leave, attendance, and recruitment.",
            PermissionCodes =
            [
                "users.view", "users.invite",
                "employees.view", "employees.create", "employees.update", "employees.export",
                "attendance.view", "attendance.adjust", "attendance.approve", "attendance.export",
                "leave.view", "leave.manage", "leave.approve",
                "recruitment.view", "recruitment.manage", "recruitment.approve"
            ],
            DefaultScopeType = DataAccessScopeType.Organisation
        },
        new()
        {
            TemplateCode = "HR_OFFICER",
            TemplateName = "HR Officer",
            Version = 1,
            Description = "Operational HR officer managing employee files, leave, and attendance.",
            PermissionCodes = ["employees.view", "employees.create", "employees.update", "attendance.view", "leave.view", "recruitment.view", "recruitment.manage"],
            DefaultScopeType = DataAccessScopeType.Department
        },
        new()
        {
            TemplateCode = "PAYROLL_ADMIN",
            TemplateName = "Payroll Administrator",
            Version = 1,
            Description = "Final payroll approver and bank file exporter (separated from payroll processing).",
            PermissionCodes = ["payroll.view", "payroll.approve", "payroll.export", "employees.view", "attendance.view"],
            DefaultScopeType = DataAccessScopeType.Organisation
        },
        new()
        {
            TemplateCode = "PAYROLL_OFFICER",
            TemplateName = "Payroll Officer",
            Version = 1,
            Description = "Processes payroll runs and adjustments without final approval authority.",
            PermissionCodes = ["payroll.view", "payroll.process", "payroll.adjust", "employees.view", "attendance.view"],
            DefaultScopeType = DataAccessScopeType.Organisation
        },
        new()
        {
            TemplateCode = "DEPT_MANAGER",
            TemplateName = "Department Manager",
            Version = 1,
            Description = "Department-scoped supervisor approving attendance and leave for assigned unit.",
            PermissionCodes = ["employees.view", "attendance.view", "attendance.approve", "leave.view", "leave.approve"],
            DefaultScopeType = DataAccessScopeType.Department
        },
        new()
        {
            TemplateCode = "ATTENDANCE_OFFICER",
            TemplateName = "Attendance Officer",
            Version = 1,
            Description = "Monitors and adjusts daily attendance logs within assigned scope.",
            PermissionCodes = ["attendance.view", "attendance.adjust", "attendance.export"],
            DefaultScopeType = DataAccessScopeType.Department
        },
        new()
        {
            TemplateCode = "RECRUITMENT_OFFICER",
            TemplateName = "Recruitment Officer",
            Version = 1,
            Description = "Manages job postings, candidate screening, and interview scheduling.",
            PermissionCodes = ["recruitment.view", "recruitment.manage"],
            DefaultScopeType = DataAccessScopeType.Organisation
        },
        new()
        {
            TemplateCode = "SECURITY_ADMIN",
            TemplateName = "Security Administrator",
            Version = 1,
            Description = "Configures MFA, SSO, sessions, access reviews, and delegation policies.",
            PermissionCodes = ["users.view", "users.manage_sessions", "roles.view", "permissions.view", "security.manage", "security.review"],
            DefaultScopeType = DataAccessScopeType.Organisation
        },
        new()
        {
            TemplateCode = "ORG_AUDITOR",
            TemplateName = "Organisation Auditor",
            Version = 1,
            Description = "Read-only compliance auditor with access to audit trails and access reviews.",
            PermissionCodes = ["users.view", "roles.view", "permissions.view", "audit.view", "audit.export", "security.review"],
            DefaultScopeType = DataAccessScopeType.Organisation
        },
        new()
        {
            TemplateCode = "EMPLOYEE",
            TemplateName = "Employee",
            Version = 1,
            Description = "Standard employee self-service access scoped to own records.",
            PermissionCodes = ["employees.view", "attendance.view", "leave.view"],
            DefaultScopeType = DataAccessScopeType.OwnRecords
        }
    ];
}
