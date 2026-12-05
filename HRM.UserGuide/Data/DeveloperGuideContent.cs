using HRM.UserGuide.Models;

namespace HRM.UserGuide.Data;

internal static class DeveloperGuideContent
{
    private const string ImgBase = "_content/HRM.UserGuide/screenshots";

    public static GuidePortalDefinition Build() => new(
        Key: GuidePortalKey.Developer,
        Slug: "developer",
        Name: "Developer Portal",
        BadgeLabel: "Developer",
        Audience: "Platform Engineers, System Developers, DevOps & Integration Architects",
        Summary: "Deep technical manual explaining every Developer Portal screen, tab, workflow-engine dependency, observability log, biometric edge agent, bot resource, and system diagnostic tool.",
        AccentClass: "text-amber-700 dark:text-amber-300",
        BadgeBgClass: "bg-amber-50 border-amber-200 text-amber-900 dark:bg-amber-950/60 dark:border-amber-700 dark:text-amber-200",
        DotClass: "bg-amber-500",
        IconClass: "bi-code-slash",
        DefaultRoute: "/developer/overview",
        Sections:
        [
            new GuideSection(
                Id: "dev-monitoring",
                Title: "Monitoring & Observability",
                IconClass: "bi-heart-pulse",
                Description: "Real-time system telemetry, structured error investigation, immutable audit trails, user/API activity logs, and live application health probes.",
                Articles:
                [
                    new GuideArticle(
                        Id: "dev-overview-health",
                        Title: "Developer Overview & Application Health",
                        Summary: "Monitor real-time system status across HRM.UI, HRM.Api, background workers (Payroll, Communications, Integrations), SQL databases, and external dependencies.",
                        Route: "/developer/overview",
                        IconClass: "bi-activity",
                        RequiredAccess: "Developer Portal Access (granted via SuperAdmin -> Portal Access)",
                        EstimatedMinutes: "4 min",
                        Tags: ["developer overview", "health", "application health", "telemetry", "workers", "database", "monitoring"],
                        WhatItIs: "The engineering observability dashboard and live health-probe console for verifying that every tier of the PeopleAxis platform is healthy.",
                        HowItWorks: "HRM.UI communicates with HRM.Api over authenticated backend HTTP clients, while HRM.Payroll.Worker, HRM.Communications.Worker, and HRM.Integrations.Worker process background queues. Application Health queries /health/live and deep dependency probes to verify database connectivity, worker heartbeats, and API latency.",
                        Prerequisites:
                        [
                            new("Developer Portal Flag Enabled", "Prerequisite", "A SuperAdmin must enable Developer Portal access on your account before /developer/* routes are reachable.", "superadmin", "super-portal-access-staff-roles", "/superadmin/portal-access")
                        ],
                        TabsAndSubViews:
                        [
                            new("Overview Dashboard", "/developer/overview", "High-level telemetry summary showing recent error counts, active edge agents, workflow health, and quick jump links.", "Assess platform stability at a glance."),
                            new("Application Health Tab", "/developer/health", "Live health check results for SQL Server, HRM.Api, Payroll/Communications/Integrations workers, and storage dependencies.", "Run on-demand health refreshes; identify degraded services.")
                        ],
                        KeyCapabilities:
                        [
                            "Unified operational overview of errors, logs, workflows, and connected agents",
                            "Live dependency health checks across API, database, and background workers"
                        ],
                        Steps:
                        [
                            new(1, "Enter Developer Portal", "Use the Portal Switcher at the bottom of the sidebar to switch to Developer (amber Topbar badge)."),
                            new(2, "Inspect Overview Metrics", "Open Monitoring -> Overview (/developer/overview) to check recent error spikes and system status."),
                            new(3, "Verify Service Health", "Open Monitoring -> Application Health (/developer/health) to confirm all databases, APIs, and background workers report Healthy.")
                        ],
                        Screenshots:
                        [
                            new("dev-overview", "Developer Portal Overview", "Engineering telemetry overview with system pulse, error trends, and quick navigation.", $"{ImgBase}/dev-overview.png", "/developer/overview", ["Amber Developer portal indicator", "Monitoring summary widgets", "Quick links to logs and diagnostics"]),
                            new("dev-health", "Application Health Probes", "Live status of databases, workers, and dependent services.", $"{ImgBase}/dev-health.png", "/developer/health", ["Service health status badges", "Response latency metrics", "Manual refresh control"])
                        ],
                        RelatedTasks:
                        [
                            new("Investigate Errors in Error Logs", "Next Step", "Drill into specific exceptions or stack traces when a health probe or user reports an issue.", "developer", "dev-logs", "/developer/error-logs")
                        ],
                        Callouts:
                        [
                            new("note", "Incident First Step", "Always check Application Health before debugging application code—database timeouts or stopped background workers surface here immediately.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "dev-logs",
                        Title: "Error Logs, Audit Logs & Activity Logs",
                        Summary: "How HRM.ErrorLogs, HRM.AuditLogs, and HRM.ActivityLogs capture events, and how to filter, correlate, and troubleshoot issues end-to-end.",
                        Route: "/developer/error-logs",
                        IconClass: "bi-exclamation-triangle",
                        RequiredAccess: "Developer Portal Access",
                        EstimatedMinutes: "5 min",
                        Tags: ["error logs", "exceptions", "stack trace", "audit logs", "activity logs", "correlation id", "troubleshooting"],
                        WhatItIs: "Three complementary observability consoles: Error Logs (unhandled & handled exceptions), Audit Logs (immutable compliance/security data mutations), and Activity Logs (chronological user and system actions).",
                        HowItWorks: "Middleware in both HRM.UI and HRM.Api captures exceptions into HRM.ErrorLogs with service name, route, user context, correlation ID, and stack trace. Security-sensitive writes (roles, permissions, payroll finalization, staff edits) write immutable before/after entries into HRM.AuditLogs. Routine user actions log to HRM.ActivityLogs.",
                        TabsAndSubViews:
                        [
                            new("Error Logs", "/developer/error-logs", "Filterable exception grid (ErrorLogsTab) with severity, source service (HRM.UI / HRM.Api / Workers), timestamp, and expandable full stack trace.", "Filter by date/severity/service; search correlation ID; inspect full exception payload."),
                            new("Audit Logs", "/developer/audit-logs", "Platform-wide immutable security and compliance audit trail across all tenants and portals.", "Filter by actor, entity type, action, and date range."),
                            new("Activity Logs", "/developer/activity-logs", "Chronological stream of user navigation, request submissions, approvals, and API activity.", "Reconstruct exact user step sequences leading up to a bug or support ticket.")
                        ],
                        KeyCapabilities:
                        [
                            "End-to-end correlation across HRM.UI, HRM.Api, and background workers",
                            "Immutable Audit Logs with before/after entity change tracking",
                            "Companion CLI tool (HRM.ErrorLogs.Cli) for terminal-based log queries"
                        ],
                        Steps:
                        [
                            new(1, "Filter Error Logs", "Open Monitoring -> Error Logs (/developer/error-logs) and filter by time range, severity, or service name."),
                            new(2, "Inspect Stack Trace & Context", "Click an error row to inspect the exception type, request route, correlation ID, and stack trace."),
                            new(3, "Cross-Reference Audit & Activity Logs", "Open Audit Logs (/developer/audit-logs) and Activity Logs (/developer/activity-logs) for the same user and timestamp to see the exact state transitions before the error.")
                        ],
                        Screenshots:
                        [
                            new("dev-error-logs", "Structured Error Logs", "Filterable exception log viewer with severity badges and stack trace inspection.", $"{ImgBase}/dev-error-logs.png", "/developer/error-logs", ["Date, severity & search filters", "Structured error table", "Detailed exception drawer"]),
                            new("dev-audit-logs", "Platform Audit Logs", "Immutable compliance and security audit trail across portals.", $"{ImgBase}/dev-audit-logs.png", "/developer/audit-logs", ["Entity & actor filtering", "Before/after change tracking", "Timestamped compliance records"])
                        ],
                        RelatedTasks:
                        [
                            new("Organisation-Scoped Logs (Admin)", "Related Module", "Where Organisation Admins inspect audit and activity logs scoped to their own organisation.", "admin", "admin-iam-settings-governance", "/admin/settings/audit-logs")
                        ],
                        Callouts:
                        [
                            new("tip", "Use Correlation IDs", "Ask users or Helpdesk agents for the timestamp or reference code—searching by correlation ID isolates the exact API and UI log entries in seconds.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "dev-workflows",
                Title: "Workflows & Notification Resolution Engine",
                IconClass: "bi-diagram-3",
                Description: "Configure the metadata-driven workflow engine (WF_* tables): Request Types, Transition States, Notification Resolution, and Approval Workflows.",
                Articles:
                [
                    new GuideArticle(
                        Id: "dev-workflow-engine",
                        Title: "Request Types, Transition States, Notification Resolution & Approval Workflows",
                        Summary: "How PeopleAxis's metadata-driven workflow engine works end-to-end—and the exact order to configure Request Types -> Transition States -> Notification Resolution -> Approval Workflows.",
                        Route: "/developer/workflows",
                        IconClass: "bi-diagram-3",
                        RequiredAccess: "Developer Portal Access",
                        EstimatedMinutes: "8 min",
                        Tags: ["workflows", "request types", "transition states", "state machine", "notification resolution", "approval workflows", "escalation", "wf_"],
                        WhatItIs: "The central state-machine and approval-routing engine powering every request module in PeopleAxis (Leave, Overtime, Late Check-In, Out-of-Office, Official Trip, Item Requests, Certificates, Transfers, Separations, Recruitment Requisitions, and Goods Loans).",
                        HowItWorks: "Every workflow-driven module follows a 4-layer configuration pipeline backed by WF_* database tables: (1) Request Types register the domain request code; (2) Transition States define which state changes are legal (e.g., Draft -> Submitted -> HandoverPending -> SupervisorPending -> HrPending -> Approved/Rejected); (3) Approval Workflows bind ordered approver roles/resolvers to each stage; (4) Notification Resolution maps every transition event to dynamic recipients (Requester, Supervisor, Handover Nominee, HR Role, Department Head) and delivery channels (in-app, email, SMS).",
                        TabsAndSubViews:
                        [
                            new("1. Request Types", "/developer/request-types", "RequestTypeConfiguration: register and configure all workflow-enabled request types, codes, and module bindings.", "Create/edit request types; toggle active state."),
                            new("2. Transition States", "/developer/transitions", "RequestStateTransitionSettings: define allowed From-State -> Action -> To-State rules and validation guards.", "Configure valid state transitions and prevent illegal jumps."),
                            new("3. Notification Resolution", "/developer/notification-resolution", "Define recipient resolution strategies and templates triggered on each workflow transition.", "Map events (Submitted, Approved, Rejected, Returned) to dynamic recipients."),
                            new("4. Approval Workflows", "/developer/workflows", "Compose multi-step approval chains per request type and organisation, including sequential/parallel stages, delegation, and escalation.", "Add/reorder approval stages; bind approver roles; activate workflows.")
                        ],
                        FieldGuide:
                        [
                            new("Request Type Code", "Developer -> Request Types", "Referenced by Online request forms and Admin Requests Inbox to look up valid transitions and approval chains."),
                            new("Approver Resolver", "Approval Workflow Stage", "Resolves dynamically at runtime using Admin -> Supervisors, Admin -> Departments (Head), Admin -> Leadership (Acting), or Organisation IAM Roles.")
                        ],
                        KeyCapabilities:
                        [
                            "Zero-deployment workflow customization across all HR & employee request modules",
                            "Strict state-machine transition guards preventing invalid status changes",
                            "Dynamic recipient resolution for notifications and acting-leader delegation"
                        ],
                        Steps:
                        [
                            new(1, "Register the Request Type", "Open Workflows -> Request Types (/developer/request-types) and confirm or create the target request type."),
                            new(2, "Define Transition States", "Open Workflows -> Transition States (/developer/transitions) and configure every allowed state transition (e.g., Submitted -> Approved, Submitted -> Returned, Submitted -> Rejected)."),
                            new(3, "Configure Approval Workflow Stages", "Open Workflows -> Approval Workflows (/developer/workflows), select the Request Type, and define ordered approval steps (e.g., Step 1: Handover Nominee, Step 2: Supervisor, Step 3: HR Officer)."),
                            new(4, "Bind Notification Resolution Rules", "Open Workflows -> Notification Resolution (/developer/notification-resolution) to specify who receives in-app/email alerts when each transition fires.")
                        ],
                        Screenshots:
                        [
                            new("dev-workflows", "Approval Workflows Designer", "Configure multi-step approval chains and routing rules for all request types.", $"{ImgBase}/dev-workflows.png", "/developer/workflows", ["Workflow definitions list", "Stage ordering & approver roles", "Activation & scope controls"]),
                            new("dev-request-types", "Workflow Request Types", "Manage registered domain request types bound to the workflow engine.", $"{ImgBase}/dev-request-types.png", "/developer/request-types", ["Request type catalog", "Code & handler mapping", "Workflow binding status"])
                        ],
                        RelatedTasks:
                        [
                            new("HR Requests Inbox (Admin)", "Downstream", "Where HR officers review and transition requests governed by these workflows.", "admin", "admin-dashboard-workspace", "/admin/hr/requests"),
                            new("Communications Providers (Admin)", "Related Module", "Configure SMTP/SMS delivery providers used by Notification Resolution.", "admin", "admin-iam-settings-governance", "/admin/settings/communications")
                        ],
                        Callouts:
                        [
                            new("warning", "In-Flight Requests Impact", "Never delete a Transition State currently used by pending requests—deactivate or add replacement transitions instead, and always test in Staging first.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "dev-infrastructure",
                Title: "Infrastructure, Client Edge Agents, Bots & Diagnostics",
                IconClass: "bi-pc-display",
                Description: "Operate biometric Attendance Edge Agents, manage Helpdesk/Automation Bot Resources, and use System & Diagnostics tools.",
                Articles:
                [
                    new GuideArticle(
                        Id: "dev-edge-agents-bots-diagnostics",
                        Title: "Client Agents (Edge Agents), Bot Resources & System Diagnostics",
                        Summary: "How on-premise biometric Attendance Edge Agents sync clock punches, how Bot Resources power automation/helpdesk, and how to use System & Diagnostics safely.",
                        Route: "/developer/edge-agents",
                        IconClass: "bi-cpu",
                        RequiredAccess: "Developer Portal Access",
                        EstimatedMinutes: "6 min",
                        Tags: ["edge agents", "client agents", "biometric", "attendance connector", "bot resources", "helpdesk bot", "diagnostics", "test clock"],
                        WhatItIs: "The infrastructure and runtime diagnostics toolkit for managing external biometric attendance connectors, automation bots, and environment diagnostics.",
                        HowItWorks: "On-premise HRM.AttendanceEdgeAgent / DHR.AttendanceConnector services poll physical biometric terminals, buffer punches locally if the network drops, and push batches securely to HRM.Api. Client Agents (/developer/edge-agents) tracks each agent's heartbeat, version, and sync status. Bot Resources (/developer/bot-resources) manages automated Helpdesk/service bot identities. System & Diagnostics (/developer/diagnostics) exposes runtime info and non-production testing tools (such as the developer test clock).",
                        TabsAndSubViews:
                        [
                            new("Client Agents", "/developer/edge-agents", "EdgeAgentManagementPage: register on-premise attendance agents, generate/rotate agent credentials, inspect heartbeats, and troubleshoot sync errors.", "Register agent; check online/offline heartbeat; inspect recent punch batches."),
                            new("Bot Resources", "/developer/bot-resources", "HelpdeskBotResourcesManager: configure automated Helpdesk/knowledge bot resources, prompts/responses, and service tokens.", "Manage bot resources and automation endpoints."),
                            new("System & Diagnostics", "/developer/diagnostics", "Inspect runtime environment, assembly versions, cache status, and non-production developer test utilities (e.g., TestTimeClockCard simulation).", "Verify deployment versions; run diagnostic checks.")
                        ],
                        KeyCapabilities:
                        [
                            "Centralized monitoring of distributed biometric Attendance Edge Agents",
                            "Managed Helpdesk & automation Bot Resources",
                            "Safe runtime diagnostics and Development/Staging test-clock utilities"
                        ],
                        Steps:
                        [
                            new(1, "Register & Monitor Client Agents", "Open Infrastructure -> Client Agents (/developer/edge-agents) to onboard a new site's attendance connector and verify green heartbeat timestamps."),
                            new(2, "Configure Bot Resources", "Open Infrastructure -> Bot Resources (/developer/bot-resources) to maintain Helpdesk bot knowledge resources and service accounts."),
                            new(3, "Inspect System Diagnostics", "Open Infrastructure -> System & Diagnostics (/developer/diagnostics) to confirm runtime environment settings and verify service health.")
                        ],
                        Screenshots:
                        [
                            new("dev-edge-agents", "Client Edge Agents", "Monitor connected biometric attendance agents, heartbeats, and sync health.", $"{ImgBase}/dev-edge-agents.png", "/developer/edge-agents", ["Connected agent status & heartbeats", "Device sync telemetry", "Agent provisioning controls"]),
                            new("dev-diagnostics", "System & Diagnostics", "Runtime diagnostics, environment inspection, and developer tooling.", $"{ImgBase}/dev-diagnostics.png", "/developer/diagnostics", ["Runtime & environment summary", "Diagnostic checks", "Developer testing utilities"])
                        ],
                        RelatedTasks:
                        [
                            new("Admin Attendance Reconciliation", "Downstream", "Where punches ingested by Client Edge Agents are matched against Work Plans.", "admin", "admin-attendance-roster-overtime", "/admin/attendance/manage-attendance")
                        ],
                        Callouts:
                        [
                            new("important", "Production Safety", "Developer test-clock overrides are automatically disabled in Production builds and are strictly restricted to Development/Testing environments.")
                        ]
                    )
                ]
            )
        ]
    );
}
