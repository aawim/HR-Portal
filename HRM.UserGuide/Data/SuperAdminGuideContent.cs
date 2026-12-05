using HRM.UserGuide.Models;

namespace HRM.UserGuide.Data;

internal static class SuperAdminGuideContent
{
    private const string ImgBase = "_content/HRM.UserGuide/screenshots";

    public static GuidePortalDefinition Build() => new(
        Key: GuidePortalKey.SuperAdmin,
        Slug: "superadmin",
        Name: "SuperAdmin Portal",
        BadgeLabel: "SuperAdmin",
        Audience: "Platform Owners, SaaS Operators & Global Administrators",
        Summary: "Complete multi-tenant governance manual explaining every SuperAdmin screen, tab, SaaS tenant lifecycle, subscription plan, organisation onboarding, Platform IAM, Solution Packs & Templates, Portal Access, Cross-Org Staff, Roles, Shared Catalogues (including Pay Frameworks & Positions that power Recruitment), Number Formats, and Platform Helpdesk.",
        AccentClass: "text-sky-800 dark:text-sky-300",
        BadgeBgClass: "bg-sky-50 border-sky-300 text-sky-900 dark:bg-sky-950/60 dark:border-sky-700 dark:text-sky-200",
        DotClass: "bg-sky-600",
        IconClass: "bi-shield-lock",
        DefaultRoute: "/superadmin/overview",
        Sections:
        [
            new GuideSection(
                Id: "super-platform",
                Title: "Platform, Tenants, Plans & Onboarding",
                IconClass: "bi-buildings",
                Description: "Govern multi-tenant SaaS accounts, subscription plans & billing, organisation/tenant onboarding, and organisation-level module permissions.",
                Articles:
                [
                    new GuideArticle(
                        Id: "super-overview-tenants",
                        Title: "Platform Overview, Tenants & SaaS, and Plans & Billing",
                        Summary: "Monitor global SaaS KPIs, manage isolated customer tenants, and configure subscription tiers, seat limits, and module entitlements.",
                        Route: "/superadmin/overview",
                        IconClass: "bi-grid-1x2",
                        RequiredAccess: "SuperAdmin Portal Access",
                        EstimatedMinutes: "6 min",
                        Tags: ["superadmin overview", "tenants", "saas", "subscriptions", "plans", "billing", "entitlements", "quotas"],
                        WhatItIs: "The multi-tenant SaaS commercial and operational control plane of PeopleAxis.",
                        HowItWorks: "Every customer organisation belongs to an isolated Tenant linked to a Subscription Plan. Plans define licensed seat limits, storage/usage quotas, and Feature Entitlements (such as Payroll, Recruitment, Talent, Enterprise Integrations). Changing a tenant's plan or status immediately updates what modules that tenant's Admins and Employees can access.",
                        TabsAndSubViews:
                        [
                            new("Platform Overview", "/superadmin/overview", "Global KPIs: total tenants, active organisations, licensed seats vs. active staff, subscription revenue/status, and alerts.", "Monitor overall SaaS platform health."),
                            new("Tenants & SaaS", "/superadmin/tenants", "PlatformSaaSManagementPanel: create, inspect, suspend, reactivate, and configure tenant isolation, custom branding, and usage metering.", "Provision new tenants; adjust limits; suspend/reactivate accounts."),
                            new("Plans & Billing", "/superadmin/subscriptions", "Define subscription tiers (SME, Growth, Enterprise), pricing, seat caps, module entitlements, and manual/gateway billing invoices.", "Create/edit plans; assign plans to tenants; track invoices.")
                        ],
                        KeyCapabilities:
                        [
                            "Strict multi-tenant isolation with per-tenant branding and usage metering",
                            "Flexible SaaS subscription plans controlling seat limits and module entitlements",
                            "Real-time platform-wide operational overview"
                        ],
                        Steps:
                        [
                            new(1, "Inspect Platform Overview", "Open Platform -> Overview (/superadmin/overview) to monitor active tenants, seat utilization, and pending onboarding sessions."),
                            new(2, "Configure Subscription Plans", "Open Platform -> Plans & Billing (/superadmin/subscriptions) to define or adjust plan tiers, seat quotas, and included modules."),
                            new(3, "Provision or Manage Tenants", "Open Platform -> Tenants & SaaS (/superadmin/tenants) to create a new tenant, bind a subscription plan, and manage lifecycle status.")
                        ],
                        Screenshots:
                        [
                            new("super-overview", "SuperAdmin Platform Overview", "Global multi-tenant dashboard summarizing SaaS tenants, subscriptions, and platform health.", $"{ImgBase}/super-overview.png", "/superadmin/overview", ["Sky-blue SuperAdmin portal indicator", "Platform-wide KPI metrics", "Tenant & subscription summary cards"]),
                            new("super-tenants", "Tenants & SaaS Management", "Create, manage, and govern isolated customer tenants.", $"{ImgBase}/super-tenants.png", "/superadmin/tenants", ["Tenant directory & status filters", "Entitlement & branding controls", "Tenant lifecycle actions"]),
                            new("super-subscriptions", "Plans & Billing", "Configure SaaS subscription tiers, quotas, and tenant billing.", $"{ImgBase}/super-subscriptions.png", "/superadmin/subscriptions", ["Subscription plan catalog", "Feature & seat entitlements", "Billing status overview"])
                        ],
                        RelatedTasks:
                        [
                            new("Organisation & Tenant Onboarding", "Next Step", "Bootstrap a newly created tenant with its initial organisation, solution pack, and admin user.", "superadmin", "super-onboarding-permissions", "/superadmin/organisations"),
                            new("Tenant Subscription View (Admin)", "Downstream", "What customer Organisation Admins see on /admin/settings/subscription.", "admin", "admin-payroll-finance", "/admin/settings/subscription")
                        ],
                        Callouts:
                        [
                            new("important", "Entitlement Enforcement", "Disabling a module on a tenant's Subscription Plan or Organisation Permissions immediately hides and blocks that module across the tenant's Admin and Online portals.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "super-onboarding-permissions",
                        Title: "Organisation Onboarding, Tenant Onboarding & Organisation Permissions",
                        Summary: "How to onboard new organisations end-to-end, monitor guided tenant onboarding sessions, and control per-organisation module permissions.",
                        Route: "/superadmin/organisations",
                        IconClass: "bi-stars",
                        RequiredAccess: "SuperAdmin Portal Access",
                        EstimatedMinutes: "5 min",
                        Tags: ["organisation onboarding", "tenant onboarding", "organisation permissions", "provisioning", "bootstrap"],
                        WhatItIs: "The customer onboarding and entitlement governance suite for standing up new organisations cleanly and consistently.",
                        HowItWorks: "When onboarding a new organisation (/superadmin/organisations or /superadmin/onboarding), you select its Tenant, legal details, Industry Profile, and Solution Pack. The provisioning engine seeds default leave types, document types, roles, and templates, then Organisation Permissions (/superadmin/permissions) controls fine-grained module and resource access for that organisation.",
                        Prerequisites:
                        [
                            new("Tenant & Subscription Created", "Prerequisite", "Create the customer's Tenant and assign a Subscription Plan first.", "superadmin", "super-overview-tenants", "/superadmin/tenants"),
                            new("Solution Packs & Templates Ready", "Recommended", "Prepare industry Solution Packs in /platform/provisioning/dashboard for automated seeding.", "superadmin", "super-iam-provisioning", "/platform/provisioning/dashboard")
                        ],
                        TabsAndSubViews:
                        [
                            new("Organisation Onboarding", "/superadmin/organisations", "AddNewOrganisationGrid & OrganisationSearchGrid: create organisations, upload organisation icon/branding, and bootstrap initial admins.", "Create organisation; edit metadata; inspect org staff."),
                            new("Tenant Onboarding", "/superadmin/onboarding", "Track self-service (/onboarding) and operator-led tenant onboarding sessions step by step.", "Launch new onboarding session; resume or finalize setup."),
                            new("Organisation Permissions", "/superadmin/permissions", "OrganisationPermissions & OrganisationResources: toggle enabled modules and resource permissions per organisation.", "Enable/disable specific features for individual organisations.")
                        ],
                        KeyCapabilities:
                        [
                            "Guided, repeatable organisation and tenant onboarding",
                            "Automated seeding of baseline configuration via Industry Solution Packs",
                            "Granular per-organisation permission overrides"
                        ],
                        Steps:
                        [
                            new(1, "Create the Organisation", "Open Platform -> Organisation Onboarding (/superadmin/organisations) or Tenant Onboarding (/superadmin/onboarding) and enter legal name, code, and tenant binding."),
                            new(2, "Apply a Solution Pack", "Select the appropriate Industry and Solution Pack so baseline HR/attendance/document settings are provisioned automatically."),
                            new(3, "Verify Organisation Permissions", "Open Platform -> Organisation Permissions (/superadmin/permissions) to verify enabled modules, then grant Admin Portal access to the customer's initial administrator.")
                        ],
                        Screenshots:
                        [
                            new("super-organisations", "Organisation Onboarding", "Provision new organisations and manage onboarding status.", $"{ImgBase}/super-organisations.png", "/superadmin/organisations", ["Organisation list & onboarding state", "Create organisation workflow", "Admin bootstrap controls"])
                        ],
                        RelatedTasks:
                        [
                            new("Grant Portal Access", "Next Step", "Enable Admin Portal access for the newly onboarded organisation's primary administrator.", "superadmin", "super-portal-access-staff-roles", "/superadmin/portal-access")
                        ],
                        Callouts:
                        [
                            new("tip", "Customer Self-Onboarding", "Customers can also complete guided setup via /admin/onboarding/wizard once their initial Organisation Admin signs in.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "super-access-provisioning",
                Title: "Platform IAM, Provisioning & Access Control",
                IconClass: "bi-shield-check",
                Description: "Administer global Platform IAM, Solution Packs & Templates (Industries/Packs/Templates), Portal Access, Cross-Org Staff, and global Roles & Access Control.",
                Articles:
                [
                    new GuideArticle(
                        Id: "super-iam-provisioning",
                        Title: "Platform IAM Governance & Solution Packs / Templates",
                        Summary: "Configure global identity governance, platform administrators, industry profiles, solution packs, and reusable provisioning templates.",
                        Route: "/platform/administration",
                        IconClass: "bi-shield-check",
                        RequiredAccess: "SuperAdmin Portal Access",
                        EstimatedMinutes: "6 min",
                        Tags: ["platform iam", "iam governance", "solution packs", "templates", "industries", "provisioning"],
                        WhatItIs: "The global security governance console (/platform/administration) and automated tenant provisioning catalog (/platform/provisioning/dashboard).",
                        HowItWorks: "Platform IAM Governance manages global authentication providers (eFaas / Enterprise SSO), platform-level administrators, and cross-tenant security rules. Solution Packs & Templates organizes reusable configuration blueprints into 3 tiers: Industries -> Solution Packs -> Templates, which are applied during Tenant/Organisation Onboarding or via an organisation's Template Centre.",
                        TabsAndSubViews:
                        [
                            new("Platform IAM Governance", "/platform/administration (or /superadmin/iam)", "Manage global identity policies, SSO providers, platform administrators, and security governance.", "Configure platform IAM rules and privileged operators."),
                            new("Provisioning Dashboard", "/platform/provisioning/dashboard", "Overview of active industries, solution packs, templates, and deployment history.", "Monitor provisioning catalog and rollout status."),
                            new("Industries", "/platform/provisioning/industries", "Define industry verticals (e.g., Public Sector, Hospitality, Healthcare, Education, Retail, NGO).", "Create/edit industry profiles."),
                            new("Solution Packs", "/platform/provisioning/packs", "Bundle curated sets of templates, policies, and modules into one-click Solution Packs.", "Assemble and publish solution packs."),
                            new("Templates", "/platform/provisioning/templates", "Maintain individual reusable templates (leave types, document types, workflows, job frameworks).", "Author and version reusable configuration templates.")
                        ],
                        KeyCapabilities:
                        [
                            "Centralized Platform IAM and SSO provider governance",
                            "3-tier automated provisioning (Industries -> Solution Packs -> Templates)",
                            "Consistent baseline configuration across every newly onboarded tenant"
                        ],
                        Steps:
                        [
                            new(1, "Review Platform IAM Policies", "Open Access & Staff -> Platform IAM Governance (/platform/administration) to audit global SSO settings and platform administrator accounts."),
                            new(2, "Maintain Industries, Packs & Templates", "Open Access & Staff -> Solution Packs & Templates (/platform/provisioning/dashboard) and use the Industries, Packs, and Templates sub-pages to keep onboarding blueprints current.")
                        ],
                        Screenshots:
                        [
                            new("super-iam", "Platform IAM Governance", "Global identity and access governance across all tenants.", $"{ImgBase}/super-iam.png", "/platform/administration", ["Global IAM policy panels", "Platform administrator controls", "Cross-tenant security governance"]),
                            new("super-provisioning", "Solution Packs & Templates", "Manage industry profiles, solution packs, and reusable tenant templates.", $"{ImgBase}/super-provisioning.png", "/platform/provisioning/dashboard", ["Provisioning dashboard overview", "Industries, Packs & Templates tabs", "Template deployment controls"])
                        ],
                        RelatedTasks:
                        [
                            new("Organisation Template Centre (Admin)", "Downstream", "Where Organisation Admins apply published templates to their organisation.", "admin", "admin-iam-settings-governance", "/admin/administration/templates")
                        ],
                        Callouts:
                        [
                            new("note", "Non-Destructive Template Updates", "Editing a global template updates future deployments without overwriting customized settings inside existing tenants.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "super-portal-access-staff-roles",
                        Title: "Portal Access, Cross-Org Staff & Users, and Roles & Access Control",
                        Summary: "Control which users can access Admin, Developer, Audit, and SuperAdmin portals, look up users across all organisations, and govern global RBAC roles.",
                        Route: "/superadmin/roles",
                        IconClass: "bi-person-lock",
                        RequiredAccess: "SuperAdmin Portal Access",
                        EstimatedMinutes: "6 min",
                        Tags: ["portal access", "cross-org staff", "users", "accounts", "enrollment number", "roles", "rbac", "access control", "permissions"],
                        WhatItIs: "The cross-tenant user access and RBAC governance suite controlling portal entry, global user troubleshooting, and role/permission matrices.",
                        HowItWorks: "PeopleAxis uses a 2-layer access model: (1) Portal Access (/superadmin/portal-access) decides which portals a user can enter (Admin, Developer, Audit, SuperAdmin); (2) Roles & Access Control (/superadmin/roles and Organisation IAM) decides which specific pages, actions, and department scopes that user can operate inside a portal.",
                        TabsAndSubViews:
                        [
                            new("Portal Access", "/superadmin/portal-access", "AdminPortalAccess: toggle CanAccessAdminPortal, CanAccessDeveloperPortal, CanAccessAuditPortal, and CanAccessSuperAdminPortal per user.", "Grant or revoke portal switcher access immediately."),
                            new("Cross-Org Staff & Users", "/superadmin/staff", "AccountGrid, AccountPermissionsGrid, StaffGrid, StaffEnrollmentNumberGrid, and UserSettingsEditor across all organisations.", "Search any user across tenants; inspect biometric enrollment numbers; troubleshoot login issues."),
                            new("Roles & Access Control", "/superadmin/roles", "RoleGrid, AccessRolesGrid, PermissionAssignmentColumn, RoleAreaMapPanel, RuleTable, and StaffAccessControl.", "Define RBAC roles, map permission rules per module area, and audit role assignments.")
                        ],
                        KeyCapabilities:
                        [
                            "Explicit portal-level access toggles (Admin, Developer, Audit, SuperAdmin)",
                            "Cross-organisation user & biometric enrollment lookup",
                            "Visual Role Area Map and granular RBAC permission matrix"
                        ],
                        Steps:
                        [
                            new(1, "Grant Portal Access", "Open Access & Staff -> Portal Access (/superadmin/portal-access), search for the user, and enable the required portal flag(s)."),
                            new(2, "Assign Role & Permissions", "Open Access & Staff -> Roles & Access Control (/superadmin/roles) to configure global role templates or verify permission rules."),
                            new(3, "Troubleshoot User Accounts", "Open Access & Staff -> Cross-Org Staff & Users (/superadmin/staff) to verify active job bindings, account permissions, or biometric enrollment numbers.")
                        ],
                        Screenshots:
                        [
                            new("super-roles", "Roles & Access Control", "Global RBAC role definitions and permission matrices.", $"{ImgBase}/super-roles.png", "/superadmin/roles", ["Role list & search", "Permission assignment matrix", "Role area map & rules"])
                        ],
                        RelatedTasks:
                        [
                            new("Organisation IAM (Admin)", "Related Module", "Where Organisation Admins assign scoped roles to users within their own organisation.", "admin", "admin-iam-settings-governance", "/admin/administration")
                        ],
                        Callouts:
                        [
                            new("warning", "Quarterly Access Reviews", "Audit Portal Access and SuperAdmin memberships regularly so former operators or contractors do not retain elevated portal access.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "super-catalogues-helpdesk",
                Title: "Shared Catalogues, Pay Frameworks & Platform Helpdesk",
                IconClass: "bi-collection",
                Description: "Maintain platform-wide master catalogues (Shared Resources, Job & Work Types, Pay Frameworks & Positions, Number Formats) and operate the multi-tenant Helpdesk console.",
                Articles:
                [
                    new GuideArticle(
                        Id: "super-shared-catalogues-helpdesk",
                        Title: "Pay Frameworks (Positions & Job Matrix), Job/Work Types, Shared Resources, Number Formats & Helpdesk",
                        Summary: "Master reference for setting up Pay Frameworks (Classifications, Ranks, Positions, Job Matrix Requirements, Position Allowances), Job & Work Types, Shared Resources, Number Formats, and Platform Helpdesk.",
                        Route: "/superadmin/positions",
                        IconClass: "bi-diagram-3",
                        RequiredAccess: "SuperAdmin Portal Access (and Helpdesk Agent for /helpdesk/agent)",
                        EstimatedMinutes: "8 min",
                        Tags: ["pay frameworks", "positions", "classifications", "ranks", "job matrix", "position allowances", "job types", "work types", "shared resources", "number formats", "helpdesk", "agent console"],
                        WhatItIs: "The foundational master-data library for the entire PeopleAxis platform—this is where Positions (used by Recruitment and Staff Management), Job/Work Types (used by Attendance, Leave, and Overtime), Shared Resources, Number Formats, and the Platform Helpdesk live.",
                        HowItWorks: "Pay Frameworks (/superadmin/positions) builds a strict hierarchy: Classification -> Rank -> Position -> Position Allowances & Job Matrix Requirements. Once a Position is created here, it immediately becomes selectable in Admin -> Recruitment Requisitions (/admin/hr/recruitment) and Admin -> Staff Onboarding (/admin/hr/staff/manage), automatically supplying salary, allowances, and screening requirements. Similarly, Job & Work Types (/superadmin/job-types) defines Leave Sets, Overtime eligibility, and geofenced/office work rules across all organisations.",
                        TabsAndSubViews:
                        [
                            new("Pay Frameworks — Classifications & Ranks", "/superadmin/positions", "ClassifficationGrid & RankGrid: define job families, classifications, salary grades, and ranks.", "Create classifications and pay ranks first."),
                            new("Pay Frameworks — Positions, Allowances & Job Matrix", "/superadmin/positions", "PositionGrid, PositionOverview, PositionAllowances, PositionMatrixEditor, and JobMatrixRequirementsEditor: define exact job positions, basic salary, attached allowances, and required education/experience/competencies.", "Create Positions; attach Position Allowances; set Job Matrix Requirements used by Recruitment Screening."),
                            new("Job & Work Types", "/superadmin/job-types", "JobTypeConfiguration, JobTypeLeaveSets, JobTypeOvertimeSettings, and WorkTypeManagement (office/field/geofence map).", "Configure employment types, default leave sets, overtime rules, and work-type geofences."),
                            new("Shared Resources", "/superadmin/resources", "Platform-wide reference lookups, shared lookup tables, and master metadata.", "Maintain global lookup tables."),
                            new("Number Formats", "/superadmin/number-formats", "NumberFormattingPanel: configure prefix/year/sequence patterns for employee IDs, certificates, leave/item requests, and payroll references.", "Define numbering formats and preview generated codes."),
                            new("Helpdesk Support & Agent Console", "/superadmin/helpdesk & /helpdesk/agent", "Multi-tenant support queue, agent assignment, SLA tracking, and dedicated HelpdeskAgentConsole.", "Triage tickets across tenants; respond to users; close resolved cases.")
                        ],
                        FieldGuide:
                        [
                            new("Classification -> Rank -> Position", "SuperAdmin -> Pay Frameworks (/superadmin/positions)", "Must be created in this exact order: Classification -> Rank -> Position. Positions created here populate the Position dropdown in Recruitment Requisitions and Staff Onboarding."),
                            new("Job Matrix Requirements", "Position -> JobMatrixRequirementsEditor", "Automatically loaded during Recruitment Screening (/admin/hr/recruitment) to evaluate whether applicants meet minimum qualifications."),
                            new("Job Type Leave Sets & Overtime", "SuperAdmin -> Job & Work Types (/superadmin/job-types)", "Determines which leave types and overtime rules automatically apply to employees assigned that Job Type.")
                        ],
                        KeyCapabilities:
                        [
                            "Complete Pay Framework hierarchy (Classifications -> Ranks -> Positions -> Allowances -> Job Matrix)",
                            "Centralized Job Type Leave Sets, Overtime rules, and geofenced Work Types",
                            "Configurable document and employee Number Formats",
                            "Multi-tenant Helpdesk Support and dedicated Agent Console (/helpdesk/agent)"
                        ],
                        Steps:
                        [
                            new(1, "Create Classifications & Ranks", "Open Shared Catalogues -> Pay Frameworks (/superadmin/positions). Set up your Job Classifications and Pay Ranks first."),
                            new(2, "Create Positions, Allowances & Job Matrix", "Inside Pay Frameworks, add each Position, bind its Classification, Rank, and Basic Pay, attach Position Allowances, and define its Job Matrix Requirements (education, experience, competencies). This makes the Position ready for Recruitment and Staff Management."),
                            new(3, "Configure Job & Work Types", "Open Shared Catalogues -> Job & Work Types (/superadmin/job-types) to configure employment types, default Leave Sets, Overtime settings, and geofenced Work Types."),
                            new(4, "Configure Number Formats & Shared Resources", "Set up reference number sequences in Number Formats (/superadmin/number-formats) and global lookups in Shared Resources (/superadmin/resources)."),
                            new(5, "Operate Platform Helpdesk", "Open Shared Catalogues -> Helpdesk Support (/superadmin/helpdesk) or /helpdesk/agent to triage and resolve escalated customer tickets.")
                        ],
                        Screenshots:
                        [
                            new("super-helpdesk", "Platform Helpdesk Support", "Centralized multi-tenant helpdesk queue and ticket management console.", $"{ImgBase}/super-helpdesk.png", "/superadmin/helpdesk", ["Ticket queue & priority filters", "Agent assignment & SLA status", "Conversation & resolution panel"])
                        ],
                        RelatedTasks:
                        [
                            new("Create Recruitment Requisition (Admin)", "Downstream", "Use the Positions and Job Matrix Requirements configured here to create Recruitment Requisitions and Vacancies.", "admin", "admin-recruitment-talent", "/admin/hr/recruitment"),
                            new("Onboard Staff (Admin)", "Downstream", "Assign Positions and Job Types created here to newly onboarded employees.", "admin", "admin-staff-management", "/admin/hr/staff/manage")
                        ],
                        Callouts:
                        [
                            new("important", "Recruitment Dependency Reminder", "Any time HR needs to recruit for a new role, ensure the Position and its Job Matrix Requirements are configured here in Pay Frameworks (/superadmin/positions) first—Recruitment pulls directly from this catalogue.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "super-sop-pay-frameworks",
                Title: "Step-by-Step Playbooks: Pay Frameworks, Positions & Position Matrix",
                IconClass: "bi-diagram-3-fill",
                Description: "Detailed step-by-step instructions for building Pay Frameworks (Classifications & Ranks), creating Positions & Position Allowances, and configuring the Position Matrix & Job Matrix Requirements.",
                Articles:
                [
                    new GuideArticle(
                        Id: "sop-pay-framework-positions",
                        Title: "How to Create Pay Frameworks (Classifications & Ranks) & Positions",
                        Summary: "Step-by-step SOP for creating a Pay Framework from scratch: Classifications -> Ranks -> Positions -> Position Allowances, so Recruitment and Staff Management can immediately use them.",
                        Route: "/superadmin/positions",
                        IconClass: "bi-layers-fill",
                        RequiredAccess: "SuperAdmin Portal Access",
                        EstimatedMinutes: "6 min",
                        Tags: ["pay framework", "create framework", "classification", "rank", "create position", "position allowances", "basic salary", "grade"],
                        WhatItIs: "The master compensation and job-structure builder of PeopleAxis. Every Position assigned to an employee or advertised in Recruitment must belong to a Pay Framework hierarchy: Classification -> Rank -> Position -> Position Allowances.",
                        HowItWorks: "Pay Frameworks (/superadmin/positions) organizes all roles into a clean 4-level hierarchy: (1) Classifications group job families (e.g., Technical, Administrative, Executive, Clinical); (2) Ranks define pay grades/bands within each classification (e.g., CS5, MS2, Grade 6); (3) Positions define concrete job titles bound to a Classification, Rank, and Basic Salary (e.g., 'Senior Software Engineer — MS3'); (4) Position Allowances attach standard recurring allowances (e.g., Service Allowance, Technical Allowance, Attendance Allowance) automatically inherited by anyone holding that Position.",
                        TabsAndSubViews:
                        [
                            new("Classifications Grid", "/superadmin/positions (Classifications)", "ClassifficationGrid: create and manage top-level job families and classifications with JobFamilyIcon.", "Add Classification; set code, name, and job family."),
                            new("Ranks Grid", "/superadmin/positions (Ranks)", "RankGrid: define pay grades, ranks, and salary bands under each Classification.", "Add Rank; bind to Classification; define grade code."),
                            new("Positions Grid & Overview", "/superadmin/positions (Positions)", "PositionGrid & PositionOverview: create individual Positions linked to Classification, Rank, Basic Salary, and description.", "Create Position; set Basic Pay; toggle active status."),
                            new("Position Allowances", "/superadmin/positions (Position -> Allowances)", "PositionAllowances: attach recurring position-linked allowances (Service, Housing, Technical, Risk, etc.) that auto-populate in Payroll.", "Add/edit/remove allowances attached to the Position.")
                        ],
                        FieldGuide:
                        [
                            new("Classification", "Step 1 — ClassifficationGrid", "Required parent before creating Ranks or Positions."),
                            new("Rank / Grade", "Step 2 — RankGrid", "Required parent before creating Positions; defines pay-scale tier."),
                            new("Basic Salary & Position Allowances", "Step 3 & 4 — PositionGrid & PositionAllowances", "Inherited automatically when HR assigns the Position to an employee or runs Recruitment.")
                        ],
                        KeyCapabilities:
                        [
                            "Strict 4-tier compensation hierarchy (Classification -> Rank -> Position -> Allowances)",
                            "Automatic salary and allowance inheritance in Staff Management and Payroll",
                            "Immediate availability of newly created Positions in Admin Recruitment Requisitions"
                        ],
                        Steps:
                        [
                            new(1, "Open Pay Frameworks", "Switch to the SuperAdmin Portal and navigate to Shared Catalogues -> Pay Frameworks (/superadmin/positions)."),
                            new(2, "Step 1: Create Classifications (Job Families)", "Open the Classifications tab (ClassifficationGrid). Click Add Classification, enter the Classification Name (e.g., 'Information Technology', 'Corporate Administration'), Code, and select a Job Family Icon, then Save."),
                            new(3, "Step 2: Create Ranks (Pay Grades)", "Open the Ranks tab (RankGrid). Click Add Rank, select the parent Classification, enter the Rank Code and Name (e.g., 'MS2', 'CS7', 'Grade 5'), set the salary band/order, and Save."),
                            new(4, "Step 3: Create the Position", "Open the Positions tab (PositionGrid). Click Add Position, enter the official Position Title (e.g., 'Senior HR Officer'), Position Code, select its Classification and Rank, enter the Basic Salary amount, and Save."),
                            new(5, "Step 4: Attach Position Allowances", "Open the new Position -> Position Allowances tab (PositionAllowances). Add every recurring allowance tied to that role (e.g., Service Allowance, Supporting Co-Allowance, Technical Allowance) with amounts/formulas and Save."),
                            new(6, "Step 5: Configure Position Matrix (Next Guide)", "Proceed immediately to configure the Position's Job Matrix Profile & Requirements so Recruitment Screening can evaluate applicants automatically.")
                        ],
                        Screenshots:
                        [
                            new("super-overview", "SuperAdmin Shared Catalogues — Pay Frameworks", "Build Classifications, Ranks, Positions, and Position Allowances from the SuperAdmin Portal.", $"{ImgBase}/super-overview.png", "/superadmin/positions", ["SuperAdmin Shared Catalogues menu", "Classifications -> Ranks -> Positions", "Position Allowances & Matrix"])
                        ],
                        RelatedTasks:
                        [
                            new("Configure Position Matrix & Job Matrix Requirements", "Next Step", "Define required qualifications, experience, and competencies for the Position.", "superadmin", "sop-position-matrix", "/superadmin/positions"),
                            new("Create Recruitment Requisition (Admin)", "Downstream", "Use the newly created Position in Admin -> Recruitment.", "admin", "admin-recruitment-talent", "/admin/hr/recruitment"),
                            new("Assign Position to Staff (Admin)", "Downstream", "Assign the Position to a newly onboarded or promoted employee.", "admin", "sop-assigning-position", "/admin/hr/staff/manage")
                        ],
                        Callouts:
                        [
                            new("tip", "Strict Creation Order", "Always follow Classification -> Rank -> Position -> Position Allowances -> Position Matrix. You cannot select a Rank or Position in Recruitment until its parent tier is saved and active.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "sop-position-matrix",
                        Title: "How to Create & Configure the Position Matrix & Job Matrix Requirements",
                        Summary: "Step-by-step guide to configuring PositionMatrixEditor, JobMatrixProfileView, and JobMatrixRequirementsEditor so Recruitment Screening and A2 Evaluation Sheets validate candidates accurately.",
                        Route: "/superadmin/positions",
                        IconClass: "bi-grid-3x3-gap-fill",
                        RequiredAccess: "SuperAdmin Portal Access",
                        EstimatedMinutes: "5 min",
                        Tags: ["position matrix", "job matrix", "requirements", "qualifications", "experience", "competencies", "screening", "a2 evaluation"],
                        WhatItIs: "The structured competency, qualification, and experience blueprint attached to every Position in Pay Frameworks. It defines exactly what education, years of experience, certifications, and core competencies a candidate must have to hold that Position.",
                        HowItWorks: "Inside Pay Frameworks (/superadmin/positions), selecting any Position opens PositionMatrixEditor and JobMatrixRequirementsEditor. Whatever minimum education (e.g., Bachelor's Degree in HR), minimum experience (e.g., 2 years relevant experience), and competencies you save here are rendered on JobMatrixProfileView, published automatically on Recruitment Vacancy descriptions (/careers & /online/recruitment), and used as the official pass/fail checklist during Recruitment Screening (ScreeningResultSheetPage) and A2 Evaluation!",
                        Prerequisites:
                        [
                            new("Position Created in Pay Frameworks", "Prerequisite", "Create the Position under its Classification and Rank first.", "superadmin", "sop-pay-framework-positions", "/superadmin/positions")
                        ],
                        TabsAndSubViews:
                        [
                            new("Position Matrix Editor", "Pay Frameworks -> Position -> Matrix Editor", "PositionMatrixEditor: map the Position to qualification tiers, competency categories, and career-ladder levels.", "Define matrix tiers and core competencies."),
                            new("Job Matrix Requirements Editor", "Pay Frameworks -> Position -> Requirements", "JobMatrixRequirementsEditor: author explicit minimum qualification criteria (Education level, Field of Study, Minimum Experience years, Licenses/Certifications).", "Add/edit mandatory and preferred screening criteria."),
                            new("Job Matrix Profile View", "Pay Frameworks -> Position -> Profile View", "JobMatrixProfileView & JobMatrixRequirementsView: formatted read-only summary showing exactly what applicants and HR screeners will see.", "Preview the published Position profile before opening a vacancy.")
                        ],
                        KeyCapabilities:
                        [
                            "Structured Education, Experience, Certification, and Competency criteria per Position",
                            "Automatic population of Recruitment Vacancy requirement lists",
                            "Direct integration with Recruitment Screening Result Sheets and A2 Evaluation"
                        ],
                        Steps:
                        [
                            new(1, "Select the Target Position", "Open SuperAdmin -> Shared Catalogues -> Pay Frameworks (/superadmin/positions) -> Positions tab, and open the Position you want to configure."),
                            new(2, "Open the Position Matrix Editor", "Switch to the Position Matrix tab (PositionMatrixEditor). Define the competency framework, responsibility tier, and reporting level for the role."),
                            new(3, "Add Minimum Requirements (Job Matrix Requirements)", "Open the Requirements section (JobMatrixRequirementsEditor). Add each mandatory criterion: (a) Minimum Educational Qualification (e.g., MNQF Level 7 / Bachelor's Degree), (b) Relevant Field of Study, (c) Minimum Years of Experience, and (d) Required Professional Licenses or Technical Skills."),
                            new(4, "Set Mandatory vs. Preferred Flags & Weights", "Mark which criteria are mandatory pass/fail for Screening vs. scored/preferred for A2 Evaluation, then click Save."),
                            new(5, "Preview via Job Matrix Profile View", "Open JobMatrixProfileView to verify the formatted requirement sheet looks clean and complete. HR can now immediately create a Recruitment Requisition for this Position at /admin/hr/recruitment.")
                        ],
                        Screenshots:
                        [
                            new("admin-recruitment", "How Position Matrix Powers Recruitment Screening", "Job Matrix Requirements configured in Pay Frameworks automatically populate Vacancy descriptions and Screening sheets.", $"{ImgBase}/admin-recruitment.png", "/admin/hr/recruitment", ["Position-linked Requisitions", "Job Matrix Screening checks", "A2 Evaluation criteria"])
                        ],
                        RelatedTasks:
                        [
                            new("Run Recruitment Lifecycle (Admin)", "Downstream", "Create a Requisition, publish the Vacancy, and screen applicants against this Position Matrix.", "admin", "admin-recruitment-talent", "/admin/hr/recruitment")
                        ],
                        Callouts:
                        [
                            new("important", "No Matrix = Incomplete Screening Criteria", "Always complete Job Matrix Requirements before HR publishes a Recruitment Vacancy so applicants see clear eligibility rules and HR screeners have structured pass/fail criteria.")
                        ]
                    )
                ]
            )
        ]
    );
}
