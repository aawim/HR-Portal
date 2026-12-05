using HRM.UserGuide.Models;

namespace HRM.UserGuide.Data;

internal static class AdminHowToPlaybooks
{
    private const string ImgBase = "_content/HRM.UserGuide/screenshots";

    public static IReadOnlyList<GuideSection> BuildPeopleAndTimeSections() =>
    [
        new GuideSection(
            Id: "admin-sop-people-org",
            Title: "Step-by-Step Playbooks: Staff, Positions, Org, Transfers & Offboarding",
            IconClass: "bi-journal-check",
            Description: "Detailed, click-by-click operational playbooks for onboarding staff, assigning positions, transfers, offboarding, and building departments, teams, and groups.",
            Articles:
            [
                new GuideArticle(
                    Id: "sop-adding-staff",
                    Title: "How to Add / Onboard Staff (Single & Bulk Upload)",
                    Summary: "Complete step-by-step procedure for creating an Individual record, onboarding a new employee, importing batches via Excel Bulk Upload, and completing all required profile tabs.",
                    Route: "/admin/hr/staff/manage",
                    IconClass: "bi-person-plus-fill",
                    RequiredAccess: "Admin Portal + Staff Management Create Permission",
                    EstimatedMinutes: "6 min",
                    Tags: ["add staff", "onboard", "new employee", "individual", "bulk upload", "excel import", "enrollment number"],
                    WhatItIs: "The step-by-step procedure for bringing a new person into PeopleAxis as an active employee so they can sign in with eFaas, record attendance, apply for leave, and receive payroll.",
                    HowItWorks: "In PeopleAxis, an employee is composed of (1) an Individual identity record (National ID / Passport, full name, DOB, contact, address, photo) and (2) an active Job/Position Assignment inside an Organisation. Creating the Individual alone does NOT grant Online Portal access—attaching an active Job Assignment activates their employment.",
                    Prerequisites:
                    [
                        new("Department & Team Created", "Prerequisite", "Create the employee's target Department/Team first.", "admin", "sop-departments-teams-groups", "/admin/my/workspace/organisation"),
                        new("Position Created in Pay Frameworks", "Prerequisite", "Ensure the Position exists under SuperAdmin -> Pay Frameworks.", "superadmin", "sop-pay-framework-positions", "/superadmin/positions"),
                        new("Work Plan Template & Leave Types Ready", "Prerequisite", "Ensure shift templates and leave types exist so you can assign them immediately after onboarding.", "admin", "sop-create-assign-shifts", "/admin/settings")
                    ],
                    TabsAndSubViews:
                    [
                        new("Add New Individual", "Staff Management -> Add Staff", "Captures core personal identity (National ID, full name, gender, DOB, email, mobile, photo).", "Create the base person record."),
                        new("Add New Job Grid", "Onboarding Step 2", "Links the Individual to Organisation, Department, Position, Job Type, Supervisor, Start Date, and Enrollment Number.", "Activate the employee's employment."),
                        new("Employee Bulk Upload", "Staff Management -> Bulk Upload", "Excel template uploader for onboarding dozens/hundreds of employees in one validated batch.", "Download template; fill columns; validate; import."),
                        new("Staff Profile Tabs", "Post-Onboarding Tabs", "Contact, Emergency Contacts, Address, Bank Accounts, Schedules, Leave Types, Documents, Permissions.", "Complete mandatory payroll & attendance details.")
                    ],
                    FieldGuide:
                    [
                        new("National ID / ID Number", "Employee's eFaas / Government ID", "Must match the employee's eFaas identity exactly so Enterprise SSO resolves their active employment on sign-in."),
                        new("Biometric Enrollment Number", "Physical Attendance Device ID", "Links biometric punches from Edge Agents to this staff profile."),
                        new("Bank Account", "Staff Profile -> Bank Accounts Tab", "Required before monthly Payroll can include the employee in bank transfer exports.")
                    ],
                    KeyCapabilities:
                    [
                        "Single-employee guided onboarding (Individual + Job Assignment)",
                        "Validated Excel Bulk Upload for mass onboarding",
                        "Complete post-onboarding checklist (Schedule, Leave Types, Bank Account, Contract)"
                    ],
                    Steps:
                    [
                        new(1, "Open Staff Management", "Navigate to Admin Portal -> People & HR -> Staff (/admin/hr/staff/manage)."),
                        new(2, "Create the Individual Record", "Click Add Staff (or Add New Individual). Enter the employee's National ID / ID Number (exact match for eFaas), Full Name, Date of Birth, Gender, Email, and Mobile Number. Upload a profile photo if available and save.", "If the person previously worked at your organisation or applied via Recruitment, search for their existing Individual record instead of creating a duplicate."),
                        new(3, "Attach the Active Job Assignment", "In the Add New Job step, select the Department/Team, Position (from Pay Frameworks), Job Type (e.g., Permanent/Contract), Work Type (Office/Remote/Geo), Reporting Supervisor, and Employment Start Date. Save to activate employment."),
                        new(4, "Add Biometric Enrollment Number", "Enter the employee's biometric device enrollment number (or configure it in Staff Enrollment Numbers) so physical clock punches match their profile."),
                        new(5, "Assign Work Schedule & Leave Types", "Open the new employee's profile -> Schedules tab to assign their Work Plan Template, then open the Leave Types tab to assign their entitled leave types."),
                        new(6, "Add Bank Account & Emergency Contacts", "Open the Bank Accounts tab and enter their salary bank account details (mandatory for Payroll). Add Emergency Contacts and Residential Address in their respective tabs."),
                        new(7, "Upload / Issue Position Contract", "Open the Documents tab to attach or generate their Position Contract so the employee can digitally sign it from /online/documents?tab=contracts."),
                        new(8, "Alternative: Bulk Upload Multiple Staff", "For batch onboarding, click Employee Bulk Upload, download the official Excel template, populate all required columns, upload the file, resolve any highlighted row validation errors, and click Commit Import.")
                    ],
                    Screenshots:
                    [
                        new("admin-staff", "Staff Management & Onboarding", "Directory, Add Staff, Bulk Upload, and 10+ staff profile tabs.", $"{ImgBase}/admin-staff.png", "/admin/hr/staff/manage", ["Add Staff & Bulk Upload actions", "Search & Active/Former filters", "Tabbed 360 employee profile"])
                    ],
                    RelatedTasks:
                    [
                        new("Assigning a Position to Staff", "Next Step", "Detailed steps for changing, promoting, or managing Position assignments.", "admin", "sop-assigning-position", "/admin/hr/staff/manage"),
                        new("Assigning Shifts & Work Plans", "Next Step", "Attach a Work Plan Template or Duty Roster so attendance calculates properly.", "admin", "sop-create-assign-shifts", "/admin/hr/work-planning/duty-roster")
                    ],
                    Callouts:
                    [
                        new("important", "eFaas Sign-In Matching", "If a newly added employee sees 'No active employment found' after eFaas login, verify that their National ID matches eFaas exactly and their Job Assignment Start Date is today or earlier with an Active status.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-assigning-position",
                    Title: "How to Assign a Position to Staff (Initial, Promotion & Re-Assignment)",
                    Summary: "Step-by-step guide to assigning a Pay Framework Position to an employee, updating allowances/salary inheritance, managing Job History, and generating a Position Contract.",
                    Route: "/admin/hr/staff/manage",
                    IconClass: "bi-briefcase-fill",
                    RequiredAccess: "Admin Portal + Staff / Positions Permission",
                    EstimatedMinutes: "5 min",
                    Tags: ["assign position", "promotion", "job assignment", "position history", "position contract", "salary", "pay framework"],
                    WhatItIs: "The process of binding an employee to an official Position from Pay Frameworks—whether during initial onboarding, a promotion, an acting appointment, or a role change.",
                    HowItWorks: "Every Position in SuperAdmin -> Pay Frameworks carries a Classification, Rank, Basic Salary, and Position Allowances. When you assign that Position to a staff member under their Positions / Job History tab, PeopleAxis records the effective date, closes any superseded position cleanly (preserving Job History), updates their active pay baseline for the next Payroll run, and enables Position Contract generation.",
                    Prerequisites:
                    [
                        new("Position & Allowances Configured", "Prerequisite", "The Position must already exist in SuperAdmin -> Pay Frameworks (/superadmin/positions).", "superadmin", "sop-pay-framework-positions", "/superadmin/positions")
                    ],
                    TabsAndSubViews:
                    [
                        new("Staff Positions Tab", "Staff Profile -> Positions", "Displays current active position(s), classification, rank, effective date, and Add/Change Position actions.", "Assign new position; promote; set effective date."),
                        new("Staff Job History Tab", "Staff Profile -> Job History", "Chronological audit trail of every past and current position held by the employee.", "Audit promotions, transfers, and historical dates."),
                        new("Staff Documents Tab (Contracts)", "Staff Profile -> Documents", "Stores and tracks the employee's digitally signed Position Contract.", "Generate/upload contract for employee signature.")
                    ],
                    KeyCapabilities:
                    [
                        "Automatic inheritance of Basic Pay, Classification, Rank, and Position Allowances",
                        "Non-destructive Job History tracking for promotions and role changes",
                        "Seamless handoff to Position Contract signing in Online Portal"
                    ],
                    Steps:
                    [
                        new(1, "Locate the Employee", "Open Admin -> People & HR -> Staff (/admin/hr/staff/manage), search for the employee, and open their Staff Profile."),
                        new(2, "Open the Positions Tab", "Click the Positions tab (or Job History tab) to view their current active Position assignment."),
                        new(3, "Assign or Change Position", "Click Assign Position (or Add New Job). Select the target Position from the Pay Frameworks dropdown, choose the Department/Unit, Job Type, Supervisor, and Effective Date."),
                        new(4, "Verify Inherited Pay & Allowances", "Review the inherited Basic Salary and Position Allowances. If the employee has additional personal allowances, add them in Finance & Payroll -> Allowances & Deductions (/admin/payroll/finance)."),
                        new(5, "Close Previous Position (For Promotions/Role Changes)", "If replacing an existing role, confirm the previous position's End Date is set to the day before the new Effective Date so there is no overlapping active payroll double-count."),
                        new(6, "Issue Position Contract", "Open the Documents tab (or Document Centre) to issue the new Position Contract; the employee can sign it immediately under /online/documents?tab=contracts.")
                    ],
                    Screenshots:
                    [
                        new("admin-staff", "Staff Profile — Positions & Job History", "Assign positions and inspect full historical job progression.", $"{ImgBase}/admin-staff.png", "/admin/hr/staff/manage", ["Staff profile selection", "Positions & Job History tabs", "Active job status"])
                    ],
                    RelatedTasks:
                    [
                        new("Creating Positions in Pay Frameworks", "Prerequisite", "How to create the Position if it is missing from the dropdown.", "superadmin", "sop-pay-framework-positions", "/superadmin/positions"),
                        new("Running Payroll", "Downstream", "How the newly assigned Position's salary and allowances flow into monthly Payroll.", "admin", "sop-payroll-detailed", "/admin/payroll/payroll")
                    ],
                    Callouts:
                    [
                        new("warning", "Avoid Overlapping Active Positions", "When promoting a staff member, always end the previous position on the day prior to the new position's effective date so Payroll pro-rates cleanly without double-paying.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-staff-transfer",
                    Title: "How to Process a Staff Transfer",
                    Summary: "Step-by-step procedure for initiating, approving, and executing internal or inter-departmental staff transfers, updating supervisors/schedules, and printing the official Transfer Letter.",
                    Route: "/admin/hr/staff-transfers",
                    IconClass: "bi-arrow-left-right",
                    RequiredAccess: "Admin Portal + Transfers Permission",
                    EstimatedMinutes: "5 min",
                    Tags: ["transfer", "staff transfer", "department transfer", "relocation", "transfer letter", "printable"],
                    WhatItIs: "The controlled workflow for moving an active employee from one Department, Team, Location, or Position to another while preserving continuous service and full audit history.",
                    HowItWorks: "Transfers can be initiated either by the employee (/online/staff-transfers) or directly by HR (/admin/hr/staff-transfers). Once approved by the releasing and receiving department heads / HR, applying the transfer updates the employee's active Department, Supervisor, and optional Position/Work Plan on the effective date, records the move in Job History, and generates a printable Transfer Letter (StaffTransferPrintableView).",
                    Prerequisites:
                    [
                        new("Destination Department & Supervisor Ready", "Prerequisite", "Confirm the receiving Department/Team and Supervisor exist.", "admin", "sop-departments-teams-groups", "/admin/my/workspace/organisation")
                    ],
                    TabsAndSubViews:
                    [
                        new("Transfer Requests Queue", "/admin/hr/staff-transfers", "Lists all Pending, Approved, Completed, and Rejected staff transfer requests.", "Filter by status/department; initiate new transfer."),
                        new("Transfer Printable View", "Inside Transfer Record", "StaffTransferPrintableView generates an official formatted transfer order/letter.", "Print or save PDF for employee and personnel file.")
                    ],
                    KeyCapabilities:
                    [
                        "Employee-initiated and HR-initiated transfer workflows",
                        "Automatic update of Department, Supervisor, and Job History upon effective date",
                        "Official printable Staff Transfer Letter"
                    ],
                    Steps:
                    [
                        new(1, "Open Staff Transfers", "Navigate to Admin -> People & HR -> Transfers (/admin/hr/staff-transfers)."),
                        new(2, "Review Incoming Request or Create New Transfer", "Select a pending employee-submitted transfer request, or click New Transfer to initiate an administrative transfer."),
                        new(3, "Specify Destination Details", "Select the Employee, Destination Department/Team, new Reporting Supervisor, new Position (if changing roles), Effective Transfer Date, and Reason/Remarks."),
                        new(4, "Approve & Execute Transfer", "Route through required approvals and click Approve / Execute Transfer. PeopleAxis updates the employee's department and records the transition in Job History."),
                        new(5, "Update Shift / Roster & Print Transfer Letter", "If the destination unit uses a different shift pattern, update the employee's Work Plan/Duty Roster. Click Print Transfer Letter to generate the official record.")
                    ],
                    Screenshots:
                    [
                        new("admin-requests", "Approvals & Transfer Queue", "Review and approve pending transfer workflows.", $"{ImgBase}/admin-requests.png", "/admin/hr/staff-transfers", ["Status filters", "Approval history", "Printable transfer letter action"])
                    ],
                    RelatedTasks:
                    [
                        new("Update Assigned Shift / Work Plan", "Next Step", "Reassign shift schedule if the new department operates different working hours.", "admin", "sop-create-assign-shifts", "/admin/hr/work-planning/duty-roster")
                    ],
                    Callouts:
                    [
                        new("tip", "Leave & Service Continuity", "Internal transfers preserve the employee's leave balances, tenure, and historical attendance/payslip records seamlessly.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-offboarding",
                    Title: "How to Offboard Staff (Separation, Asset Clearance & Former Staff)",
                    Summary: "Complete offboarding checklist: processing resignation/separation, printing Asset & Item Clearance sheets, finalizing final payroll/leave encashment, ending the position, and archiving to Former Staff.",
                    Route: "/admin/hr/staff/manage",
                    IconClass: "bi-box-arrow-right",
                    RequiredAccess: "Admin Portal + Separations / Staff / Assets Permissions",
                    EstimatedMinutes: "6 min",
                    Tags: ["offboarding", "separation", "resignation", "termination", "exit clearance", "asset clearance", "former staff", "final settlement"],
                    WhatItIs: "The controlled end-of-employment procedure ensuring all company assets are returned, final salary/leave settlements are calculated, system access is revoked cleanly, and historical records are preserved under Former Staff.",
                    HowItWorks: "An employee submits a resignation via /online/staff-separation (or HR initiates separation in StaffSeparationManagementPage). HR coordinates clearance across Items & Assets (StaffItemClearancePrintableView), Goods Loans, and Payroll final settlement. Setting the Position End Date transitions the employee automatically into Former Staff, immediately revoking active Online/Admin portal access while keeping all historical records intact for audits.",
                    TabsAndSubViews:
                    [
                        new("Staff Separation Management", "StaffSeparationManagementPage", "Tracks resignation/separation requests, notice period, last working day, and exit approval stages.", "Approve separation; record exit reason & last working day."),
                        new("Asset & Item Clearance Sheet", "/admin/hr/items (Assets)", "StaffItemClearancePrintableView lists every asset assigned to the departing employee for signed return confirmation.", "Mark assets returned; print signed clearance certificate."),
                        new("Former Staff Archive", "/admin/hr/staff/manage (Former Staff)", "FormerStaff & FormerStaffRecord views for read-only compliance inspection and historical attendance/payroll lookup.", "Filter former staff; view historical profile.")
                    ],
                    KeyCapabilities:
                    [
                        "Structured resignation and exit-clearance tracking",
                        "Printable Asset & Item Clearance verification",
                        "Automatic access revocation upon position end date with full Former Staff preservation"
                    ],
                    Steps:
                    [
                        new(1, "Initiate or Review Separation", "Open the employee's pending resignation request (submitted from /online/staff-separation) or initiate a separation record in HR Separations. Confirm the Separation Type (Resignation, Retirement, Contract End, Termination) and Last Working Day."),
                        new(2, "Complete Asset & Item Clearance", "Open Assets & Records -> Items & Assets (/admin/hr/items), check all hardware assigned to the employee, collect and mark each asset Returned, and print the Staff Item Clearance sheet."),
                        new(3, "Check Outstanding Goods Loans & Leave Balance", "Review Finance & Payroll -> Goods Loans (/admin/goods-loans) for any unpaid loan balance, and check Leave Management for unused annual leave encashment or excess leave recovery."),
                        new(4, "Process Final Settlement in Payroll", "Include pro-rated final salary, leave encashment, and any loan/clearance deductions in the employee's final Payroll run (/admin/payroll/payroll)."),
                        new(5, "End Active Position & Revoke Portal Access", "In Staff Management (/admin/hr/staff/manage), set the Position End Date to the Last Working Day. If the user had Admin/Developer/SuperAdmin portal access, revoke those flags in SuperAdmin -> Portal Access (/superadmin/portal-access)."),
                        new(6, "Verify Former Staff Archive", "Confirm the employee now appears under the Former Staff filter and can no longer access active employee modules.")
                    ],
                    Screenshots:
                    [
                        new("admin-items", "Asset Return & Exit Clearance", "Verify all assigned equipment is returned before closing employment.", $"{ImgBase}/admin-items.png", "/admin/hr/items", ["Assigned assets register", "Return status update", "Printable clearance sheet"])
                    ],
                    RelatedTasks:
                    [
                        new("Revoke Portal Access (SuperAdmin)", "Next Step", "Ensure elevated Admin/Developer/SuperAdmin portal access is removed.", "superadmin", "super-portal-access-staff-roles", "/superadmin/portal-access")
                    ],
                    Callouts:
                    [
                        new("warning", "Never Hard-Delete Departed Staff", "Always offboard by completing Separation and ending the Position—never delete database records, as payroll, tax, and audit compliance require permanent Former Staff history.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-departments-teams-groups",
                    Title: "How to Create Departments, Teams, Sub-Teams & Staff Groups",
                    Summary: "Step-by-step instructions for building your hierarchical Organisation Tree (Departments & Units), creating Teams & Sub-Teams, assigning Supervisors, and organizing cross-functional Staff Groups.",
                    Route: "/admin/my/workspace/organisation",
                    IconClass: "bi-buildings",
                    RequiredAccess: "Admin Portal + Departments / Staff Groups Permissions",
                    EstimatedMinutes: "6 min",
                    Tags: ["department", "create department", "org tree", "organisation structure", "team", "sub-team", "staff groups", "groups", "supervisors"],
                    WhatItIs: "The structural hierarchy of your organisation. Departments & Units define formal reporting and budget boundaries; Teams & Sub-Teams organize operational work and projects; Staff Groups cluster employees across departments for shifts, policies, or communications.",
                    HowItWorks: "Departments form a parent-child tree (OrgTreeNode) inside Organisation -> Departments (/admin/my/workspace/organisation). Each Department can contain Teams and Sub-Teams. Separately, Staff Groups (/admin/hr/staff-groups) allow many-to-many grouping across departments (for example, 'Emergency Response Team' or 'Shift Group B') without changing anyone's official department.",
                    TabsAndSubViews:
                    [
                        new("Organisation Summary Tab", "/admin/my/workspace/organisation", "High-level headcount, department count, and team directory summary.", "Review org health."),
                        new("Organisation Structure Tab (Org Tree)", "/admin/my/workspace/organisation", "Interactive parent-child tree (OrgTreeNode) for creating Divisions, Departments, Sections, and Units.", "Add root/child departments; edit names/codes; assign department heads."),
                        new("Organisation Teams & Sub-Teams Tab", "/admin/my/workspace/organisation", "OrganisationTeamsTab & SubTeamManagement: create operational teams, assign team leads, and add members.", "Create teams & sub-teams; manage team membership."),
                        new("Supervisors", "/admin/hr/supervisors", "Assign formal reporting supervisors to departments and individual staff.", "Map approval hierarchy."),
                        new("Staff Groups", "/admin/hr/staff-groups", "StaffGroupsManagementPage: create cross-departmental groups and assign/remove members.", "Create functional groups; bulk-add staff.")
                    ],
                    KeyCapabilities:
                    [
                        "Unlimited parent-child Department/Division/Unit tree",
                        "Operational Teams & Sub-Teams with Team Leads and Project integration",
                        "Cross-departmental Staff Groups for rosters, notifications, and policies"
                    ],
                    Steps:
                    [
                        new(1, "Create Departments in the Organisation Tree", "Open Admin -> Organisation -> Departments (/admin/my/workspace/organisation) and switch to the Structure tab. Click Add Department (or click '+' on a parent division to add a child unit), enter Name, Code, and Department Head, then Save."),
                        new(2, "Create Teams & Sub-Teams", "Switch to the Teams tab (OrganisationTeamsTab). Click Create Team, bind it to its parent Department, assign a Team Lead, and add members. Use Sub-Team Management to divide large teams into specialized squads."),
                        new(3, "Assign Supervisors", "Open Organisation -> Supervisors (/admin/hr/supervisors) to map reporting supervisors to departments/staff so Leave, Attendance, and OT workflows route to the right approver."),
                        new(4, "Create Staff Groups", "Open People & HR -> Staff Groups (/admin/hr/staff-groups). Click New Group, enter Group Name and Description, save, and then add staff members from any department.")
                    ],
                    Screenshots:
                    [
                        new("admin-workspace", "Organisation Structure & Teams Workspace", "Manage departments, org tree, teams, and supervisor mapping.", $"{ImgBase}/admin-workspace.png", "/admin/my/workspace/organisation", ["Organisation tab navigation", "Department hierarchy & teams", "Member & lead assignment"])
                    ],
                    RelatedTasks:
                    [
                        new("Create Projects & Tasks for Teams", "Next Step", "Once Teams exist, create Team Projects and assign Tasks.", "admin", "sop-projects-tasks", "/admin/settings/projects"),
                        new("Configure Department-Scoped IAM", "Next Step", "Restrict HR/Manager admins to specific Departments in Organisation IAM.", "admin", "admin-iam-settings-governance", "/admin/administration")
                    ],
                    Callouts:
                    [
                        new("tip", "Departments vs. Staff Groups", "An employee belongs to ONE official Department (for reporting & payroll budgets) but can belong to MANY Staff Groups (for shift pools, committees, or announcements).")
                    ]
                )
            ]
        ),
        new GuideSection(
            Id: "admin-sop-time-leave-geo",
            Title: "Step-by-Step Playbooks: Shifts, Time Change, Remote/Geo & Leave",
            IconClass: "bi-clock-history",
            Description: "Detailed click-by-click playbooks for creating/assigning shifts, processing time changes, enabling remote/online/geo clocking, adding/assigning leave types, and configuring leave policies.",
            Articles:
            [
                new GuideArticle(
                    Id: "sop-create-assign-shifts",
                    Title: "How to Create Shifts, Work Plan Templates & Assign Shifts to Staff",
                    Summary: "Complete guide to creating Working Hours, Shift Segments, Work Plan Templates, Manual Assignments, and Duty Rosters—and assigning them to individual staff or teams.",
                    Route: "/admin/hr/work-planning/duty-roster",
                    IconClass: "bi-calendar2-week",
                    RequiredAccess: "Admin Portal + Settings / Duty Roster / Staff Schedules Permissions",
                    EstimatedMinutes: "7 min",
                    Tags: ["create shift", "assign shift", "work plan", "work template", "segments", "working hours", "duty roster", "manual assignment", "schedule"],
                    WhatItIs: "The complete shift and schedule management lifecycle in PeopleAxis: defining reusable time blocks (Working Hours & Segments), bundling them into Work Plan Templates, and assigning them either via fixed Staff Schedules or rotating monthly Duty Rosters.",
                    HowItWorks: "PeopleAxis supports two scheduling modes: (1) Standard/Template Work Plans (configured in Admin -> Settings -> Work Templates / Work Plans and assigned on each employee's Schedules tab using AssignTemplateDrawer or ManualAssignmentDrawer); (2) Rotating Duty Rosters (created in Duty Roster at /admin/hr/work-planning/duty-roster for shift-based operations like 24/7 security, healthcare, or hospitality). Attendance matching automatically uses whichever published schedule is active on each calendar date.",
                    TabsAndSubViews:
                    [
                        new("Working Hours & Segments", "Admin -> Settings -> Workplan", "WorkingHoursSettings & Segments: define individual shift blocks (e.g., Morning 08:00-16:00, Evening 16:00-00:00, Night 00:00-08:00), break durations, and grace periods.", "Create shift segments and grace-period rules."),
                        new("Work Template Management", "Admin -> Settings -> Work Templates", "WorkTemplateEditorPanel (General, Schedule, Segments, Rules tabs): assemble weekly patterns (e.g., Sun-Thu Office 08:00-16:00, Fri-Sat Off).", "Build reusable weekly schedule templates."),
                        new("Work Plan & Manual Assignment", "Staff Profile -> Schedules Tab", "AssignTemplateDrawer & ManualAssignmentDrawer: attach a Work Template or custom date-range schedule directly to an employee.", "Assign, update, or remove a staff member's schedule."),
                        new("Duty Roster Admin", "/admin/hr/work-planning/duty-roster", "CreateRoster, ScheduleManagerDraft, ScheduleManagerPolicies, and ScheduleManagerReviews for rotating monthly shift grids.", "Draft monthly shifts; validate rest-day rules; publish to staff.")
                    ],
                    KeyCapabilities:
                    [
                        "Reusable Shift Segments and weekly Work Plan Templates",
                        "Per-employee Template Assignment and date-specific Manual Overrides",
                        "Full rotating Duty Roster planner with policy validation and publication"
                    ],
                    Steps:
                    [
                        new(1, "Step 1 (Create Segments): Define Shift Time Blocks", "Open Admin -> Settings (/admin/settings) -> Working Hours / Segments. Create each shift segment (e.g., 'Day Shift 08:00–16:00', 'Evening Shift 14:00–22:00') with start time, end time, break allowance, and late grace minutes."),
                        new(2, "Step 2 (Create Template): Build a Work Plan Template", "Open Work Template Management. Click New Template, fill in General details, map each day of the week to a Segment (or Off-Day) in the Schedule & Segments sections, configure overtime/attendance rules, and Activate the template."),
                        new(3, "Step 3A (Assign Fixed Schedule): Assign Template to Staff", "For standard-schedule staff, open Staff Management (/admin/hr/staff/manage) -> select the employee -> Schedules tab -> click Assign Template (AssignTemplateDrawer), pick the Work Plan Template and Effective From date, and Save."),
                        new(4, "Step 3B (One-Off Override): Manual Assignment", "To override specific dates for an employee without changing their template, open their Schedules tab -> click Manual Assignment (ManualAssignmentDrawer), choose the date range and shift segment, preview the schedule, and Save."),
                        new(5, "Step 3C (Rotating Shifts): Create & Publish a Duty Roster", "For shift-based units, open Time & Attendance -> Duty Roster (/admin/hr/work-planning/duty-roster). Click Create Roster, select the Department/Group and Month, populate shift codes for each employee across dates in ScheduleManagerDraft, run policy checks in ScheduleManagerPolicies, complete review, and click Publish."),
                        new(6, "Verify Employee Visibility", "Published schedules immediately appear on the employee's Home Dashboard (Today's Work Plan card) and /online/duty-roster.")
                    ],
                    Screenshots:
                    [
                        new("admin-duty-roster", "Duty Roster & Shift Assignment", "Draft, review, and publish shift schedules for operational teams.", $"{ImgBase}/admin-duty-roster.png", "/admin/hr/work-planning/duty-roster", ["Shift grid & roster calendar", "Draft & policy review tabs", "Publish roster controls"])
                    ],
                    RelatedTasks:
                    [
                        new("Processing Time Changes", "Related Module", "How to temporarily shift working hours (e.g., Ramadan/seasonal hours or individual requests).", "admin", "sop-time-change", "/admin/my/workspace"),
                        new("Attendance Reconciliation", "Downstream", "How biometric punches match against these assigned shifts.", "admin", "admin-attendance-roster-overtime", "/admin/attendance/manage-attendance")
                    ],
                    Callouts:
                    [
                        new("important", "No Schedule = No Late/OT Calculation", "Always assign a Work Plan Template or Duty Roster to every active employee; otherwise Attendance cannot determine expected check-in/out times or late minutes.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-time-change",
                    Title: "How to Configure & Process Time Changes (Individual & Organisation)",
                    Summary: "Step-by-step guide to applying temporary working-hour changes—both for individual employees (TimeChangeWorkspacePanel) and organisation-wide seasonal schedules (OrganisationTimeChangeWorkspacePanel).",
                    Route: "/admin/my/workspace",
                    IconClass: "bi-clock-history",
                    RequiredAccess: "Admin Portal + Workspace / Schedule Management Permission",
                    EstimatedMinutes: "4 min",
                    Tags: ["timechange", "time change", "temporary working hours", "ramadan hours", "seasonal hours", "schedule change", "flexible hours"],
                    WhatItIs: "The controlled override mechanism for temporarily changing working hours for a specific date range—such as Ramadan working hours, seasonal office hours, or an approved individual flexible-hour arrangement—without permanently editing base Work Plan Templates.",
                    HowItWorks: "PeopleAxis provides two Time Change panels inside Admin My Workspace: (1) Individual Time Change (TimeChangeWorkspacePanel) adjusts start/end times for a single employee over a date range; (2) Organisation Time Change (OrganisationTimeChangeWorkspacePanel) applies temporary working hours across an entire organisation or department. During the active date range, Attendance automatically evaluates punches against the temporary hours and reverts to the normal Work Plan automatically once the end date passes.",
                    TabsAndSubViews:
                    [
                        new("Individual Time Change Panel", "Admin -> My Workspace -> Time Change", "TimeChangeWorkspacePanel: review or apply temporary working-hour adjustments for specific employees.", "Select employee, date range, temporary start/end time, and approve."),
                        new("Organisation Time Change Panel", "Admin -> My Workspace -> Organisation Time Change", "OrganisationTimeChangeWorkspacePanel: apply organisation-wide or department-wide temporary working hours (e.g., Ramadan / public-event hours).", "Set org/department scope, date range, adjusted hours, and publish.")
                    ],
                    KeyCapabilities:
                    [
                        "Non-destructive temporary working-hour overrides",
                        "Automatic reversion to standard Work Plan after end date",
                        "Supports both individual flexible-hour requests and organisation-wide seasonal hours"
                    ],
                    Steps:
                    [
                        new(1, "Choose Scope (Individual vs. Organisation)", "Open Admin -> Workspace -> My Workspace (/admin/my/workspace) and navigate to either Time Change (for one employee) or Organisation Time Change (for an entire unit/organisation)."),
                        new(2, "Define the Effective Period & Adjusted Hours", "Click New Time Change, select the target Employee (or Department/Organisation), enter the Start Date, End Date, new Check-In Time, new Check-Out Time, and Reason (e.g., 'Ramadan Working Hours 09:00–13:00')."),
                        new(3, "Approve & Activate", "Review the affected staff count and conflict preview, then click Save / Approve."),
                        new(4, "Verify Attendance Evaluation", "Open Admin -> Attendance (/admin/attendance/manage-attendance) for a date inside the range to confirm expected shift hours reflect the temporary schedule.")
                    ],
                    Screenshots:
                    [
                        new("admin-workspace", "My Workspace — Time Change Panels", "Apply individual or organisation-wide temporary working hours.", $"{ImgBase}/admin-workspace.png", "/admin/my/workspace", ["Workspace Time Change tabs", "Date range & adjusted hours", "Scope & approval controls"])
                    ],
                    RelatedTasks:
                    [
                        new("Creating & Assigning Shifts", "Related Module", "Permanent base Work Plan Templates that Time Change temporarily overrides.", "admin", "sop-create-assign-shifts", "/admin/hr/work-planning/duty-roster")
                    ],
                    Callouts:
                    [
                        new("tip", "No Cleanup Needed", "Because Time Change is date-bounded, you never have to remember to switch hours back—PeopleAxis automatically restores normal Work Plan hours the day after the End Date.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-remote-online-geo",
                    Title: "How to Assign Remote Login, Online Clocking & Geo-Fenced Work Types",
                    Summary: "Step-by-step guide to configuring Work Types (Office, Remote, Hybrid, Field), drawing GPS Geo-Fence boundaries on the interactive map, enabling Online Time Clocking, and assigning them to staff.",
                    Route: "/superadmin/job-types",
                    IconClass: "bi-geo-alt-fill",
                    RequiredAccess: "SuperAdmin (Work Type & Geo-Fence setup) + Admin (Staff assignment)",
                    EstimatedMinutes: "6 min",
                    Tags: ["remote login", "remote work", "online clocking", "geo", "geofence", "gps", "map", "work type", "time clock", "hybrid"],
                    WhatItIs: "The location-aware attendance and remote-work framework that controls whether an employee must punch at a physical biometric terminal, can clock in/out online from anywhere (Remote Login), or can clock in/out online only when physically inside an approved GPS Geo-Fence polygon/radius.",
                    HowItWorks: "Work Types are configured in WorkTypeManagement (/superadmin/job-types -> Work Types) using the interactive map powered by geo-worktype-map.js. Each Work Type defines: (a) whether Online/Web Clocking (TimeClockCard on /online) is enabled, (b) whether GPS coordinates are required, and (c) the allowed Geo-Fence coordinates and radius (meters). When you assign that Work Type to an employee (in Staff Management), their /online Home Dashboard automatically activates the Time Clock card and enforces GPS boundary validation on every punch.",
                    TabsAndSubViews:
                    [
                        new("Work Type Management & Geo Map", "/superadmin/job-types (Work Types)", "WorkTypeManagement with interactive GPS map: create Office, Remote, Hybrid, or Field Site work types and draw/pin geo-fence zones with radius.", "Create Work Type; enable Online Clocking; set GPS/Geo-Fence coordinates & radius."),
                        new("Staff Profile — Work Type / Job Assignment", "/admin/hr/staff/manage", "Assign the configured Work Type (e.g., Remote, Geo-Fenced Branch, Biometric-Only) to individual staff or groups.", "Bind employee to Remote/Online/Geo work type."),
                        new("Online Time Clock Card", "/online (Employee Home)", "TimeClockCard appears on the employee's dashboard when their Work Type allows Online Clocking, capturing timestamp and GPS coordinates.", "Employee clicks Clock In / Clock Out with live GPS check.")
                    ],
                    FieldGuide:
                    [
                        new("Allow Online / Web Clocking", "Work Type Configuration", "Controls whether the TimeClockCard is enabled on /online for staff assigned to this Work Type."),
                        new("Require Geo-Location / Radius (m)", "Work Type Geo Map", "When enabled, browser GPS must fall within the defined latitude/longitude + radius; out-of-bounds punches are blocked or flagged."),
                        new("Remote (Unrestricted GPS)", "Work Type Configuration", "Enable Online Clocking without a strict geo-fence radius to allow authorized Remote Login clocking from home/off-site.")
                    ],
                    KeyCapabilities:
                    [
                        "Interactive map-based GPS Geo-Fence configuration per branch/site",
                        "Flexible Remote Login / Online Clocking without physical biometric hardware",
                        "Real-time GPS coordinate validation logged on every online clock event"
                    ],
                    Steps:
                    [
                        new(1, "Open Work Type Management", "Navigate to SuperAdmin -> Shared Catalogues -> Job & Work Types (/superadmin/job-types) and open the Work Types tab (WorkTypeManagement)."),
                        new(2, "Create a Remote or Geo-Fenced Work Type", "Click New Work Type. Enter a clear name (e.g., 'Remote Staff — Online Clocking' or 'Male HQ — Geo-Fenced 100m'). Toggle Enable Online Clocking."),
                        new(3, "Configure GPS Geo-Fence (For Geo Work Types)", "If restricting by location, enable Require Geo-Fence, click the location on the interactive map (or enter Latitude & Longitude), set the allowed Radius in meters (e.g., 100m–250m), and Save.", "For fully remote staff working from home, enable Online Clocking and leave Geo-Fence restriction off (or enable GPS logging-only)."),
                        new(4, "Assign the Work Type to Staff", "Open Admin -> People & HR -> Staff (/admin/hr/staff/manage), open the target employee's profile (Edit / Positions tab), select the new Remote or Geo Work Type, and Save."),
                        new(5, "Verify on Employee Online Portal", "Ask the employee to open /online (and allow browser Location permission if Geo-Fenced). Confirm the Time Clock card appears and successfully records a Clock-In event in My Clock Events.")
                    ],
                    Screenshots:
                    [
                        new("online-home", "Online Time Clock Card (Remote & Geo)", "Employees assigned an Online/Geo Work Type clock in directly from their Home Dashboard.", $"{ImgBase}/online-home.png", "/online", ["Live Time Clock card", "Today's Attendance Log", "Status verification"])
                    ],
                    RelatedTasks:
                    [
                        new("Verify Online Clock Events in Admin Attendance", "Downstream", "Inspect GPS-tagged online punches alongside biometric punches.", "admin", "admin-attendance-roster-overtime", "/admin/attendance/manage-attendance")
                    ],
                    Callouts:
                    [
                        new("important", "HTTPS & Browser Location Permission", "Browser Geolocation API requires HTTPS (already enforced in PeopleAxis) and the employee must click 'Allow' when prompted for location access to pass Geo-Fence checks.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-leave-types-assign",
                    Title: "How to Add Leave Types & Assign Leave Types to Staff / Job Types",
                    Summary: "Step-by-step guide to creating new Leave Types (annual entitlement, paid/unpaid, document rules), attaching them to Job Type Leave Sets, and assigning them to individual employees.",
                    Route: "/settings/leaves/types",
                    IconClass: "bi-calendar-plus",
                    RequiredAccess: "Admin Portal + Settings / Leave Management Permission",
                    EstimatedMinutes: "5 min",
                    Tags: ["leave types", "add leave type", "assign leave type", "leave assignment", "job type leave set", "annual leave", "sick leave"],
                    WhatItIs: "The master configuration for every category of leave your organisation offers (Annual, Sick, Family, Maternity, Paternity, Study, No Pay, Hajj, etc.) and how those leave entitlements are granted to employees.",
                    HowItWorks: "First you create Leave Types in Manage Leave Types (/settings/leaves/types) defining annual day quota, whether paid or unpaid, gender restriction (e.g., Maternity), and attachment requirements. Next, you can assign Leave Types in two ways: (1) Automatically by Job Type via JobTypeLeaveSets (/superadmin/job-types), OR (2) Individually on each employee's Staff Profile -> Leave Types tab (LeaveAssignmentManager).",
                    TabsAndSubViews:
                    [
                        new("Manage Leave Types", "/settings/leaves/types", "Create, edit, and activate/deactivate organisational Leave Types with quotas, paid/unpaid flags, and rules.", "Add new Leave Type; set annual days & attachment rules."),
                        new("Job Type Leave Sets", "/superadmin/job-types (Leave Sets)", "JobTypeLeaveSets: bundle standard Leave Types per Job Type (e.g., Permanent staff get Annual + Sick + Family; Interns get Sick + Unpaid).", "Configure default leave packages by Job Type."),
                        new("Staff Leave Assignment Manager", "Staff Profile -> Leave Types Tab", "LeaveAssignmentManager & AvailableLeaveTypes: view, assign, adjust opening balances, or remove Leave Types for a specific employee.", "Assign leave types to individual staff; set custom balances.")
                    ],
                    KeyCapabilities:
                    [
                        "Configurable paid/unpaid, gender-specific, and document-required Leave Types",
                        "Automatic default assignment via Job Type Leave Sets",
                        "Per-employee LeaveAssignmentManager for custom entitlements and opening balances"
                    ],
                    Steps:
                    [
                        new(1, "Open Manage Leave Types", "Navigate to /settings/leaves/types (also reachable from Admin -> Settings -> Leave Types)."),
                        new(2, "Create a New Leave Type", "Click Add Leave Type. Enter Name (e.g., 'Annual Leave', 'Compassionate Leave'), Code, Annual Entitlement Days, Paid/Unpaid flag, Gender restriction (if applicable), Max Consecutive Days, and whether Supporting Documents (e.g., medical certificate) are mandatory. Save."),
                        new(3, "Attach to Job Type Leave Sets (Recommended Default)", "Open SuperAdmin -> Job & Work Types (/superadmin/job-types) -> Job Type Leave Sets and attach the new Leave Type to every Job Type that should inherit it automatically."),
                        new(4, "Assign to Individual Staff", "Open Admin -> People & HR -> Staff (/admin/hr/staff/manage) -> select an employee -> open the Leave Types tab (LeaveAssignmentManager). Select the Leave Type from Available Leave Types, confirm the entitlement/opening balance, and click Assign."),
                        new(5, "Verify in Employee Online Portal", "The assigned Leave Type immediately appears as a Leave Balance card and dropdown option on the employee's /online/leaves page.")
                    ],
                    Screenshots:
                    [
                        new("online-leaves", "Resulting Employee Leave Balances", "Assigned Leave Types appear immediately as balance cards for the employee.", $"{ImgBase}/online-leaves.png", "/online/leaves", ["Entitled vs. Available balance cards", "Leave Type dropdown", "Document upload rules"])
                    ],
                    RelatedTasks:
                    [
                        new("Configure Leave Policies (Accrual & Carry-Forward)", "Next Step", "Define how these Leave Types accrue monthly, carry forward at year-end, and require handovers.", "admin", "sop-leave-policies", "/admin/settings")
                    ],
                    Callouts:
                    [
                        new("tip", "Why Can't an Employee See a Leave Type?", "If an employee says a Leave Type is missing from /online/leaves, open their Staff Profile -> Leave Types tab and verify it is assigned and active for the current leave year.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-leave-policies",
                    Title: "How to Configure Leave Policies (Accrual, Carry-Forward, Leave Flow & Handover Rules)",
                    Summary: "Step-by-step guide to configuring automated monthly Leave Accrual, Year-End Carry-Forward caps, Leave Approval Flows, and mandatory Work Handover rules.",
                    Route: "/admin/settings",
                    IconClass: "bi-sliders2",
                    RequiredAccess: "Admin Portal + Settings Permission",
                    EstimatedMinutes: "5 min",
                    Tags: ["leave policies", "leave accrual", "carry forward", "leave flow", "handover rules", "year end", "pro-rata"],
                    WhatItIs: "The automated policy engine that governs how leave days are earned (Accrual), rolled over between years (Carry-Forward), routed for sign-off (Leave Flow), and covered by colleagues (Handover Rules).",
                    HowItWorks: "Inside Admin -> Settings (/admin/settings), four dedicated policy screens work together: LeaveAccrualSettings calculates monthly/pro-rata accruals; LeaveCarryForwardSettings enforces maximum rollover days and expiry dates at year-end; LeaveFlowSettings configures multi-level leave approval routing; and HandoverRuleSettings enforces when an employee must nominate a colleague and list handover tasks before submitting leave.",
                    TabsAndSubViews:
                    [
                        new("Leave Accrual Settings", "Admin -> Settings -> Leave Accrual", "LeaveAccrualSettings: configure upfront vs. monthly accrual, pro-rata rules for mid-year joiners, and probation waiting periods.", "Configure accrual frequency and eligibility."),
                        new("Leave Carry-Forward Settings", "Admin -> Settings -> Leave Carry Forward", "LeaveCarryForwardSettings: define max days eligible to roll over into the new leave year and optional expiry dates.", "Set rollover caps and run/verify year-end carry-forward."),
                        new("Leave Flow Settings", "Admin -> Settings -> Leave Flow", "LeaveFlowSettings: map approval chains by leave type and duration (e.g., >5 days requires Department Head + HR).", "Configure duration-based approval escalation."),
                        new("Handover Rule Settings", "Admin -> Settings -> Handover Rules", "HandoverRuleSettings: specify which leave types and minimum durations require an accepted Work Handover before supervisor approval.", "Toggle mandatory handover thresholds.")
                    ],
                    KeyCapabilities:
                    [
                        "Automated monthly/annual accrual with probation & pro-rata support",
                        "Configurable year-end carry-forward caps and expiry rules",
                        "Mandatory Work Handover enforcement by leave type and duration"
                    ],
                    Steps:
                    [
                        new(1, "Configure Leave Accrual", "Open Admin -> Settings (/admin/settings) -> Leave Accrual Settings. For each Leave Type, choose Upfront or Monthly Accrual, set probation waiting days if applicable, and Save."),
                        new(2, "Configure Carry-Forward Rules", "Open Leave Carry-Forward Settings. Set whether unused days roll over, enter the Maximum Carry-Forward Days cap (e.g., 10 days), and set any expiry date (e.g., March 31)."),
                        new(3, "Configure Leave Flow Escalation", "Open Leave Flow Settings to define approval steps per Leave Type and day-count threshold."),
                        new(4, "Configure Handover Rules", "Open Handover Rule Settings. Enable mandatory Work Handover for leave types like Annual Leave exceeding your threshold (e.g., >= 3 working days) and Save.")
                    ],
                    Screenshots:
                    [
                        new("admin-settings", "Admin Settings — Leave Policy Suite", "Access Leave Accrual, Carry-Forward, Leave Flow, and Handover Rules.", $"{ImgBase}/admin-settings.png", "/admin/settings", ["Leave policy cards", "Accrual & carry-forward rules", "Handover & flow settings"])
                    ],
                    RelatedTasks:
                    [
                        new("Adding & Assigning Leave Types", "Prerequisite", "Create the Leave Types governed by these policies.", "admin", "sop-leave-types-assign", "/settings/leaves/types"),
                        new("Employment Policies", "Related Module", "Configure broader statutory and commercial employment policies.", "admin", "sop-employment-policies", "/admin/organisation/employment-policies")
                    ],
                    Callouts:
                    [
                        new("note", "Pro-Rata for Mid-Year Joiners", "With Leave Accrual configured, employees onboarded mid-year automatically receive pro-rated Annual Leave rather than a full 12-month grant.")
                    ]
                )
            ]
        )
    ];
}
