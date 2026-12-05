namespace HRM.Core.Constants;

/// <summary>
/// Stable server-enforced feature entitlement keys for PeopleAxis commercial editions.
/// </summary>
public static class FeatureKeys
{
    public const string CoreEmployees = "core.employees";
    public const string TimeAttendance = "time.attendance";
    public const string TimeAdvancedScheduling = "time.advanced-scheduling";
    public const string LeaveManagement = "leave.management";
    public const string PayrollProcessing = "payroll.processing";
    public const string RecruitmentManagement = "recruitment.management";
    public const string TalentPerformance = "talent.performance";
    public const string WorkProjects = "work.projects";
    public const string AssetsManagement = "assets.management";
    public const string ConnectIntranet = "connect.intranet";
    public const string InsightsAdvanced = "insights.advanced";
    public const string AiAssistant = "ai.assistant";
    public const string EnterpriseMultiOrganisation = "enterprise.multi-organisation";
    public const string EnterpriseCustomBranding = "enterprise.custom-branding";
    public const string EnterpriseSso = "enterprise.sso";

    public static readonly IReadOnlyList<string> All =
    [
        CoreEmployees,
        TimeAttendance,
        TimeAdvancedScheduling,
        LeaveManagement,
        PayrollProcessing,
        RecruitmentManagement,
        TalentPerformance,
        WorkProjects,
        AssetsManagement,
        ConnectIntranet,
        InsightsAdvanced,
        AiAssistant,
        EnterpriseMultiOrganisation,
        EnterpriseCustomBranding,
        EnterpriseSso
    ];
}

public enum PeopleAxisModuleAvailability
{
    Active = 1,
    Preview = 2,
    Planned = 3
}

public sealed record PeopleAxisModuleDescriptor(
    string Code,
    string BrandName,
    string ShortTitle,
    string Description,
    string IconName,
    string? FeatureKey,
    string DefaultAdminRoute,
    string DefaultOnlineRoute,
    PeopleAxisModuleAvailability Availability);

/// <summary>
/// Central catalogue mapping existing HRM capabilities into the PeopleAxis product ecosystem.
/// </summary>
public static class PeopleAxisModules
{
    public static readonly IReadOnlyList<PeopleAxisModuleDescriptor> All =
    [
        new("core", "PeopleAxis Core", "Core HR", "Employee records, organisation structures, jobs, positions, contracts and lifecycle management.", "Users", FeatureKeys.CoreEmployees, "/admin/hr/staff/manage", "/profile", PeopleAxisModuleAvailability.Active),
        new("time", "PeopleAxis Time", "Time & Attendance", "Biometric attendance, segment-based reconciliation, shifts, work planning, duty rosters and overtime.", "Fingerprint", FeatureKeys.TimeAttendance, "/admin/attendance/manage-attendance", "/online/attendance", PeopleAxisModuleAvailability.Active),
        new("leave", "PeopleAxis Leave", "Leave Management", "Leave applications, balances, policies, accruals, handovers, approvals and calendars.", "CalendarDays", FeatureKeys.LeaveManagement, "/admin/my/workspace/leave", "/online/leave", PeopleAxisModuleAvailability.Active),
        new("payroll", "PeopleAxis Payroll", "Payroll", "Jurisdiction-configurable payroll runs, allowances, deductions, pension, loans and payslips.", "Wallet", FeatureKeys.PayrollProcessing, "/admin/payroll/payroll", "/online/my-payslips", PeopleAxisModuleAvailability.Active),
        new("recruit", "PeopleAxis Recruit", "Recruitment", "Vacancies, applicants, screening, interviews, merit evaluations, offers and onboarding.", "UserRoundPlus", FeatureKeys.RecruitmentManagement, "/admin/hr/recruitment", "/careers", PeopleAxisModuleAvailability.Active),
        new("talent", "PeopleAxis Talent", "Talent & Performance", "Performance evaluations, competencies, 9-box matrix, calibration and succession planning.", "Target", FeatureKeys.TalentPerformance, "/admin/hr/talent", "/online/talent", PeopleAxisModuleAvailability.Active),
        new("work", "PeopleAxis Work", "Teams & Workspace", "Teams, sub-teams, projects, tasks, assignments, work planning and productivity.", "Briefcase", FeatureKeys.WorkProjects, "/admin/my/workspace", "/online/my-teams", PeopleAxisModuleAvailability.Active),
        new("assets", "PeopleAxis Assets", "Asset Management", "Asset issuance, acknowledgement, maintenance, upgrades, transfers, returns and offboarding clearance.", "Package", FeatureKeys.AssetsManagement, "/admin/hr/items", "/online/item-requests", PeopleAxisModuleAvailability.Active),
        new("connect", "PeopleAxis Connect", "Intranet & Connect", "Intranet announcements, staff chat, helpdesk communication and organisational events.", "Newspaper", FeatureKeys.ConnectIntranet, "/admin/communications", "/online/dhr-connect", PeopleAxisModuleAvailability.Active),
        new("learn", "PeopleAxis Learn", "Learning & Development", "Training programmes, certifications and competency development pathways.", "GraduationCap", FeatureKeys.TalentPerformance, "/admin/hr/talent", "/online/talent", PeopleAxisModuleAvailability.Preview),
        new("insights", "PeopleAxis Insights", "Reports & Analytics", "Dashboards, operational reports, workforce analytics and business intelligence.", "ChartNoAxesCombined", FeatureKeys.InsightsAdvanced, "/admin", "/online", PeopleAxisModuleAvailability.Active),
        new("flow", "PeopleAxis Flow", "Approval Workflows", "Configurable approval workflows, state transitions, digital signatures and operational requests.", "Workflow", FeatureKeys.CoreEmployees, "/admin/hr/requests", "/online/requests", PeopleAxisModuleAvailability.Active),
        new("secure", "PeopleAxis Secure", "Security & Compliance", "Authentication, RBAC, organisational access scopes, audit logs and compliance controls.", "ShieldCheck", FeatureKeys.CoreEmployees, "/admin/settings/roles", "/profile", PeopleAxisModuleAvailability.Active),
        new("ai", "PeopleAxis AI", "AI Assistant", "Permission-aware intelligent HR assistant and workforce guidance.", "Sparkles", FeatureKeys.AiAssistant, "/admin", "/online", PeopleAxisModuleAvailability.Preview)
    ];
}
