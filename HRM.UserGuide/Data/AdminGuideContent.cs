using HRM.UserGuide.Models;

namespace HRM.UserGuide.Data;

internal static class AdminGuideContent
{
    private const string ImgBase = "_content/HRM.UserGuide/screenshots";

    public static GuidePortalDefinition Build() => new(
        Key: GuidePortalKey.Admin,
        Slug: "admin",
        Name: "Admin Portal",
        BadgeLabel: "Admin",
        Audience: "HR Officers, Payroll Administrators, Supervisors, Department Heads & Organisation Admins",
        Summary: "Complete end-to-end administration manual covering every Admin sidebar item, tab, prerequisite chain (including Recruitment -> Positions -> Departments -> Policies), staff onboarding, attendance, duty rosters, leave, payroll, budgets, ERP integrations, assets, certificates, IAM, theme studio, and audit logs.",
        AccentClass: "text-teal-700 dark:text-teal-300",
        BadgeBgClass: "bg-teal-50 border-teal-200 text-teal-800 dark:bg-teal-950/60 dark:border-teal-800 dark:text-teal-200",
        DotClass: "bg-teal-500",
        IconClass: "bi-building-gear",
        DefaultRoute: "/admin",
        Sections:
        [
            new GuideSection(
                Id: "admin-workspace",
                Title: "Workspace, Dashboard & Approvals",
                IconClass: "bi-briefcase",
                Description: "Understand My Workspace, the Admin Dashboard, and the unified HR Requests Inbox.",
                Articles:
                [
                    new GuideArticle(
                        Id: "admin-dashboard-workspace",
                        Title: "My Workspace, Admin Dashboard & Requests Inbox",
                        Summary: "How supervisors and HR officers use My Workspace, executive KPIs on the Admin Dashboard, and the centralized HR Requests Inbox.",
                        Route: "/admin",
                        IconClass: "bi-speedometer2",
                        RequiredAccess: "Admin Portal Access (Note: Supervisors/Approvers can access /admin/my/workspace even without full Admin portal access)",
                        EstimatedMinutes: "5 min",
                        Tags: ["admin dashboard", "my workspace", "approvals", "requests inbox", "team calendar", "todo", "organisation workspace"],
                        WhatItIs: "The operational command center for managers and HR administrators. My Workspace (/admin/my/workspace) is the unified approver workbench; Dashboard (/admin) provides executive HR analytics; Requests Inbox (/admin/hr/requests) is the cross-module HR triage queue.",
                        HowItWorks: "Whenever an employee submits a Leave, Overtime, Attendance, Transfer, Separation, or Item request, the Workflow Engine evaluates the active Approval Workflow and routes the task to the right Supervisor/Department Head (in My Workspace) and HR Officers (in Requests Inbox). Every approval or rejection transitions the request state and fires notifications automatically.",
                        Prerequisites:
                        [
                            new("Supervisors & Departments Configured", "Prerequisite", "Departments and reporting Supervisors must be assigned so My Workspace knows which team members and approvals belong to each manager.", "admin", "admin-iam-settings-governance", "/admin/hr/supervisors"),
                            new("Approval Workflows Active", "Prerequisite", "Developer Portal Approval Workflows define the exact approval stages shown in Requests Inbox.", "developer", "dev-workflow-engine", "/developer/workflows")
                        ],
                        TabsAndSubViews:
                        [
                            new("My Workspace — Overview & Cards", "/admin/my/workspace", "Aggregates TodoCard, PendingDutyRequest, TeamAttendanceCard, MyTeamCard, NotificationCard, and Workspace/Supervisor/Organisation Calendar cards.", "Review pending approvals and team presence at a glance."),
                            new("My Workspace — Leave Tab", "/admin/my/workspace/leave", "Dedicated leave approval and management workspace for your scoped team/organisation.", "Approve/reject leave requests; inspect overlapping team leave."),
                            new("My Workspace — Organisation Tab", "/admin/my/workspace/organisation", "Organisation structure, departments, teams directory, analytics dashboard, and org-level Leave/OT tabs.", "Manage departments, teams, and view org analytics."),
                            new("My Workspace — Staff Hub & Onboarding", "Inside My Workspace", "Quick access to StaffHubWorkspace, StaffOnboarding, Team Projects/Tasks, and Member 360 evaluations.", "Drill into any staff member's 360 profile or onboard new hires."),
                            new("Admin Dashboard", "/admin", "Organisation-wide KPI summary for active headcount, attendance, pending requests, and quick navigation.", "Monitor daily HR pulse."),
                            new("HR Requests Inbox", "/admin/hr/requests", "Unified filterable table of all staff requests across request types with RequestOverView details drawer.", "Filter by type/status/department; inspect attachments; Approve, Return, or Reject with remarks.")
                        ],
                        KeyCapabilities:
                        [
                            "Role- and department-scoped approver workbench (/admin/my/workspace)",
                            "Cross-module HR Requests Inbox with full workflow history",
                            "Team attendance, supervisor calendars, and organisation analytics"
                        ],
                        Steps:
                        [
                            new(1, "Start in My Workspace", "Open Workspace -> My Workspace (/admin/my/workspace) to check your Todo items, Team Attendance card, and pending supervisor approvals."),
                            new(2, "Monitor Organisation KPIs", "Open Workspace -> Dashboard (/admin) to inspect headcount, daily attendance trends, and open HR queues."),
                            new(3, "Process HR Requests Inbox", "Open Workspace -> Requests Inbox (/admin/hr/requests). Filter by Request Type or Pending status, open a request to verify supporting documents and prior supervisor sign-off, then Approve or Reject with comments.")
                        ],
                        Screenshots:
                        [
                            new("admin-dashboard", "Admin Portal Dashboard", "Executive HR dashboard summarizing workforce, attendance, and pending administrative actions.", $"{ImgBase}/admin-dashboard.png", "/admin", ["Admin teal portal indicator", "Workforce & attendance KPI cards", "Quick administrative shortcuts"]),
                            new("admin-workspace", "Admin My Workspace", "Unified approver workbench for actioning leave, team, and organisational approvals.", $"{ImgBase}/admin-workspace.png", "/admin/my/workspace", ["Workspace navigation tabs", "Pending approval & team cards", "One-click review actions"]),
                            new("admin-requests", "HR Requests Inbox", "Centralized queue for reviewing and deciding staff requests across modules.", $"{ImgBase}/admin/hr/requests", "/admin/hr/requests", ["Request type & status filters", "Approval workflow trail", "Approve / Reject action bar"])
                        ],
                        RelatedTasks:
                        [
                            new("Staff Management", "Related Module", "Manage full employee profiles, schedules, leave assignments, and bank accounts.", "admin", "admin-staff-management", "/admin/hr/staff/manage"),
                            new("Organisation IAM", "Related Module", "Control which departments and modules each Admin user can view or approve.", "admin", "admin-iam-settings-governance", "/admin/administration")
                        ],
                        Callouts:
                        [
                            new("tip", "Delegated Acting Approvals", "If a supervisor goes on leave, assign an acting replacement in People & HR -> Leadership (/admin/settings/leadership/management) so approvals never stall.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "admin-people-hr",
                Title: "People & HR (Staff, Recruitment, Talent, Transfers, Groups, Leadership)",
                IconClass: "bi-people",
                Description: "Full employee lifecycle: configuring prerequisites (Positions, Departments, Job Types), running Recruitment end-to-end, onboarding & managing Staff (all 10+ profile tabs), Talent cycles, Transfers, Staff Groups, and Leadership.",
                Articles:
                [
                    new GuideArticle(
                        Id: "admin-staff-management",
                        Title: "Staff Management, Onboarding, Former Staff, Groups, Transfers & Leadership",
                        Summary: "Every tab of the Staff Management profile (Summary, Profile, Edit, Contact, Address, Documents, Schedules, Leave Types, Permissions, Requests, Bank Accounts, Positions), Bulk Upload, Former Staff, Groups, Transfers, and Leadership.",
                        Route: "/admin/hr/staff/manage",
                        IconClass: "bi-people",
                        RequiredAccess: "Admin Portal + Staff / Transfers / Leadership permissions",
                        EstimatedMinutes: "8 min",
                        Tags: ["staff", "employees", "onboarding", "bulk upload", "former staff", "staff groups", "transfers", "leadership", "bank accounts", "schedules", "leave types", "positions"],
                        WhatItIs: "The authoritative employee master-data and lifecycle hub. It manages active staff, individual onboarding, Excel bulk upload, former staff archives, functional staff groups, departmental transfers, and acting leadership delegations.",
                        HowItWorks: "An employee record links a Person (Individual) to a Job Assignment (Organisation + Department + Position + Job Type + Supervisor + Start Date). That active Job Assignment drives everything downstream: Online Portal access, Work Schedule, Leave entitlements, Salary/Allowances (from the Position's Pay Framework), and Approval routing. Ending a job transitions the employee to Former Staff without losing any historical payroll, attendance, or audit records.",
                        Prerequisites:
                        [
                            new("Pay Frameworks & Positions", "Prerequisite", "Positions (Classification, Rank, Basic Salary, Position Allowances) must exist in SuperAdmin -> Pay Frameworks before assigning a job to a staff member.", "superadmin", "super-shared-catalogues-helpdesk", "/superadmin/positions"),
                            new("Departments & Teams", "Prerequisite", "Create your organisational hierarchy in Organisation -> Departments before assigning staff to departments.", "admin", "admin-iam-settings-governance", "/admin/my/workspace/organisation"),
                            new("Job & Work Types", "Prerequisite", "Job Types (Permanent, Contract, Probation, etc.) and Work Types must exist in SuperAdmin -> Job & Work Types.", "superadmin", "super-shared-catalogues-helpdesk", "/superadmin/job-types")
                        ],
                        TabsAndSubViews:
                        [
                            new("Staff Search & Directory", "/admin/hr/staff/manage", "Search active staff by name, ID, department, or group; export organisation staff rosters to Excel.", "Search, filter, open Staff 360 profile, or click Add Staff / Bulk Upload."),
                            new("Add New Individual / Add New Job", "Staff Onboarding Flow", "Creates a new person record (Individual) and attaches their active Job Assignment (Position, Department, Supervisor, Start Date, Work Plan).", "Onboard a single new employee end-to-end."),
                            new("Employee Bulk Upload", "Inside Staff Management", "Import multiple employees at once using a structured Excel template with row-by-row validation.", "Download template; upload Excel; fix validation errors; commit import."),
                            new("Staff Profile Tabs (10+ Tabs)", "Inside Selected Staff Record", "Summary, Profile, Edit, Contact & Emergency Contacts, Address, Documents & Certificates, Schedules (Work Plan / Manual Assignment), Leave Types (LeaveAssignmentManager), Bank Accounts, Positions & Job History, Items, Attendance, Overtime, Performance, Permissions, and Requests.", "Maintain every aspect of an employee from one unified tabbed view."),
                            new("Former Staff & Former Staff Records", "Former Staff Filter/View", "Dedicated view for separated or ended-position employees preserving full read-only history and re-hire capability.", "Inspect past employment records; run former-staff filters."),
                            new("Staff Groups", "/admin/hr/staff-groups", "Create functional or policy-based staff groups (e.g., Shift Team A, Finance Committee) and manage group membership.", "Create groups; add/remove members; use groups in rosters & communications."),
                            new("Staff Transfers", "/admin/hr/staff-transfers", "Process internal department/unit/position transfers with printable transfer orders (StaffTransferPrintableView).", "Review transfer requests; approve; apply effective date; print transfer letter."),
                            new("Leadership Management", "/admin/settings/leadership/management", "Configure acting appointments and delegated leadership authority for defined date ranges.", "Assign acting leader; set start/end dates; revoke early if needed.")
                        ],
                        FieldGuide:
                        [
                            new("Position", "SuperAdmin -> Pay Frameworks (/superadmin/positions)", "Determines Classification, Rank, Basic Pay, and Position Allowances."),
                            new("Job Type & Work Type", "SuperAdmin -> Job & Work Types (/superadmin/job-types)", "Determines default Leave Set, Overtime eligibility, and geofence/office work rules."),
                            new("Schedule / Work Plan", "Admin -> Settings -> Work Plan / Templates", "Assign via Staff Schedules tab (AssignTemplateDrawer or ManualAssignmentDrawer) so attendance calculates properly."),
                            new("Bank Account", "Staff Profile -> Bank Accounts Tab", "Required before monthly payroll bank export can pay the employee.")
                        ],
                        KeyCapabilities:
                        [
                            "Unified 360-degree tabbed employee profile covering HR, Time, Leave, Pay, Assets, and IAM",
                            "Single-employee onboarding and validated Excel Bulk Upload",
                            "Non-destructive Former Staff archiving preserving full compliance history",
                            "Staff Groups, printable Staff Transfers, and time-bound Leadership Delegation"
                        ],
                        Steps:
                        [
                            new(1, "Verify Master Data Prerequisites", "Ensure the target Department, Position (Pay Framework), Job Type, and Work Plan Template already exist."),
                            new(2, "Onboard a New Employee", "Open People & HR -> Staff (/admin/hr/staff/manage) -> Add Staff (or Employee Bulk Upload for batches). Enter Individual details, then assign their Job (Position, Department, Job Type, Supervisor, Start Date)."),
                            new(3, "Complete Post-Onboarding Tabs", "Open the new employee's profile and configure: (a) Schedules tab -> assign Work Plan Template, (b) Leave Types tab -> verify/assign Leave Types, (c) Bank Accounts tab -> add salary account, (d) Documents tab -> upload/generate Position Contract."),
                            new(4, "Manage Groups, Transfers & Leadership", "Use Staff Groups (/admin/hr/staff-groups) for team groupings, Transfers (/admin/hr/staff-transfers) for department moves, and Leadership (/admin/settings/leadership/management) for acting delegations.")
                        ],
                        Screenshots:
                        [
                            new("admin-staff", "Staff Management", "Searchable employee directory with active/former filters, tabbed 360 profiles, and export.", $"{ImgBase}/admin-staff.png", "/admin/hr/staff/manage", ["Active & Former staff filters", "Staff search & department scope", "Tabbed profile & onboarding actions"])
                        ],
                        RelatedTasks:
                        [
                            new("Pay Frameworks & Positions (SuperAdmin)", "Prerequisite", "Create Classifications, Ranks, Positions, Job Matrix Requirements, and Position Allowances.", "superadmin", "super-shared-catalogues-helpdesk", "/superadmin/positions"),
                            new("Assign Organisation IAM Roles", "Next Step", "If the new hire is an HR/Admin/Finance user, grant them scoped permissions in Organisation IAM.", "admin", "admin-iam-settings-governance", "/admin/administration")
                        ],
                        Callouts:
                        [
                            new("important", "Post-Onboarding Checklist", "A newly onboarded employee needs 4 things to work seamlessly end-to-end: (1) Active Job/Position, (2) Assigned Work Plan/Schedule, (3) Assigned Leave Types, and (4) Bank Account for Payroll.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "admin-recruitment-talent",
                        Title: "Recruitment (End-to-End Lifecycle) & Talent Management",
                        Summary: "Complete end-to-end Recruitment walkthrough: where Positions come from, how to configure Policies & Templates, create Requisitions, publish Vacancies, run Screening & A2 Evaluation Sheets, publish Merit Results, issue Offer Letters, and onboard hires—plus Talent Management.",
                        Route: "/admin/hr/recruitment",
                        IconClass: "bi-person-plus",
                        RequiredAccess: "Admin Portal + Recruitment / Talent permissions",
                        EstimatedMinutes: "8 min",
                        Tags: ["recruitment", "requisition", "vacancy", "position", "screening", "a2 evaluation", "merit list", "offer letter", "careers", "talent management"],
                        WhatItIs: "The complete applicant tracking, merit-based hiring, and organisational talent assessment suite. Recruitment manages every stage from Position Requisition to signed Job Offer and Staff Onboarding; Talent Management runs structured competency and succession cycles.",
                        HowItWorks: "Recruitment does NOT invent positions from scratch—it pulls official Positions directly from Pay Frameworks (/superadmin/positions), including each Position's Classification, Rank, Basic Salary, Allowances, and Job Matrix Requirements (education, experience, and competencies). The lifecycle flows strictly in 6 stages: (1) Requisition -> (2) Published Vacancy (visible on /careers and/or /online/recruitment) -> (3) Applicant Screening (validated against the Position's Job Matrix -> Screening Result Sheet) -> (4) Assessment & Interviews (A2 Evaluation Sheet) -> (5) Merit Results Publication -> (6) Job Offer Letter & Candidate Acceptance -> Convert Hire to Active Staff.",
                        Prerequisites:
                        [
                            new("1. Set Up Position & Job Matrix in Pay Frameworks", "Prerequisite", "Before creating a Recruitment Requisition, the Position MUST exist in SuperAdmin -> Shared Catalogues -> Pay Frameworks (/superadmin/positions) with its Classification, Rank, Position Allowances, and Job Matrix Requirements configured.", "superadmin", "super-shared-catalogues-helpdesk", "/superadmin/positions"),
                            new("2. Set Up Department / Unit", "Prerequisite", "The hiring Department/Unit must exist in Admin -> Organisation -> Departments (/admin/my/workspace/organisation).", "admin", "admin-iam-settings-governance", "/admin/my/workspace/organisation"),
                            new("3. Set Up Job Type", "Prerequisite", "The employment Job Type (e.g., Permanent, Contract) must exist in SuperAdmin -> Job & Work Types (/superadmin/job-types).", "superadmin", "super-shared-catalogues-helpdesk", "/superadmin/job-types"),
                            new("4. Configure Recruitment Policies & Official Templates", "Prerequisite", "Inside Recruitment (/admin/hr/recruitment), verify your Screening/A2 scoring policies (Policies tab) and official offer/notice templates (Official Templates tab).", "admin", "admin-recruitment-talent", "/admin/hr/recruitment")
                        ],
                        TabsAndSubViews:
                        [
                            new("Requisitions Tab", "/admin/hr/recruitment (Requisitions)", "Create and approve hiring requests linked to a Position (from Pay Frameworks), Department, Job Type, and headcount.", "Create Requisition; route for approval; convert approved requisition to Vacancy."),
                            new("Vacancies Tab", "/admin/hr/recruitment (Vacancies)", "Publish approved requisitions as External (/careers) and/or Internal (/online/recruitment) job postings with closing dates.", "Publish, extend deadline, pause, or close vacancies."),
                            new("Screening Tab & Screening Result Sheet", "/admin/hr/recruitment (Screening)", "Screen incoming applicants against the Position's Job Matrix Requirements; generate and publish the official ScreeningResultSheetPage.", "Mark Eligible / Ineligible with reasons; publish Screening Result Sheet."),
                            new("Assessments Tab & A2 Evaluation Sheet", "/admin/hr/recruitment (Assessments)", "Schedule interviews/written tests and record panel scores on the structured A2EvaluationSheetPage.", "Enter panel criteria scores; calculate weighted A2 totals."),
                            new("Results / Merit List Tab", "/admin/hr/recruitment (Results)", "Compile final ranked merit lists from A2 scores and publish results to candidates.", "Verify rankings; publish merit results."),
                            new("Offers Tab & Job Offer Letter", "/admin/hr/recruitment (Offers)", "Generate formal JobOfferLetterPage for selected candidates, track OfferLetterAcceptanceModal responses, and hand off accepted hires to Staff Onboarding.", "Issue offer; track acceptance/decline; convert accepted candidate to Staff."),
                            new("Policies & Official Templates Tabs", "/admin/hr/recruitment (Policies / Templates)", "Configure recruitment rules, evaluation weights, and official letter/sheet templates.", "Maintain screening criteria and offer letter templates."),
                            new("Talent Management", "/admin/hr/talent", "Create organisational talent assessment cycles, assign evaluators, and review competency/9-box results.", "Launch talent cycles; monitor completion; review talent ratings.")
                        ],
                        FieldGuide:
                        [
                            new("Position Dropdown (in Requisition)", "SuperAdmin -> Pay Frameworks -> Positions (/superadmin/positions)", "Populates Classification, Rank, Basic Pay, Position Allowances, and Job Matrix Requirements automatically. If a position is missing here, add it in Pay Frameworks first!"),
                            new("Department / Team", "Admin -> Organisation -> Departments (/admin/my/workspace/organisation)", "Defines the hiring unit and routes requisition approval to the Department Head."),
                            new("Visibility (Internal vs External)", "Vacancy Publication Form", "External publishes to /careers (open to external eFaas applicants); Internal publishes to /online/recruitment (active staff only).")
                        ],
                        KeyCapabilities:
                        [
                            "Strict Position-backed Requisition -> Vacancy -> Screening -> A2 -> Merit -> Offer pipeline",
                            "Automated Job Matrix requirement checks and official Screening Result & A2 Evaluation Sheets",
                            "Digital Job Offer Letters with candidate acceptance tracking and one-click Staff Onboarding",
                            "Organisational Talent Management assessment cycles (/admin/hr/talent)"
                        ],
                        Steps:
                        [
                            new(1, "Prepare the Position & Department", "Confirm the Position (with Job Matrix Requirements and Pay Framework) exists at /superadmin/positions and the hiring Department exists at /admin/my/workspace/organisation."),
                            new(2, "Verify Policies & Templates", "Open People & HR -> Recruitment (/admin/hr/recruitment). Review the Policies and Official Templates tabs to ensure A2 weights and offer letter templates are ready."),
                            new(3, "Create & Approve a Requisition", "In the Requisitions tab, click New Requisition, select the Position, Department, Job Type, number of slots, and justification, then submit for approval."),
                            new(4, "Publish the Vacancy", "Once approved, open the Vacancies tab, set opening/closing dates and audience (Public /careers and/or Internal /online/recruitment), and click Publish."),
                            new(5, "Screen Applicants", "After closing, open the Screening tab, evaluate each applicant against the Position's Job Matrix Requirements, and publish the Screening Result Sheet."),
                            new(6, "Score Interviews (A2) & Publish Merit List", "Open Assessments to record panel scores on the A2 Evaluation Sheet, then review and publish the ranked Merit List in the Results tab."),
                            new(7, "Issue Offer Letter & Onboard", "In the Offers tab, generate and send the Job Offer Letter to the top-ranked candidate. Once accepted, convert the candidate into an active employee in Staff Management (/admin/hr/staff/manage).")
                        ],
                        Screenshots:
                        [
                            new("admin-recruitment", "Recruitment Pipeline", "Manage requisitions, vacancies, screening, A2 evaluations, merit lists, and offers.", $"{ImgBase}/admin-recruitment.png", "/admin/hr/recruitment", ["Lifecycle tabs (Requisitions -> Offers)", "Pending recruitment badge counter", "Screening, A2 & Offer actions"])
                        ],
                        RelatedTasks:
                        [
                            new("Pay Frameworks & Positions (SuperAdmin)", "Prerequisite", "Where Positions, Classifications, Ranks, Allowances, and Job Matrix Requirements are created.", "superadmin", "super-shared-catalogues-helpdesk", "/superadmin/positions"),
                            new("Onboard Accepted Hire", "Next Step", "Complete the new employee's Schedule, Leave Types, Bank Account, and Contract.", "admin", "admin-staff-management", "/admin/hr/staff/manage")
                        ],
                        Callouts:
                        [
                            new("tip", "Where Do Positions Come From?", "If you cannot find a Position in the Recruitment Requisition dropdown, ask a SuperAdmin (or navigate to /superadmin/positions) to create the Position under Pay Frameworks and attach its Job Matrix Requirements.")
                        ],
                        Faqs:
                        [
                            new("Can external candidates apply without being existing employees?", "Yes! External candidates sign in with eFaas, land on the Careers Portal (/careers), apply to published external vacancies, view published merit results, and accept digital job offers.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "admin-time-attendance",
                Title: "Time, Attendance, Duty Roster, Leave & Overtime",
                IconClass: "bi-calendar2-week",
                Description: "Reconcile biometric logs, resolve uneven punches, plan Work Plans & Duty Rosters, manage Leave policies & approvals, oversee Work Handovers, and approve Overtime.",
                Articles:
                [
                    new GuideArticle(
                        Id: "admin-attendance-roster-overtime",
                        Title: "Attendance, Duty Roster, Work Plans, Leave & Overtime Management",
                        Summary: "Complete breakdown of all Attendance tabs (Browser, Team, Org Daily, Bulk, Uneven Logs, Invalidate, Requests, Trips, Out-of-Office), Duty Roster & Work Plans, Leave Management & Policies, Work Handovers, and Overtime.",
                        Route: "/admin/attendance/manage-attendance",
                        IconClass: "bi-clock",
                        RequiredAccess: "Admin Portal + Attendance / Leave / Duty Roster permissions",
                        EstimatedMinutes: "8 min",
                        Tags: ["attendance management", "uneven logs", "bulk attendance", "invalidate", "duty roster", "work plan", "work templates", "segments", "leave management", "leave types", "accrual", "carry forward", "overtime", "work handovers"],
                        WhatItIs: "The operational timekeeping engine for HR and Shift Supervisors—unifying daily attendance reconciliation, shift/work-plan scheduling, leave approvals & policy rules, handover monitoring, and overtime verification.",
                        HowItWorks: "Work Templates & Segments (in Admin -> Settings) define standard working hours, shift segments, and grace periods. For shift-based teams, Duty Roster (/admin/hr/work-planning/duty-roster) assigns daily shifts and publishes them. Biometric punches flow in via Client Edge Agents, are matched against the assigned schedule, and surface exceptions (Late, Absent, Uneven Logs) in Attendance Management. Approved Leave, Attendance Exceptions, and Overtime feed directly into monthly Payroll calculation.",
                        Prerequisites:
                        [
                            new("Work Templates & Segments Configured", "Prerequisite", "Define Working Hours, Segments, and Work Plan Templates in Admin -> Settings before assigning schedules or creating rosters.", "admin", "admin-iam-settings-governance", "/admin/settings"),
                            new("Client Edge Agents Online", "Prerequisite", "Ensure biometric Attendance Edge Agents are syncing punches cleanly in Developer -> Client Agents.", "developer", "dev-edge-agents-bots-diagnostics", "/developer/edge-agents"),
                            new("Leave Types & Rules Configured", "Prerequisite", "Configure Leave Types (/settings/leaves/types), Accrual, Carry-Forward, and Handover rules in Admin -> Settings.", "admin", "admin-iam-settings-governance", "/settings/leaves/types")
                        ],
                        TabsAndSubViews:
                        [
                            new("Attendance — Browser / Team / Org Daily", "/admin/attendance/manage-attendance", "Browse daily attendance across departments (OrganisationDaily, TeamAttendanceGrid, IndividualAttendanceGrid).", "Filter by date/department/employee; export attendance reports."),
                            new("Attendance — Uneven Logs & Invalidate", "Inside /admin/attendance/manage-attendance", "UnEvenLogGrid isolates missing punch pairs; AttendanceInvalidateGrid lets authorized HR invalidate erroneous duplicate/device punches.", "Repair missing punches; invalidate faulty biometric reads."),
                            new("Attendance — Bulk Attendance & Former Staff", "Inside /admin/attendance/manage-attendance", "BulkAttendanceGrid for bulk adjustments/entries; FomerStaffGrid for auditing historical attendance of separated staff.", "Apply bulk attendance updates; audit former staff records."),
                            new("Attendance — Requests, Out-of-Office & Official Trips", "Inside /admin/attendance/manage-attendance", "AttendanceRequestGrid, OutOfOfficeRequestGrid, and OfficialTripRequestGrid to approve staff time exceptions.", "Review justifications/attachments; Approve or Reject."),
                            new("Leave Management", "/admin/my/workspace/leave & /settings/leaves/types", "Approve leave requests, adjust balances, and configure Leave Types, Leave Accrual, Leave Carry Forward, and Leave Flow settings.", "Approve/reject leave; configure leave policies."),
                            new("Overtime Management", "/admin/attendance/manage-overtimes", "Audit employee overtime claims side-by-side with actual clock punches and approve for payroll.", "Verify hours; approve or reject claims."),
                            new("Duty Roster & Work Planning", "/admin/hr/work-planning/duty-roster", "CreateRoster, ScheduleManagerDraft, ScheduleManagerPolicies, and ScheduleManagerReviews for building, reviewing, and publishing shift schedules.", "Draft shift rosters; validate rest-day policies; publish to staff."),
                            new("Work Handovers", "/admin/hr/work-handovers", "Monitor handover coverage across the organisation for staff on leave.", "Verify every absent staff member has an accepted handover.")
                        ],
                        KeyCapabilities:
                        [
                            "Complete attendance reconciliation including Uneven Logs, Invalidation, and Bulk Attendance",
                            "Structured Duty Roster drafting, policy review, and publication",
                            "End-to-end Leave Management with Accrual, Carry-Forward, and Handover rules",
                            "Clock-verified Overtime approval ready for Payroll"
                        ],
                        Steps:
                        [
                            new(1, "Configure Work Templates & Leave Rules", "In Admin -> Settings, set up Working Hours, Work Plan Templates, Leave Types (/settings/leaves/types), Accrual, Carry Forward, and Handover Rules."),
                            new(2, "Build & Publish Duty Rosters", "Open Time & Attendance -> Duty Roster (/admin/hr/work-planning/duty-roster). Create a draft roster for the upcoming period, check policy compliance, and publish."),
                            new(3, "Reconcile Daily Attendance & Uneven Logs", "Open Time & Attendance -> Attendance (/admin/attendance/manage-attendance). Review Uneven Logs, approve pending Attendance/Out-of-Office/Official Trip requests, and invalidate faulty punches."),
                            new(4, "Approve Leave, Handovers & Overtime", "Clear pending items in Leave Management (/admin/my/workspace/leave), verify Work Handovers (/admin/hr/work-handovers), and finalize Overtime (/admin/attendance/manage-overtimes) before Payroll cutoff.")
                        ],
                        Screenshots:
                        [
                            new("admin-attendance", "Attendance Management", "Departmental attendance monitoring, clock-event matching, and exception reconciliation.", $"{ImgBase}/admin-attendance.png", "/admin/attendance/manage-attendance", ["Date & department filters", "Clock-in/out & Uneven Log tabs", "Attendance status indicators"]),
                            new("admin-duty-roster", "Duty Roster Planner", "Draft, review, and publish shift schedules for operational teams.", $"{ImgBase}/admin-duty-roster.png", "/admin/hr/work-planning/duty-roster", ["Shift grid & roster calendar", "Draft & policy review tabs", "Publish roster controls"])
                        ],
                        RelatedTasks:
                        [
                            new("Run Monthly Payroll", "Next Step", "Once Attendance, Leave, and Overtime are reconciled, run monthly Payroll.", "admin", "admin-payroll-finance", "/admin/payroll/payroll")
                        ],
                        Callouts:
                        [
                            new("warning", "Pre-Payroll Lock Order", "Always finalize (1) Uneven Logs & Attendance Exceptions -> (2) Leave Approvals -> (3) Overtime Claims BEFORE calculating Payroll.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "admin-finance-payroll",
                Title: "Finance, Payroll, Budget, Policies & Enterprise Integrations",
                IconClass: "bi-cash-stack",
                Description: "Run payroll cycles, manage allowances/deductions, tax declarations, incentives, employment policies, budgets, goods loans, SAP/REST/SFTP integrations, industry workspace, and billing.",
                Articles:
                [
                    new GuideArticle(
                        Id: "admin-payroll-finance",
                        Title: "Payroll, Allowances & Deductions, Budget, Goods Loans, Integrations & Billing",
                        Summary: "Every tab and module under Finance & Payroll: Payroll Periods, Attendance Deductions, Tax Declarations, Adjustments, SAP/REST/FileTransfer Integrations, Employment Policies, Incentives, Industry Workspace, Budget Bridge, Goods Loans, and Subscription Billing.",
                        Route: "/admin/payroll/payroll",
                        IconClass: "bi-wallet2",
                        RequiredAccess: "Admin Portal + Payroll / Budget / Goods Loans permissions",
                        EstimatedMinutes: "8 min",
                        Tags: ["payroll", "allowances", "deductions", "tax declarations", "adjustments", "budget", "goods loans", "sap", "integrations", "employment policies", "incentives", "bonuses", "industry workspace", "subscription", "billing"],
                        WhatItIs: "The financial core of PeopleAxis—turning employee positions, attendance, overtime, allowances, deductions, loans, and statutory rules into audited monthly payroll runs, bank transfer files, budget actuals, and ERP postings.",
                        HowItWorks: "Payroll pulls Basic Pay & Position Allowances from each staff member's Position, recurring/one-off components from Allowances & Deductions, approved Overtime, attendance/no-pay deductions, Goods Loan installments, and tax declarations. Heavy calculations execute asynchronously via HRM.Payroll.Worker. Finalizing a run locks the pay period, updates Budget actuals (via PayrollBudgetBridgePanel), optionally posts journals to SAP/ERP (via Enterprise Integrations), and publishes Payslips to /online/payslips.",
                        Prerequisites:
                        [
                            new("Attendance, Leave & Overtime Reconciled", "Prerequisite", "Complete monthly attendance and overtime reconciliation before calculating payroll.", "admin", "admin-attendance-roster-overtime", "/admin/attendance/manage-attendance"),
                            new("Staff Bank Accounts & Positions Set", "Prerequisite", "Every active employee must have a Position (Pay Framework) and Bank Account in Staff Management.", "admin", "admin-staff-management", "/admin/hr/staff/manage")
                        ],
                        TabsAndSubViews:
                        [
                            new("Payroll — Periods & Calculation", "/admin/payroll/payroll", "PayrollPeriodGrid & PayrollPage: create pay periods, trigger calculation, inspect employee-by-employee gross/net/deductions, review variances, finalize, export bank sheets, and publish payslips.", "Create run; calculate; audit variances; finalize & publish."),
                            new("Payroll — Attendance Deductions, Adjustments & Tax", "Inside /admin/payroll/*", "AttendanceDeductionAdminPanel, PayrollAdjustmentsPage, EmployeeTaxDeclarations, and PayrollSapIntegrationTab.", "Review attendance deductions; apply one-off adjustments; verify tax declarations."),
                            new("Allowances & Deductions", "/admin/payroll/finance", "Maintain staff-level recurring and dated allowances and deductions.", "Add/edit/end allowances and deductions per employee."),
                            new("Enterprise Integrations", "/admin/integrations", "Configure and monitor SAP (S/4HANA Cloud/On-Prem, ECC, SuccessFactors, Integration Suite), Generic REST, and Secure File Transfer (SFTP) connectors.", "Configure endpoints/secrets; test mappings; monitor integration queue & audit logs."),
                            new("Employment Policies & Incentives", "/admin/organisation/employment-policies & /admin/compensation/incentives", "Define statutory/commercial employment policy rules, run policy simulations, and manage incentive/bonus schemes.", "Configure policies; simulate impact; manage bonus payouts."),
                            new("Industry Workspace", "/admin/organisation/industry-workspace", "Specialized multi-industry workforce extensions (Hospitality, Academic, NGO/Retail, Expatriate workforce & compensation ledgers).", "Manage industry-specific workforce rules and expatriate compliance."),
                            new("Budget", "/admin/budget", "BudgetManagementHub, BudgetOverviewPanel, and PayrollBudgetBridgePanel to plan departmental payroll budgets vs. actuals.", "Allocate budgets; compare payroll actuals against budget lines."),
                            new("Goods Loans", "/admin/goods-loans", "Approve staff goods loan applications, configure repayment installments, and track balances.", "Approve/reject loans; monitor active repayment schedules."),
                            new("Subscription & Billing", "/admin/settings/subscription (or /billing, /payments)", "View your organisation's SaaS subscription tier, licensed seat usage, invoices, and tenant branding.", "Monitor seat limits; view invoices; manage plan details.")
                        ],
                        KeyCapabilities:
                        [
                            "Asynchronous enterprise payroll calculation via HRM.Payroll.Worker",
                            "Built-in SAP, REST, and SFTP ERP integration hub with mapping & audit logs",
                            "Payroll-to-Budget bridge, Employment Policy simulation, and Multi-Industry workspace",
                            "Integrated Goods Loans repayment and SaaS Subscription & Billing visibility"
                        ],
                        Steps:
                        [
                            new(1, "Update Allowances, Deductions & Loans", "Confirm all new recurring/one-off changes in Allowances & Deductions (/admin/payroll/finance) and Goods Loans (/admin/goods-loans)."),
                            new(2, "Create & Calculate Payroll Period", "Open Finance & Payroll -> Payroll (/admin/payroll/payroll), open the target month, and run Calculation."),
                            new(3, "Audit Deductions, Tax & Variances", "Review Attendance Deductions, Tax Declarations, and variance flags against the previous month."),
                            new(4, "Finalize, Export & Publish", "Finalize the run, export bank sheets or push journals via Enterprise Integrations (/admin/integrations), reconcile in Budget (/admin/budget), and publish payslips to employees.")
                        ],
                        Screenshots:
                        [
                            new("admin-payroll", "Payroll Administration", "Calculate, review, finalize, and publish monthly organisational payroll runs.", $"{ImgBase}/admin-payroll.png", "/admin/payroll/payroll", ["Pay period & run controls", "Calculation & variance summary", "Finalization & payslip publishing"])
                        ],
                        RelatedTasks:
                        [
                            new("Employee My Payslips (Online)", "Downstream", "Where employees view and print their payslips immediately after you publish.", "online", "online-payslips-finance", "/online/payslips"),
                            new("Plans & Billing (SuperAdmin)", "Upstream", "How platform operators configure the subscription tiers shown in Subscription & Billing.", "superadmin", "super-overview-tenants", "/superadmin/subscriptions")
                        ],
                        Callouts:
                        [
                            new("important", "Simplified SME Mode", "If Enterprise Settings enables Simplified SME Mode, advanced modules like Enterprise Integrations, Employment Policies, and Incentives are hidden from the sidebar to keep navigation streamlined.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "admin-assets-org-settings",
                Title: "Assets, Records, Organisation & Administration",
                IconClass: "bi-shield-check",
                Description: "Manage Items & Assets, Certificates, Document Centre, Departments, Supervisors, Events, Chat, Helpdesk, Organisation IAM, Template Centre, Onboarding Wizard, Theme Studio, Work Management, Settings, Communications, and Logs.",
                Articles:
                [
                    new GuideArticle(
                        Id: "admin-items-certificates-docs",
                        Title: "Items & Assets, Certificates & Document Centre",
                        Summary: "Maintain the item catalogue, fulfill staff item requests, manage asset registers & clearance sheets, issue QR-verified certificates, and administer the Document Centre.",
                        Route: "/admin/hr/items",
                        IconClass: "bi-box-seam",
                        RequiredAccess: "Admin Portal + Items / Documents permissions",
                        EstimatedMinutes: "5 min",
                        Tags: ["items", "item catalogue", "assets", "asset clearance", "certificates", "document centre", "document types", "contracts"],
                        WhatItIs: "The physical asset, consumable inventory, official certificate, and HR document administration suite.",
                        HowItWorks: "Items added to ItemCataloguePage become requestable by staff in /online/item-requests. Store/HR admins fulfill requests in ItemStaffRequestsPage and track durable hardware in StaffAssetManagementPage (with printable assignment, service, and exit-clearance views). CertificateManagementPage issues digitally signed, QR-verifiable PDFs. DocumentManagementPage governs organisation-wide document types, staff files, and contracts.",
                        TabsAndSubViews:
                        [
                            new("Items & Assets — Item Catalogue", "/admin/hr/items (Catalogue)", "Define stationery, consumables, and equipment categories, SKUs, and stock quantities.", "Add/edit items; update stock."),
                            new("Items & Assets — Staff Item Requests", "/admin/hr/items (Requests)", "Review, approve, issue, or reject requests submitted from /online/item-requests.", "Approve quantities; mark issued."),
                            new("Items & Assets — Asset Register & Printables", "/admin/hr/items (Assets)", "Track serial-numbered hardware assigned to staff, service history, and printable StaffAsset / Service / ItemClearance sheets.", "Assign assets; log servicing; print exit clearance."),
                            new("Certificates Management", "/admin/hr/certificates", "Configure certificate templates, approve employee requests, apply authorised signatures, and issue QR-verified certificates.", "Approve & issue certificates; revoke if needed."),
                            new("Document Centre", "/admin/hr/documents", "Manage Document Types, upload/organize staff and organisational documents, and track Position Contract signatures.", "Create document types; upload files; verify signed contracts.")
                        ],
                        KeyCapabilities:
                        [
                            "End-to-end consumable catalogue and durable asset lifecycle with printable clearance sheets",
                            "QR-verified certificate issuance and template management",
                            "Centralized HR Document Centre with contract signature tracking"
                        ],
                        Steps:
                        [
                            new(1, "Populate Item Catalogue", "Open Assets & Records -> Items & Assets (/admin/hr/items) and add catalog items and stock."),
                            new(2, "Fulfill Requests & Track Assets", "Approve incoming staff item requests, assign serial-numbered assets, and print clearance sheets when staff separate."),
                            new(3, "Issue Certificates & Manage Documents", "Process certificate requests in Certificates (/admin/hr/certificates) and maintain document types and contracts in Document Centre (/admin/hr/documents).")
                        ],
                        Screenshots:
                        [
                            new("admin-items", "Items & Assets Management", "Manage organisational inventory, asset register, and staff item request fulfillment.", $"{ImgBase}/admin-items.png", "/admin/hr/items", ["Catalogue, Requests & Assets tabs", "Pending item request fulfillment", "Asset assignment & clearance tracking"])
                        ],
                        RelatedTasks:
                        [
                            new("Employee Item Requests & My Assets (Online)", "Related Module", "The staff-facing side where employees submit requests and view assigned assets.", "online", "online-item-requests-assets", "/online/item-requests")
                        ],
                        Callouts:
                        [
                            new("tip", "Printable Clearance Sheets", "Use StaffItemClearancePrintableView during offboarding to obtain signed confirmation that all laptops, badges, and keys have been returned.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "admin-iam-settings-governance",
                        Title: "Organisation, IAM, Templates, Theme Studio, Work Admin, Settings & Logs",
                        Summary: "Complete reference for every module under Organisation and Administration: Departments, Supervisors, Events, Chat, Helpdesk, Organisation IAM, Template Centre, Onboarding Wizard, Enterprise Settings, Theme Studio, Team Work & Work Admin, Settings Hub, Communications, and Audit/Activity Logs.",
                        Route: "/admin/administration",
                        IconClass: "bi-sliders",
                        RequiredAccess: "Admin Portal + Settings / IAM / Department permissions",
                        EstimatedMinutes: "8 min",
                        Tags: ["departments", "supervisors", "events", "admin chat", "admin helpdesk", "organisation iam", "template centre", "onboarding wizard", "enterprise settings", "theme studio", "team work", "work admin", "settings", "communications", "audit logs", "activity logs"],
                        WhatItIs: "The structural, security, branding, productivity, communication, and compliance backbone of your organisation inside the Admin Portal.",
                        HowItWorks: "Organisation structure (Departments, Teams, Supervisors) defines reporting lines. Organisation IAM (/admin/administration) assigns granular resource permissions and department access scopes to Admin users. Settings (/admin/settings) centralizes operational rules (Work Plans, Leave Accrual/Carry-Forward, Handover Rules, Document Types, Slogans, Projects). Communications configures email/SMS/push providers and approval templates, while Audit & Activity Logs record every administrative mutation.",
                        TabsAndSubViews:
                        [
                            new("Departments & Org Structure", "/admin/my/workspace/organisation", "OrganisationSummaryTab, OrganisationStructureTab (interactive OrgTreeNode), OrganisationGroupsTab, and OrganisationTeamsTab.", "Build department hierarchy; manage sub-teams and unit heads."),
                            new("Supervisors", "/admin/hr/supervisors", "Assign and update reporting supervisors for employees and departments.", "Map supervisors so leave/attendance/OT approvals route accurately."),
                            new("Events", "/admin/hr/events", "Create organisational holidays, company events, and announcements displayed on employee dashboards.", "Publish events and public holidays."),
                            new("Admin Chat & Admin Helpdesk", "/admin/chat & /admin/helpdesk", "Organisation-level chat and internal HR/IT helpdesk queue for responding to staff tickets.", "Respond to staff messages and resolve internal tickets."),
                            new("Organisation IAM", "/admin/administration", "Manage organisation roles, granular permissions, and department/unit access scopes.", "Grant least-privilege Admin access per module and department."),
                            new("Template Centre & Onboarding Wizard", "/admin/administration/templates & /admin/onboarding/wizard", "Apply reusable industry templates and walk through guided organisation setup.", "Seed policies/templates; run guided onboarding checklist."),
                            new("Enterprise Settings & Theme Studio", "/admin/settings/enterprise & /admin/settings/theme-studio", "Toggle Simplified SME vs. Enterprise features, ERP integration visibility, and customize organisation brand colors/logos.", "Tailor modules and visual branding."),
                            new("Team Work & Work/Performance Admin", "/admin/work-management/team & /admin/work-management/admin", "Manage team projects/tasks/approvals (TeamWorkPage) and configure performance cycles/rubrics (WorkManagementAdminPage).", "Assign team work; configure performance appraisals."),
                            new("Settings Hub", "/admin/settings", "Central hub for Working Hours, Work Templates/Plans/Segments, Leave Accrual/Carry-Forward/Flow, Handover Rules, Document Types, Projects, and Slogans.", "Configure all operational HR & attendance policies."),
                            new("Communications", "/admin/settings/communications", "CommunicationHubSettings, CommunicationProviderSetup (SMTP/SMS), and CommunicationApprovals.", "Configure outbound email/SMS providers and message templates."),
                            new("Audit Logs & Activity Logs", "/admin/settings/audit-logs & /admin/settings/activity-logs", "Inspect organisation-scoped immutable security audit records and user activity streams.", "Filter by actor, entity, and date for compliance audits.")
                        ],
                        KeyCapabilities:
                        [
                            "Interactive visual Organisation Tree and supervisor mapping",
                            "Granular Organisation IAM with department-level access scoping",
                            "Live Theme Studio branding and SME/Enterprise feature toggles",
                            "Full Work Management & Performance administration plus Audit/Activity compliance logs"
                        ],
                        Steps:
                        [
                            new(1, "Build Organisation Structure & Supervisors", "Configure Departments (/admin/my/workspace/organisation), assign Supervisors (/admin/hr/supervisors), and add public holidays/events (/admin/hr/events)."),
                            new(2, "Configure Operational Rules in Settings", "Open Administration -> Settings (/admin/settings) to set Working Hours, Work Plan Templates, Leave Accrual/Carry-Forward, Handover Rules, and Document Types."),
                            new(3, "Configure IAM & Branding", "Assign HR/Finance/Supervisor roles and department scopes in Organisation IAM (/admin/administration), and apply brand colors/logos in Theme Studio (/admin/settings/theme-studio)."),
                            new(4, "Configure Communications & Monitor Logs", "Set up outbound providers in Communications (/admin/settings/communications) and periodically review Audit Logs (/admin/settings/audit-logs).")
                        ],
                        Screenshots:
                        [
                            new("admin-iam", "Organisation IAM & Access Governance", "Manage organisation roles, resource permissions, and scoped user access.", $"{ImgBase}/admin-iam.png", "/admin/administration", ["Role & permission matrix", "Scoped department access", "Security governance controls"]),
                            new("admin-settings", "Admin Settings Hub", "Central configuration hub for operational HR, attendance, and leave settings.", $"{ImgBase}/admin/settings", "/admin/settings", ["Configuration categories", "Workplan & leave rule links", "Enterprise & theme studio entry points"])
                        ],
                        RelatedTasks:
                        [
                            new("Platform IAM & Provisioning (SuperAdmin)", "Upstream", "Global IAM policies and solution packs managed by platform operators.", "superadmin", "super-iam-provisioning", "/platform/administration")
                        ],
                        Callouts:
                        [
                            new("important", "Department Scoping", "Always pair Admin roles with explicit department/unit scopes in Organisation IAM so managers only view and approve staff within their authorized span of control.")
                        ]
                    )
                ]
            ),
            .. AdminHowToPlaybooks.BuildPeopleAndTimeSections(),
            .. AdminFinanceDocsPlaybooks.BuildDocsProjectsPoliciesPayrollSections()
        ]
    );
}
