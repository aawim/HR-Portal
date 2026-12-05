using HRM.UserGuide.Models;

namespace HRM.UserGuide.Data;

internal static class AdminFinanceDocsPlaybooks
{
    private const string ImgBase = "_content/HRM.UserGuide/screenshots";

    public static IReadOnlyList<GuideSection> BuildDocsProjectsPoliciesPayrollSections() =>
    [
        new GuideSection(
            Id: "admin-sop-docs-projects-payroll",
            Title: "Step-by-Step Playbooks: Documents, Projects, Employment Policies & Payroll",
            IconClass: "bi-file-earmark-check",
            Description: "Granular step-by-step SOPs for Document Centre, Issuing Official Documents & Certificates, Creating Projects & Tasks, Employment Policies, and running Payroll end-to-end.",
            Articles:
            [
                new GuideArticle(
                    Id: "sop-document-centre-issue",
                    Title: "How to Use Document Centre & Issue Official Documents / Certificates",
                    Summary: "Step-by-step guide to creating Document Types, organizing templates and personnel files in Document Centre, issuing Position Contracts, and issuing digitally signed QR-verified Official Documents & Certificates.",
                    Route: "/admin/hr/documents",
                    IconClass: "bi-folder2-open",
                    RequiredAccess: "Admin Portal + Documents / Certificates Permissions",
                    EstimatedMinutes: "6 min",
                    Tags: ["document centre", "document center", "document types", "issue document", "certificates", "qr code", "verify", "contracts", "templates"],
                    WhatItIs: "Your organisation's official document repository and issuance engine—combining the Document Centre (/admin/hr/documents) for Document Types, policies, and contracts with Certificate Management (/admin/hr/certificates) for issuing tamper-evident, QR-verified HR letters and certificates.",
                    HowItWorks: "First, define Document Types (e.g., Position Contract, Warning Letter, Promotion Letter, Medical Certificate, ID Copy) in Organisation Document Types. Next, upload or generate documents linked to staff records in Document Centre (/admin/hr/documents). To issue official verifiable documents (Employment Letters, Salary Certificates, Experience Letters), use Certificates (/admin/hr/certificates): PeopleAxis merges live employee data (Name, ID, Position, Join Date, Salary), stamps the authorised signatory's signature, embeds a unique QR verification token, and delivers the PDF directly to the employee's Online Portal.",
                    Prerequisites:
                    [
                        new("Number Formats Configured", "Recommended", "Configure official reference number sequences (e.g., CERT-2026-0001) in SuperAdmin -> Number Formats.", "superadmin", "super-shared-catalogues-helpdesk", "/superadmin/number-formats"),
                        new("Signatory Digital Signature Saved", "Prerequisite", "Authorised HR/Executive signatories should save their digital signature in /online/signature.", "online", "online-documents-certificates-signature", "/online/signature")
                    ],
                    TabsAndSubViews:
                    [
                        new("Document Types Setup", "Admin -> Settings -> Document Types", "OrganisationDocumentTypes: define categories, retention rules, employee visibility, and expiry tracking.", "Create/edit Document Types."),
                        new("Document Centre", "/admin/hr/documents", "DocumentCentreAdminPanel & DocumentManagementPage: browse, upload, filter, and issue organisational documents and Position Contracts.", "Upload documents; assign to staff; track contract signing status."),
                        new("Certificates & Official Document Issuance", "/admin/hr/certificates", "CertificateAdminPanel & CertificateManagementPage: configure letter/certificate templates, review employee requests, or proactively issue official QR-verified PDFs.", "Approve request or Issue Direct; preview PDF; stamp QR & signature."),
                        new("Public Verification Portal", "/verify/certificate & /verify", "External verification pages where banks/embassies scan the QR code or enter the code to confirm document authenticity.", "Verify issued documents publicly without login.")
                    ],
                    KeyCapabilities:
                    [
                        "Categorized Document Centre with expiry tracking and contract signature status",
                        "One-click direct issuance or request-based issuance of QR-verified HR certificates",
                        "Automatic merge of live employee Position, Salary, and Service dates",
                        "Public cryptographic QR verification at /verify/certificate"
                    ],
                    Steps:
                    [
                        new(1, "Step 1: Create Document Types", "Open Admin -> Settings -> Document Types (or Document Centre -> Types). Add every category you need (e.g., 'Position Contract', 'Appointment Letter', 'Training Certificate', 'ID / Passport') and set whether employees can view/download it in /online/documents."),
                        new(2, "Step 2: Upload & Manage Files in Document Centre", "Open Assets & Records -> Document Centre (/admin/hr/documents). Click Upload / New Document, choose the Document Type, select the target Employee (or Organisation-wide), attach the file or select a contract template, set any Expiry Date, and Save."),
                        new(3, "Step 3: Issue a Position Contract for Digital Signature", "In Document Centre (or Staff Profile -> Documents tab), generate/upload a Position Contract and mark it Requires Employee Signature. The employee is notified and signs it at /online/documents?tab=contracts."),
                        new(4, "Step 4: Issue an Official Verifiable Document / Certificate", "Open Assets & Records -> Certificates (/admin/hr/certificates). Either open a pending employee request (from /online/certificates) OR click Issue Certificate / Document directly."),
                        new(5, "Step 5: Verify Auto-Merged Data & Sign", "Select the Template (e.g., Employment Verification, Salary Certificate), confirm the Addressee (e.g., 'To Bank of Maldives'), preview the auto-filled employee details, select the Authorised Signatory, and click Issue."),
                        new(6, "Step 6: Delivery & QR Verification", "PeopleAxis generates the signed PDF with an embedded QR code and reference number, publishes it to the employee's /online/certificates page, and logs the issuance. Anyone scanning the QR code lands on /verify/certificate/{Token} to verify authenticity.")
                    ],
                    Screenshots:
                    [
                        new("online-documents", "Employee View of Issued Documents & Contracts", "Issued documents and position contracts appear immediately in the employee's My Documents portal.", $"{ImgBase}/online-documents.png", "/admin/hr/documents", ["Documents & Contracts tabs", "Signature status indicator", "Download verified PDF"])
                    ],
                    RelatedTasks:
                    [
                        new("Employee Digital Signature & Certificates (Online)", "Related Module", "How employees save their signature and download issued certificates.", "online", "online-documents-certificates-signature", "/online/certificates")
                    ],
                    Callouts:
                    [
                        new("important", "Revoking an Issued Certificate", "If a certificate was issued with an error, revoke it from /admin/hr/certificates and issue a corrected copy—scanning the revoked QR code will immediately display a Revoked warning.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-projects-tasks",
                    Title: "How to Create Projects, Assign Tasks & Track Team Deliverables",
                    Summary: "Step-by-step playbook for creating Projects in Projects Management Hub & Team Work, breaking work into Tasks, assigning staff, tracking progress in /online/my-work, and evaluating member deliverables.",
                    Route: "/admin/settings/projects",
                    IconClass: "bi-kanban",
                    RequiredAccess: "Admin Portal + Projects / Work Management Permissions",
                    EstimatedMinutes: "6 min",
                    Tags: ["projects", "create project", "tasks", "create task", "work management", "team work", "deliverables", "member evaluation", "my work"],
                    WhatItIs: "PeopleAxis's built-in Work Management & Performance module—allowing managers and admins to create Projects, decompose them into actionable Tasks, assign owners and deadlines, monitor team progress, and feed completed deliverables directly into performance evaluations.",
                    HowItWorks: "Projects can be administered centrally at /admin/settings/projects (ProjectsManagementHub) or operationally inside Team Work & Approvals (/admin/work-management/team) and My Workspace -> Teams. When you create a Project and add Tasks assigned to employees, those tasks appear immediately on each employee's Online Portal -> My Work & Performance (/online/my-work). As staff update progress and submit deliverables, supervisors review/approve them in Team Work and evaluate performance in MemberEvaluationPanel / WorkManagementAdminPage.",
                    Prerequisites:
                    [
                        new("Departments & Teams Created", "Prerequisite", "Create your operational Teams in Organisation -> Departments -> Teams before binding projects to teams.", "admin", "sop-departments-teams-groups", "/admin/my/workspace/organisation")
                    ],
                    TabsAndSubViews:
                    [
                        new("Projects Management Hub", "/admin/settings/projects", "ProjectsManagementHub: organisation-wide directory of projects, budgets, timelines, and status.", "Create, edit, archive, and oversee all projects."),
                        new("Team Work & Approvals", "/admin/work-management/team", "TeamWorkPage with CreateProjectModal, CreateTaskModal, ProjectDetailPanel, TaskDetailModal, Member360Panel, and MemberEvaluationPanel.", "Create team projects/tasks; review submitted work; evaluate team members."),
                        new("Work & Performance Admin", "/admin/work-management/admin", "WorkManagementAdminPage: configure performance review cycles, KPI weights, and appraisal rubrics.", "Launch appraisal cycles; monitor organisation completion."),
                        new("Employee My Work & Performance", "/online/my-work", "Staff-facing workspace where assigned tasks and performance goals appear for daily updates.", "Employees update progress and submit deliverables.")
                    ],
                    KeyCapabilities:
                    [
                        "Full Project -> Task -> Deliverable hierarchy tied directly to Teams and Staff",
                        "Real-time visibility for employees inside /online/my-work",
                        "Integrated Member 360 and Performance Evaluation linked to actual task delivery"
                    ],
                    Steps:
                    [
                        new(1, "Open Projects Hub or Team Work", "Navigate to Admin -> Administration -> Team Work & Approvals (/admin/work-management/team) or /admin/settings/projects."),
                        new(2, "Create a New Project", "Click Create Project (CreateProjectModal). Enter Project Name, Code/Category, Owning Team/Department, Start Date, Target End Date, Priority, and Description, then click Save."),
                        new(3, "Open Project Details & Add Tasks", "Click into the newly created Project (ProjectDetailPanel) and click Add Task (CreateTaskModal)."),
                        new(4, "Configure Task Assignment & Deadlines", "Enter Task Title, clear Deliverables/Acceptance Criteria, Priority, Due Date, and assign one or more Team Members. Click Save."),
                        new(5, "Track Execution & Approve Deliverables", "Assigned staff immediately see the task in /online/my-work and update progress/comments. Review submitted tasks in Team Work & Approvals (/admin/work-management/team) and mark them Approved or Request Revision."),
                        new(6, "Run Member & Performance Evaluations", "Use Member 360 / Member Evaluation panels (and Work & Performance Admin at /admin/work-management/admin) to score employee KPIs based on completed project deliverables.")
                    ],
                    Screenshots:
                    [
                        new("online-my-work", "Employee Task & Deliverable View", "Tasks created by managers appear immediately in the employee's My Work & Performance workspace.", $"{ImgBase}/online-my-work.png", "/online/my-work", ["Assigned tasks & due dates", "Progress update controls", "Performance review link"])
                    ],
                    RelatedTasks:
                    [
                        new("Creating Teams & Sub-Teams", "Prerequisite", "Set up the teams that own projects.", "admin", "sop-departments-teams-groups", "/admin/my/workspace/organisation")
                    ],
                    Callouts:
                    [
                        new("tip", "Clear Acceptance Criteria", "Writing concise deliverable checklists in each Task makes end-of-cycle performance evaluations objective and fast.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-employment-policies",
                    Title: "How to Configure & Simulate Employment Policies",
                    Summary: "Step-by-step guide to creating statutory and commercial Employment Policies, binding rules to employee groups/job types, running what-if Policy Simulations, and verifying compliance.",
                    Route: "/admin/organisation/employment-policies",
                    IconClass: "bi-shield-check",
                    RequiredAccess: "Admin Portal + Payroll / Employment Policies Permission (Enterprise Mode)",
                    EstimatedMinutes: "5 min",
                    Tags: ["employment policies", "statutory compliance", "policy simulation", "overtime cap", "probation", "notice period", "pension", "commercial employment"],
                    WhatItIs: "The configurable rules engine governing statutory labor compliance and commercial HR policies—including working-hour limits, overtime caps, probation rules, notice periods, pension/statutory contributions, and severance/end-of-service formulas.",
                    HowItWorks: "Powered by EmploymentPolicyEngine (IEmploymentPolicyService, IStatutoryComplianceService, IEmploymentPolicySimulationService), Employment Policies let you define structured policy sets scoped by Organisation, Job Type, or Staff Group. Before activating a policy change, you can run a built-in Policy Simulation to preview its exact financial and compliance impact without affecting live payroll.",
                    TabsAndSubViews:
                    [
                        new("Policy Catalog & Editor", "/admin/organisation/employment-policies", "Create, version, and edit employment policies (working hours, overtime caps, notice periods, statutory contributions).", "Author and activate policy versions."),
                        new("Statutory Compliance Tab", "/admin/organisation/employment-policies/compliance", "Monitors workforce compliance against local labor-law thresholds (e.g., max weekly hours, pension enrollment, minimum wage).", "Run compliance checks and resolve flagged exceptions."),
                        new("Policy Simulation Tab", "/admin/organisation/employment-policies/simulation", "What-if simulator to test proposed policy changes against current staff data before publishing.", "Select draft policy; run simulation; inspect projected cost/impact.")
                    ],
                    KeyCapabilities:
                    [
                        "Versioned statutory and commercial employment policy sets",
                        "Automated labor-law compliance validation",
                        "Risk-free Policy Simulation before activating changes"
                    ],
                    Steps:
                    [
                        new(1, "Open Employment Policies", "Navigate to Admin -> Finance & Payroll -> Employment Policies (/admin/organisation/employment-policies).", "If this link is hidden, confirm Simplified SME Mode is disabled in Enterprise Settings (/admin/settings/enterprise)."),
                        new(2, "Create or Clone a Policy Set", "Click New Policy (or clone an existing baseline). Name the policy, set Effective Date, and choose its Scope (Organisation-wide, specific Job Type, or Staff Group)."),
                        new(3, "Configure Policy Rules", "Enter parameters for standard weekly hours, overtime multipliers/caps, probation duration, resignation notice period, and statutory pension/tax rules."),
                        new(4, "Run Policy Simulation", "Switch to the Simulation tab, select your draft policy, and run a simulation to verify the projected payroll and compliance impact across affected employees."),
                        new(5, "Activate & Monitor Compliance", "Click Activate Policy once verified, then periodically check the Statutory Compliance tab to catch any exceptions early.")
                    ],
                    Screenshots:
                    [
                        new("admin-payroll", "Policies Connected to Payroll Engine", "Active Employment Policies automatically enforce statutory and overtime rules during Payroll calculation.", $"{ImgBase}/admin-payroll.png", "/admin/organisation/employment-policies", ["Policy scope & rules", "Compliance validation", "Payroll integration"])
                    ],
                    RelatedTasks:
                    [
                        new("Leave Policies (Accrual & Carry-Forward)", "Related Module", "Configure leave-specific accrual and rollover policies.", "admin", "sop-leave-policies", "/admin/settings"),
                        new("Running Payroll End-to-End", "Downstream", "How active Employment Policies govern statutory deductions and overtime caps in Payroll.", "admin", "sop-payroll-detailed", "/admin/payroll/payroll")
                    ],
                    Callouts:
                    [
                        new("important", "Always Simulate Before Activating", "Running a Policy Simulation before activation prevents unexpected statutory deduction or overtime-cap changes during monthly payroll.")
                    ]
                ),
                new GuideArticle(
                    Id: "sop-payroll-detailed",
                    Title: "How to Run Payroll End-to-End (Detailed 12-Step Playbook)",
                    Summary: "Complete, granular 12-step Payroll SOP covering every pre-payroll check, Allowances & Deductions, Attendance Deductions, Tax Declarations, Period Creation, Worker Calculation, Adjustments, Variance Audit, Finalization, Bank/SAP Export, Budget Bridge, and Payslip Publication.",
                    Route: "/admin/payroll/payroll",
                    IconClass: "bi-cash-coin",
                    RequiredAccess: "Admin Portal + Payroll Administration Permission",
                    EstimatedMinutes: "10 min",
                    Tags: ["payroll", "run payroll", "payroll step by step", "allowances", "deductions", "attendance deductions", "tax declarations", "adjustments", "bank sheet", "sap", "budget bridge", "publish payslips"],
                    WhatItIs: "The complete monthly Payroll execution manual—covering every single step from closing attendance and updating pay components to asynchronous calculation, variance auditing, financial export, budget posting, and publishing employee payslips.",
                    HowItWorks: "For each active employee in a Pay Period, HRM.Payroll.Worker computes: Gross Pay = Basic Salary (from active Position in Pay Frameworks, pro-rated for mid-month joiners/leavers) + Position Allowances + Recurring/One-off Allowances + Approved Overtime + Incentives/Bonuses. Then it subtracts: Attendance/No-Pay Deductions + Recurring/One-off Deductions + Goods Loan Installments + Statutory Pension & Income Tax (per Tax Declarations & Employment Policies) = Net Pay. Finalizing locks the period permanently and unlocks Bank Transfer exports, SAP/ERP journal postings, Budget actuals, and Online Payslips.",
                    Prerequisites:
                    [
                        new("1. Attendance, Uneven Logs, Leave & Overtime Closed", "Prerequisite", "All monthly attendance exceptions, uneven logs, leave approvals, and overtime claims must be finalized first.", "admin", "admin-attendance-roster-overtime", "/admin/attendance/manage-attendance"),
                        new("2. Staff Positions & Bank Accounts Verified", "Prerequisite", "Every active employee must have an active Position (Pay Framework) and valid Bank Account.", "admin", "sop-adding-staff", "/admin/hr/staff/manage"),
                        new("3. Employment Policies Active", "Prerequisite", "Statutory pension, tax, and overtime rules must be active.", "admin", "sop-employment-policies", "/admin/organisation/employment-policies")
                    ],
                    TabsAndSubViews:
                    [
                        new("Allowances & Deductions", "/admin/payroll/finance", "Maintain recurring and one-off allowances/deductions per employee with start/end dates.", "Add/update/expire pay components before calculation."),
                        new("Payroll Periods Grid", "/admin/payroll/payroll", "PayrollPeriodGrid: create monthly pay periods, view run status (Draft, Calculating, Calculated, Finalized, Published).", "Create period; launch calculation; track worker progress."),
                        new("Attendance Deductions Panel", "Inside /admin/payroll/*", "AttendanceDeductionAdminPanel: inspect calculated late, absent, and no-pay leave deductions before locking.", "Verify or waive/adjust approved attendance deductions."),
                        new("Employee Tax Declarations", "Inside /admin/payroll/*", "EmployeeTaxDeclarations: manage income-tax brackets, exemptions, and declarations per staff member.", "Verify tax residency and exemptions."),
                        new("Payroll Adjustments", "Inside /admin/payroll/*", "PayrollAdjustmentsPage: apply controlled one-off arrears, back-pay, or recovery adjustments with audit remarks.", "Add documented one-off adjustments."),
                        new("SAP / Enterprise Integrations Tab", "PayrollSapIntegrationTab & /admin/integrations", "Push finalized payroll accounting journals to SAP S/4HANA, ECC, REST API, or SFTP.", "Validate GL mapping; post journals; verify queue status."),
                        new("Payroll-Budget Bridge", "/admin/budget", "PayrollBudgetBridgePanel: sync finalized payroll actuals against departmental budget lines.", "Compare actual payroll cost vs. budget.")
                    ],
                    FieldGuide:
                    [
                        new("Basic Pay & Position Allowances", "Active Position (SuperAdmin -> Pay Frameworks)", "Automatically pro-rated if the employee joined, transferred, was promoted, or separated mid-month."),
                        new("Goods Loan Installment", "Admin -> Goods Loans (/admin/goods-loans)", "Automatically deducted each pay period until remaining principal reaches zero."),
                        new("Payroll Worker Status", "HRM.Payroll.Worker (Background Service)", "Check Developer -> Application Health (/developer/health) if a payroll calculation remains queued.")
                    ],
                    KeyCapabilities:
                    [
                        "Automated pro-rata calculation for mid-month joiners, promotions, and leavers",
                        "Integrated Attendance Deductions, Overtime, Goods Loans, Incentives, and Tax Declarations",
                        "Full variance audit, bank sheet export, SAP/ERP posting, Budget Bridge, and instant Online Payslips"
                    ],
                    Steps:
                    [
                        new(1, "Step 1: Lock Attendance, Leave & Overtime", "Confirm HR has cleared all Uneven Logs, Attendance Exceptions, Leave Requests, and Overtime Claims for the pay month in Time & Attendance."),
                        new(2, "Step 2: Verify New Hires, Promotions & Separations", "Verify all new hires have active Positions & Bank Accounts, promotions have clean non-overlapping dates, and offboarding staff have final settlement dates set."),
                        new(3, "Step 3: Update Allowances, Deductions, Incentives & Goods Loans", "Open Finance & Payroll -> Allowances & Deductions (/admin/payroll/finance) to enter any new recurring or one-off items. Check Incentives (/admin/compensation/incentives) and Goods Loans (/admin/goods-loans) for active payouts/installments."),
                        new(4, "Step 4: Verify Employee Tax Declarations", "Open Employee Tax Declarations to confirm tax statuses and exemptions are current for any new or changed staff."),
                        new(5, "Step 5: Create the Monthly Payroll Period", "Open Finance & Payroll -> Payroll (/admin/payroll/payroll). Click New Payroll Period, select Year & Month, verify Pay Period Start/End dates and Cutoff Date, and Save."),
                        new(6, "Step 6: Review Attendance Deductions", "Open AttendanceDeductionAdminPanel for the period to inspect automated late, absence, and no-pay leave deductions. Resolve any disputed entries before calculating."),
                        new(7, "Step 7: Trigger Payroll Calculation", "Click Calculate Payroll. HRM.Payroll.Worker processes all active employees asynchronously; refresh until the period status updates to Calculated."),
                        new(8, "Step 8: Apply One-Off Payroll Adjustments (If Needed)", "If arrears, back-pay, or special recoveries are needed, enter them in Payroll Adjustments with mandatory audit remarks and re-run calculation for affected staff."),
                        new(9, "Step 9: Audit Variances & Summary Totals", "Inspect the Payroll Summary and employee-by-employee breakdown: compare Total Gross, Deductions, Statutory Contributions, and Net Pay against the prior month to catch any anomalies."),
                        new(10, "Step 10: Finalize & Lock the Payroll Run", "Once Finance/Management signs off, click Finalize Payroll. This permanently locks the period against edits and writes an immutable Audit Log entry."),
                        new(11, "Step 11: Export Bank Sheets, Post to ERP & Sync Budget", "Download Bank Transfer & Statutory remittance files. If using Enterprise Integrations (/admin/integrations), post payroll journals to SAP/REST/SFTP, and reconcile actuals in Budget (/admin/budget)."),
                        new(12, "Step 12: Publish Employee Payslips", "Click Publish Payslips. Employees immediately receive access to their itemized, printable PDF payslips at /online/payslips.")
                    ],
                    Screenshots:
                    [
                        new("admin-payroll", "Payroll Administration — Full Cycle", "Create periods, run worker calculation, audit variances, finalize, and publish payslips.", $"{ImgBase}/admin-payroll.png", "/admin/payroll/payroll", ["Pay period & calculation controls", "Deductions & variance audit", "Finalize, export & publish actions"])
                    ],
                    RelatedTasks:
                    [
                        new("Employee My Payslips (Online)", "Downstream", "Where employees view and print their payslips immediately after Step 12.", "online", "online-payslips-finance", "/online/payslips"),
                        new("Monitor Payroll Worker Health (Developer)", "Troubleshooting", "Verify HRM.Payroll.Worker health if a calculation stalls.", "developer", "dev-overview-health", "/developer/health")
                    ],
                    Callouts:
                    [
                        new("warning", "Finalization Is Irreversible", "Never click Finalize Payroll until every variance, bank account, and attendance deduction has been verified. Post-finalization corrections must be recorded as documented Payroll Adjustments in the following period.")
                    ]
                )
            ]
        )
    ];
}
