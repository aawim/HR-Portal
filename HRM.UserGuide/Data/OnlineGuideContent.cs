using HRM.UserGuide.Models;

namespace HRM.UserGuide.Data;

internal static class OnlineGuideContent
{
    private const string ImgBase = "_content/HRM.UserGuide/screenshots";

    public static GuidePortalDefinition Build() => new(
        Key: GuidePortalKey.Online,
        Slug: "online",
        Name: "Online Portal",
        BadgeLabel: "Online",
        Audience: "All Active Employees & Staff",
        Summary: "Complete end-to-end Employee Self-Service manual explaining every screen, tab, dashboard card, form, field source, prerequisite, and workflow across daily attendance, leave & handovers, overtime, payslips, item requests, assets, certificates, documents, digital signatures, performance, talent, transfers, separation, and internal vacancies.",
        AccentClass: "text-blue-700 dark:text-blue-300",
        BadgeBgClass: "bg-blue-50 border-blue-200 text-blue-800 dark:bg-blue-950/60 dark:border-blue-800 dark:text-blue-200",
        DotClass: "bg-blue-600",
        IconClass: "bi-person-workspace",
        DefaultRoute: "/online",
        Sections:
        [
            new GuideSection(
                Id: "online-getting-started",
                Title: "Getting Started, Navigation & Overview",
                IconClass: "bi-compass",
                Description: "Enterprise SSO / eFaas authentication, shell navigation, Home Dashboard cards, Staff Chat, My Settings, My Work & Performance, and Helpdesk.",
                Articles:
                [
                    new GuideArticle(
                        Id: "online-signin-navigation",
                        Title: "Signing In, Shell Navigation & Portal Switcher",
                        Summary: "How Enterprise SSO / eFaas authentication works, how the Topbar, Sidebar, and Portal Switcher operate, and what happens for external applicants vs. active employees.",
                        Route: "/",
                        IconClass: "bi-box-arrow-in-right",
                        RequiredAccess: "Active Employee Account (Enterprise SSO / eFaas) or External Applicant (/careers)",
                        EstimatedMinutes: "4 min",
                        Tags: ["login", "sso", "efaas", "navigation", "topbar", "sidebar", "theme", "font size", "portal switcher", "modules", "profile"],
                        WhatItIs: "The entry point and application shell of PeopleAxis. It authenticates your identity via Enterprise SSO / eFaas, resolves your active employment record and portal entitlements, and renders the Topbar, collapsible left Sidebar, Portal Switcher, and global Helpdesk widget.",
                        HowItWorks: "When you sign in via /Online/Auth/login, PeopleAxis verifies your eFaas / SSO token against your backend session and checks your UserSessionDto (UserId, OrganisationId, JobId, and portal flags). Active staff land on /online. Users with management access see the Portal Switcher at the bottom of the sidebar to jump between Online, Admin, Developer, and SuperAdmin. Users with no active job assignment are guided to the public Careers Portal (/careers).",
                        Prerequisites:
                        [
                            new("Active Employment Record", "Prerequisite", "Your HR Admin must onboard you into an organisation with an active Job/Position assignment before you can access the Online Portal.", "admin", "admin-staff-management", "/admin/hr/staff/manage"),
                            new("Portal Access Assignment", "Optional", "To see Admin, Developer, or SuperAdmin in the Portal Switcher, a SuperAdmin must enable those portal flags for your account.", "superadmin", "super-portal-access-staff-roles", "/superadmin/portal-access")
                        ],
                        TabsAndSubViews:
                        [
                            new("Topbar — Portal Context Pill", "Top-left of Header", "Displays your current portal context with color coding: Blue (Online), Teal (Admin), Amber (Developer), Sky Blue (SuperAdmin).", "Visual orientation so you always know which portal you are acting in."),
                            new("Topbar — Modules Link", "/modules", "Opens the PeopleAxis Modules directory showing all available platform modules and quick launch cards.", "Jump directly to any authorized module."),
                            new("Topbar — Help Link", "/online/help (context-aware)", "Opens this User Guide directly to the guide matching your current portal.", "Search articles, browse the Site Map, or inspect screenshots."),
                            new("Topbar — Theme Toggle & Notification Bell", "Top-right of Header", "Switches Light/Dark mode (persisted in browser storage) and opens real-time approval/handover/chat notifications.", "Toggle theme; mark notifications read or click through to requests."),
                            new("Topbar — Profile Menu", "/profile + dropdown", "Shows your avatar/initials, full name, and assigned user groups. Includes My Profile, Modules, Help, Font Size slider, and Log Out.", "Adjust font size globally; view your profile; sign out safely."),
                            new("Sidebar & Portal Switcher", "Left Navigation Rail", "Grouped navigation links tailored to the current portal, collapse/expand toggle, and Portal Switcher at the bottom.", "Collapse sidebar for more screen space; switch portals.")
                        ],
                        FieldGuide:
                        [
                            new("Portal Context", "URL prefix (/online, /admin, /developer, /superadmin)", "MainLayout automatically enforces portal permissions; navigating to an unauthorized portal redirects you back with an error toast."),
                            new("Full Width / Shrink View", "Browser localStorage per feature", "Shrink View centers content at 80rem (max-w-7xl) while keeping headers full width; Full Width expands tables/panels across the entire monitor.")
                        ],
                        KeyCapabilities:
                        [
                            "Enterprise SSO / eFaas single sign-on authentication",
                            "Automatic separation of external applicants (/careers) and active employees (/online)",
                            "Color-coded Portal Switcher (Online, Admin, Developer, SuperAdmin)",
                            "Global Light/Dark theme, adjustable Font Size, and live Notification Bell",
                            "Persistent Full Width / Shrink View toggle across workspaces"
                        ],
                        Steps:
                        [
                            new(1, "Open PeopleAxis & Sign In", "Open the application URL and click Sign in with Enterprise SSO / eFaas (or Sign in to PeopleAxis in the top-right header)."),
                            new(2, "Complete SSO Verification", "Authenticate with your eFaas / enterprise credentials. PeopleAxis redirects you automatically to /online."),
                            new(3, "Personalize Your Workspace", "Click the sun/moon icon to switch Light/Dark mode. Open your Profile menu (top-right) -> Settings to adjust Font Size."),
                            new(4, "Navigate & Switch Portals", "Use the left Sidebar groups to open any module. If authorized, use the Portal Switcher at the bottom of the sidebar to enter Admin, Developer, or SuperAdmin.")
                        ],
                        Screenshots:
                        [
                            new("landing-signin", "PeopleAxis Welcome & Enterprise SSO Sign-In", "Public entry screen with Enterprise SSO / eFaas authentication and platform capability overview.", $"{ImgBase}/landing-signin.png", "/", ["Top-right Sign in to PeopleAxis action", "Primary Enterprise SSO / eFaas button", "Platform capability overview cards"])
                        ],
                        RelatedTasks:
                        [
                            new("Online Home Dashboard", "Next Step", "Start your workday by reviewing today's attendance, work plan, and leave summary.", "online", "online-home-dashboard", "/online"),
                            new("My Profile & Personal Settings", "Related Module", "Review your employment profile and customize personal notification preferences.", "online", "online-chat-settings-work", "/online/settings")
                        ],
                        Callouts:
                        [
                            new("tip", "External Applicants", "If you sign in with eFaas before being hired, PeopleAxis displays a 'Signed in (External Applicant)' card with a direct button to /careers where you can apply for open vacancies and accept job offers.")
                        ],
                        Faqs:
                        [
                            new("Why do I see 'No active employment found' after signing in?", "Your SSO login succeeded, but you have no active Job assignment in an organisation. Contact HR if you are an active staff member, or use the Careers Portal to apply for vacancies.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "online-home-dashboard",
                        Title: "Online Home Dashboard",
                        Summary: "Complete breakdown of every card on /online: Profile, Time Clock, Today's Attendance Status & Work Plan, Uneven Logs, Weekly Hours, Leave Balances, Work Handover Inbox, and Organisation Events.",
                        Route: "/online",
                        IconClass: "bi-house",
                        RequiredAccess: "Active Employee (Online Portal)",
                        EstimatedMinutes: "4 min",
                        Tags: ["home", "dashboard", "time clock", "work plan", "uneven logs", "weekly hours", "leave balance", "handover inbox", "events"],
                        WhatItIs: "Your personal daily command center. It aggregates live data from Attendance, Work Plans/Rosters, Leave, Work Handovers, and Organisation Events into modular cards so you can act on everything from one screen.",
                        HowItWorks: "When /online loads, each dashboard card queries your scoped backend endpoints in parallel. Clock punches from biometric devices or the Time Clock card update Today's Attendance Status, Today's Attendance Log, Weekly Worked Hours, and Uneven Logs in real time.",
                        TabsAndSubViews:
                        [
                            new("Profile Card", "Dashboard Header Area", "Displays your photo, full name, position title, department, and employee ID.", "Quick identity check and link to /profile."),
                            new("Time Clock Card", "Attendance Widget", "Shows live clock-in / clock-out controls (when web/geofenced clocking is enabled for your Work Type).", "Record clock-in/out events directly from the browser."),
                            new("Today's Attendance Status & Work Plan Cards", "Daily Status Row", "Displays your assigned shift/work plan for today, first check-in, latest check-out, and late/on-time status.", "Verify your scheduled shift hours and real-time attendance status."),
                            new("Today's Attendance Log & Uneven Logs Cards", "Clock Events Row", "Lists every raw clock punch today and flags any 'Uneven Logs' (missing pair such as clock-in without clock-out).", "Identify missing punches early and click through to submit an attendance correction."),
                            new("Weekly Worked Hours & Yearly Attendance Grid", "Analytics Row", "Visualizes total hours worked this week and a year-at-a-glance attendance heatmap.", "Monitor overtime buildup, absences, and attendance consistency."),
                            new("Leave Balance & Recent Leave Requests Cards", "Leave Summary Row", "Shows remaining days per leave type and the live status of your latest leave applications.", "Click through to /online/leaves to submit or track leave."),
                            new("Work Handover Inbox & Upcoming Events Cards", "Collaboration Row", "Alerts you to pending handover nominations from colleagues going on leave and upcoming organisation events/holidays.", "Accept/decline handover requests and stay informed of company events.")
                        ],
                        KeyCapabilities:
                        [
                            "Real-time clock-in/out and shift work-plan visibility",
                            "Early warning for Uneven Logs (missing clock pairs) before payroll cutoff",
                            "At-a-glance Leave Balance cards and Recent Leave status",
                            "Actionable Work Handover Inbox and Upcoming Organisation Events"
                        ],
                        Steps:
                        [
                            new(1, "Check Today's Work Plan & Attendance Status", "Open /online at the start of your shift to confirm your assigned shift times and verify your morning clock-in registered."),
                            new(2, "Resolve Any Uneven Logs", "If the Uneven Logs card flags an unpaired punch, click into Attendance (/online/attendance) to submit a correction or late check-in explanation."),
                            new(3, "Action Pending Handovers", "Check the Work Handover Inbox card and accept or review any colleague handovers so their leave approvals aren't delayed.")
                        ],
                        Screenshots:
                        [
                            new("online-home", "Online Portal Home Dashboard", "Employee Self-Service landing dashboard displaying attendance cards, work plan, leave balances, and quick actions.", $"{ImgBase}/online-home.png", "/online", ["Portal context badge (Online)", "Attendance & Work Plan cards", "Leave balances & Handover inbox"])
                        ],
                        RelatedTasks:
                        [
                            new("Attendance & Clock Events", "Related Module", "Inspect full monthly logs, missing punches, out-of-office, and official trips.", "online", "online-attendance", "/online/attendance"),
                            new("Leave & Work Handovers", "Related Module", "Apply for leave or manage colleague handovers.", "online", "online-leave-handovers", "/online/leaves")
                        ],
                        Callouts:
                        [
                            new("tip", "Stay Ahead of Payroll Cutoff", "Clearing Uneven Logs weekly prevents unexpected attendance deductions when HR runs monthly payroll.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "online-chat-settings-work",
                        Title: "Staff Chat, My Settings, My Work & Performance, Helpdesk & Support Center",
                        Summary: "Collaborate in Staff Chat with request references, manage personal tasks and KPIs in My Work & Performance, configure My Settings, and submit/track support tickets.",
                        Route: "/online/my-work",
                        IconClass: "bi-check2-square",
                        RequiredAccess: "Active Employee (Online Portal)",
                        EstimatedMinutes: "6 min",
                        Tags: ["chat", "group chat", "request reference", "my settings", "my work", "performance", "tasks", "helpdesk", "support center", "dhr connect", "intranet"],
                        WhatItIs: "The communication, personal productivity, preference, and support suite inside the Online Overview section—bringing together Staff Chat, My Settings, My Work & Performance, Helpdesk, Support Center, and the Organisation Hub / Intranet.",
                        HowItWorks: "Staff Chat persists direct and group conversations with optional Request Reference cards (respecting privacy so only authorized participants view sensitive HR request details). My Work & Performance syncs with the WorkManagement module where supervisors assign projects/tasks and evaluate performance. Helpdesk routes tickets to your organisation's Admin Helpdesk or the SuperAdmin Platform Helpdesk.",
                        TabsAndSubViews:
                        [
                            new("Staff Chat", "/online/chat", "Direct 1-to-1 and group messaging with colleagues, search, unread indicators, and linked HR request details.", "Start direct/group chats; attach request references; filter threads."),
                            new("My Settings", "/online/settings (or /my/settings)", "Personal workspace preferences, notification delivery settings, and display controls.", "Configure how and where you receive alerts."),
                            new("My Work & Performance", "/online/my-work", "Personal task board, assigned project deliverables, goal tracking, and performance review submissions.", "Update task status/progress; log deliverables; complete self-appraisals."),
                            new("Helpdesk", "/online/helpdesk", "Interactive ticket submission and live chat with IT/HR support agents.", "Create new support tickets; reply to agents; track resolution."),
                            new("Support Center", "/online/support-center", "Expanded support portal for authorized staff to browse FAQs and manage escalated support tickets.", "Search knowledge articles and track multi-ticket status."),
                            new("Organisation Hub / Intranet", "/online/intranet & /online/dhr-connect", "Internal organisational announcements, directory, and intranet news.", "Read company announcements and organisational updates.")
                        ],
                        KeyCapabilities:
                        [
                            "Privacy-aware Staff Chat with direct, group, and request-linked threads",
                            "Integrated WorkManagement task & performance goal tracking",
                            "Self-service Helpdesk ticketing plus floating Global Helpdesk Widget on every screen",
                            "Personal notification and workspace preference controls"
                        ],
                        Steps:
                        [
                            new(1, "Use Staff Chat", "Open Overview -> Chat (/online/chat). Select an existing conversation or start a new direct/group chat. Use the request filter to discuss specific pending requests."),
                            new(2, "Manage Tasks & Reviews in My Work", "Open Overview -> My Work & Performance (/online/my-work). Filter active tasks, update completion progress, and submit self-evaluation notes when a performance cycle is open."),
                            new(3, "Configure My Settings", "Open Overview -> My Settings (/online/settings) to tailor your personal preferences."),
                            new(4, "Submit a Helpdesk Ticket", "Open Overview -> Helpdesk (/online/helpdesk) or click the floating Helpdesk widget in the bottom-right corner. Choose a category, describe your issue, and track agent replies.")
                        ],
                        Screenshots:
                        [
                            new("online-my-work", "My Work & Performance Workspace", "Track assigned tasks, project deliverables, and performance evaluations.", $"{ImgBase}/online-my-work.png", "/online/my-work", ["Assigned tasks & status filters", "Performance cycle tracker", "Deliverable progress actions"]),
                            new("online-chat", "Staff Chat", "Direct and group messaging with privacy-scoped request references.", $"{ImgBase}/online-chat.png", "/online/chat", ["Direct & group thread list", "Request reference details", "Real-time message composer"])
                        ],
                        RelatedTasks:
                        [
                            new("Team Work & Performance Admin (Admin)", "Related Module", "How managers assign tasks, review deliverables, and run performance cycles.", "admin", "admin-iam-settings-governance", "/admin/work-management/team"),
                            new("Platform Helpdesk Support (SuperAdmin)", "Related Module", "How support agents triage and resolve tickets submitted via Helpdesk.", "superadmin", "super-shared-catalogues-helpdesk", "/superadmin/helpdesk")
                        ],
                        Callouts:
                        [
                            new("tip", "Floating Helpdesk Widget", "You do not need to leave your current page to ask for help—use the floating Helpdesk button in the bottom-right corner from any screen.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "online-time-leave",
                Title: "Time, Attendance, Duty Roster, Leave & Overtime",
                IconClass: "bi-clock",
                Description: "Every self-service workflow for daily attendance, clock corrections, out-of-office, official trips, break times, duty rosters, leave applications, work handovers, and overtime.",
                Articles:
                [
                    new GuideArticle(
                        Id: "online-attendance",
                        Title: "Attendance, Clock Events, Out-of-Office, Official Trips & Duty Roster",
                        Summary: "How biometric & web clock events are matched to your Work Plan, how to submit every attendance exception type, and how to view your published Duty Roster.",
                        Route: "/online/attendance",
                        IconClass: "bi-clock",
                        RequiredAccess: "Active Employee (Online Portal)",
                        EstimatedMinutes: "6 min",
                        Tags: ["attendance", "clock events", "late check-in", "missing punch", "out of office", "official trip", "break time", "organisation daily", "duty roster", "shifts"],
                        WhatItIs: "Your complete timekeeping workspace. It displays raw biometric/web clock punches matched against your assigned Work Plan or Duty Roster, and provides self-service forms for every attendance exception.",
                        HowItWorks: "Biometric devices push punches via HRM.AttendanceEdgeAgent (or web clocking via TimeClockCard). PeopleAxis matches each punch against your active Work Plan / Duty Roster shift. Late arrivals, early departures, or missing punches (Uneven Logs) appear as exceptions until you submit—and your supervisor approves—an Attendance Request, Out-of-Office Request, Official Trip, or Break-Time Request.",
                        Prerequisites:
                        [
                            new("Assigned Work Plan or Duty Roster", "Prerequisite", "HR/Supervisors must assign you a Work Plan template or publish a Duty Roster before attendance rules and late thresholds calculate accurately.", "admin", "admin-attendance-roster-overtime", "/admin/hr/work-planning/duty-roster"),
                            new("Biometric Enrollment Number", "Prerequisite", "For physical biometric devices, your Staff Enrollment Number must be mapped in Admin/SuperAdmin user settings.", "admin", "admin-staff-management", "/admin/hr/staff/manage")
                        ],
                        TabsAndSubViews:
                        [
                            new("My Attendance Grid", "/online/attendance", "Monthly/daily table showing scheduled shift, clock-in, clock-out, late minutes, worked hours, and status.", "Filter by date range; inspect daily calculation details."),
                            new("My Clock Events Panel", "Inside /online/attendance", "Lists raw timestamped clock events synced from biometric devices or web clock.", "Verify whether a device punch arrived and check its device source."),
                            new("Attendance / Late Check-In Requests", "/online/attendance (Requests tab)", "Submit justifications for late check-ins or missed clock punches.", "Create request with date, time, reason, and attachment; track approval."),
                            new("Out-of-Office Request", "/online/attendance/out-of-office-request", "Request short-duration official absences during working hours (e.g., external meetings, site visits).", "Specify departure/return times and location; submit for supervisor approval."),
                            new("Official Trip Request", "/online/attendance/official-request", "Request multi-day official travel or external duty assignments.", "Enter travel dates, destination, and supporting approval memo."),
                            new("Break-Time Request", "/online/break-time-request", "Request special/extended break allowances (e.g., feeding/medical breaks).", "Submit recurring or dated break-time requests."),
                            new("Organisation Daily View", "/online/attendance/organisation-daily", "Team/organisation daily presence snapshot (based on your visibility scope).", "See who is present, on leave, or on official trip today."),
                            new("Duty Roster", "/online/duty-roster", "Published shift calendar showing your upcoming shifts, off-days, and shift codes.", "Review monthly roster schedule and shift timings.")
                        ],
                        FieldGuide:
                        [
                            new("Shift / Work Plan", "Assigned in Admin -> Staff Schedules or Duty Roster", "Determines expected check-in/out times, grace period, and overtime eligibility."),
                            new("Approver Chain", "Configured in Developer -> Approval Workflows & Admin -> Supervisors", "Automatically routes your attendance request to your assigned Supervisor and HR.")
                        ],
                        KeyCapabilities:
                        [
                            "End-to-end visibility of raw clock punches and matched daily attendance",
                            "Dedicated request forms for Late Check-In, Out-of-Office, Official Trips, and Break Time",
                            "Published Duty Roster calendar for shift-based staff",
                            "Automatic reconciliation with payroll once exceptions are approved"
                        ],
                        Steps:
                        [
                            new(1, "Review Monthly Attendance", "Go to Time & Leave -> Attendance (/online/attendance) and select the month. Check any highlighted late, absent, or uneven-log rows."),
                            new(2, "Verify Raw Clock Events", "Open the Clock Events panel to confirm whether your biometric punch was received from the device."),
                            new(3, "Submit the Appropriate Exception Request", "Open the matching request view (Attendance Request, Out-of-Office at /online/attendance/out-of-office-request, Official Trip at /online/attendance/official-request, or Break Time at /online/break-time-request), fill in times and justification, and submit."),
                            new(4, "Check Your Duty Roster", "Open Time & Leave -> Duty Roster (/online/duty-roster) before each week/month to confirm your published shift schedule.")
                        ],
                        Screenshots:
                        [
                            new("online-attendance", "Employee Attendance Workspace", "View daily attendance records, clock events, and submit attendance exceptions.", $"{ImgBase}/online-attendance.png", "/online/attendance", ["Monthly/daily attendance grid", "Raw clock event matching", "Exception & trip request actions"])
                        ],
                        RelatedTasks:
                        [
                            new("Admin Attendance Reconciliation", "Downstream", "How HR reviews your submitted attendance exceptions and resolves uneven logs.", "admin", "admin-attendance-roster-overtime", "/admin/attendance/manage-attendance"),
                            new("Overtime Claims", "Related Module", "Claim overtime hours validated against your actual clock-out events.", "online", "online-overtime", "/online/ot")
                        ],
                        Callouts:
                        [
                            new("important", "Submit Before Monthly Cutoff", "Approved attendance exceptions directly prevent late/absence deductions during monthly Payroll calculation. Submit them before HR locks attendance.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "online-leave-handovers",
                        Title: "Leave Applications, Leave Types, Change Requests & Work Handovers",
                        Summary: "How leave entitlements work, every leave form type (Annual, Sick, Family, Maternity, No Pay, Official Trip), leave change/cancellation requests, printable receipts, and the Work Handover workflow.",
                        Route: "/online/leaves",
                        IconClass: "bi-calendar3",
                        RequiredAccess: "Active Employee (Online Portal)",
                        EstimatedMinutes: "6 min",
                        Tags: ["leave", "annual leave", "sick leave", "family leave", "maternity leave", "no pay leave", "leave balance", "leave change", "work handover", "leave receipt"],
                        WhatItIs: "Your complete leave self-service portal. It displays your real-time leave balances, provides tailored application forms for each leave category, handles leave modifications/cancellations, and coordinates Work Handovers with colleagues.",
                        HowItWorks: "Your available leave types and day quotas come from your Job Type Leave Set and individual Staff Leave Assignment (configured by HR/SuperAdmin). When you submit a leave request, PeopleAxis checks available balance, date overlaps, and organisation handover rules. If a handover is required, the request routes to your nominated colleague first (via /online/leave-handovers), then to your Supervisor, and finally to HR. Once approved, balances deduct automatically and a printable Leave Receipt is generated.",
                        Prerequisites:
                        [
                            new("Assigned Leave Types & Accruals", "Prerequisite", "HR must assign leave types to your staff profile (or via your Job Type's Leave Set) before those leave types appear in New Leave.", "admin", "admin-attendance-roster-overtime", "/admin/my/workspace/leave"),
                            new("Assigned Supervisor", "Prerequisite", "Your profile must have an active Supervisor so leave approvals route properly.", "admin", "admin-iam-settings-governance", "/admin/hr/supervisors")
                        ],
                        TabsAndSubViews:
                        [
                            new("Leave Balance & Calendar Cards", "/online/leaves (Overview)", "Shows Entitled, Used, Pending, and Available days per leave type plus a personal leave calendar.", "Verify remaining days before applying."),
                            new("New Leave Application", "/online/leaves (New Leave)", "Dynamic form that adapts fields based on Leave Type: AnnualLeaveForm, SickLeaveForm (medical cert), FamilyLeaveForm, MaternityLeaveForm, NoPayLeaveForm, OfficialTripForm, or DefaultLeaveForm.", "Select leave type, dates, contact address, attach documents, and add handover tasks."),
                            new("My Leave Applications & Leave Receipt", "/online/leaves (History)", "Lists all past and active leave requests with status badges, approval timeline, and printable Leave Receipt.", "Track approval stage; download/print approved Leave Receipt."),
                            new("Leave Change Requests", "/online/leaves (Change Requests)", "Modify dates, shorten, or cancel an already-submitted or approved leave.", "Submit a formal change/cancellation request with reason."),
                            new("Work Handovers", "/online/leave-handovers", "Two-way handover hub: track handovers you nominated for your own leave AND accept/review handovers assigned to you by colleagues.", "Add handover tasks; accept or decline incoming colleague handovers.")
                        ],
                        FieldGuide:
                        [
                            new("Leave Type Dropdown", "Staff Leave Types + Job Type Leave Sets", "Controls which form fields appear, whether medical documents are mandatory, and whether balance is deducted."),
                            new("Handover Nominee & Tasks", "Organisation Handover Rules (Admin -> Settings)", "Some leave types/durations require nominating a colleague and listing handover tasks before submission is allowed."),
                            new("Contact Address on Leave", "Leave Address Card", "Optional/required emergency contact details while away on leave.")
                        ],
                        KeyCapabilities:
                        [
                            "Real-time leave balance tracking across all entitled leave types",
                            "Specialized forms for Annual, Sick, Family, Maternity, No Pay, and Official Trip leave",
                            "Built-in Handover Task Editor and colleague acceptance workflow",
                            "Leave Change / Cancellation requests and printable Leave Receipts"
                        ],
                        Steps:
                        [
                            new(1, "Check Leave Balances", "Open Time & Leave -> Leave (/online/leaves) and review your Leave Balance cards to confirm sufficient available days."),
                            new(2, "Start a New Leave Application", "Click New Leave, choose the Leave Type, and pick Start and End dates. The form automatically calculates working days excluding weekends/holidays per policy."),
                            new(3, "Attach Documents & Add Handover", "Upload supporting documents (such as a medical certificate for Sick Leave). If required, nominate a colleague and enter handover tasks in the Handover Task Editor."),
                            new(4, "Submit & Monitor Handover/Approvals", "Submit the application. Notify your handover nominee to accept it under Time & Leave -> Work Handovers (/online/leave-handovers). Once accepted, it routes automatically to your Supervisor and HR."),
                            new(5, "Modify or Print Receipt", "Use Leave Change Requests if plans change, or open an approved leave to print your official Leave Receipt.")
                        ],
                        Screenshots:
                        [
                            new("online-leaves", "Leave Management & Balances", "View leave entitlements, submit tailored leave forms, and track approvals.", $"{ImgBase}/online-leaves.png", "/online/leaves", ["Leave balance summary cards", "Dynamic New Leave form", "Leave history & status badges"])
                        ],
                        RelatedTasks:
                        [
                            new("Admin Leave Management & Policies", "Downstream", "How supervisors and HR approve leave, manage carry-forward/accrual rules, and configure leave types.", "admin", "admin-attendance-roster-overtime", "/admin/my/workspace/leave")
                        ],
                        Callouts:
                        [
                            new("tip", "Check Work Handovers Promptly", "When a colleague nominates you as their cover, accept the request in /online/leave-handovers promptly so their leave approval workflow can proceed.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "online-overtime",
                        Title: "Overtime Pre-Approval & Claims",
                        Summary: "How overtime eligibility is governed by your Job Type & Employment Policy, how to submit overtime requests, and how approved hours flow into Payroll.",
                        Route: "/online/ot",
                        IconClass: "bi-graph-up-arrow",
                        RequiredAccess: "Active Employee (Online Portal)",
                        EstimatedMinutes: "4 min",
                        Tags: ["overtime", "ot", "extra hours", "pre-approval", "claims", "payroll"],
                        WhatItIs: "The self-service overtime module for submitting extra hours worked beyond your scheduled shift and tracking supervisor/HR approval.",
                        HowItWorks: "Overtime eligibility, multiplier rates (weekday vs. weekend/public holiday), and monthly caps are configured on your Job Type (/superadmin/job-types -> Overtime Settings) and Employment Policies. When you submit an overtime request on /online/ot or /online/overtime-requests, PeopleAxis cross-checks your actual biometric clock-in/out punches for that date. Approved claims are picked up automatically by the monthly Payroll run.",
                        Prerequisites:
                        [
                            new("Overtime-Eligible Job Type", "Prerequisite", "Your Job Type must have Overtime Settings enabled.", "superadmin", "super-shared-catalogues-helpdesk", "/superadmin/job-types"),
                            new("Recorded Clock Punches", "Prerequisite", "Your actual clock-in/out punches for the overtime period should be recorded in Attendance so HR can verify hours.", "online", "online-attendance", "/online/attendance")
                        ],
                        TabsAndSubViews:
                        [
                            new("New Overtime Request", "/online/ot (Left Panel)", "Submit date, start/end time, task justification, and pre-approval/claim details.", "Validate hours and submit to supervisor."),
                            new("Overtime Request History", "/online/ot (Right Panel)", "Selectable list of all submitted overtime requests with status badges (Pending, Approved, Rejected, Processed).", "Inspect approval remarks, edit drafts, or cancel pending requests."),
                            new("Unified Overtime Requests View", "/online/overtime-requests", "Full-featured overtime requests workspace with filters and Full Width / Shrink View toggle.", "Filter by month/status and review calculated hours.")
                        ],
                        KeyCapabilities:
                        [
                            "Overtime pre-approval and post-work claim submission",
                            "Cross-checking against scheduled shift and actual clock punches",
                            "Automatic inclusion of approved overtime in monthly payroll"
                        ],
                        Steps:
                        [
                            new(1, "Open Overtime", "Navigate to Time & Leave -> Overtime (/online/ot)."),
                            new(2, "Enter Overtime Details", "Select the work date, enter start and end times, and describe the work completed."),
                            new(3, "Submit & Track", "Submit the request and monitor its approval status in the history panel. Approved entries appear on your next payslip.")
                        ],
                        Screenshots:
                        [
                            new("online-ot", "Overtime Requests", "Submit and monitor employee overtime requests and approval history.", $"{ImgBase}/online-ot.png", "/online/ot", ["Full Width / Shrink View toggle", "Overtime submission form", "Selectable request history"])
                        ],
                        RelatedTasks:
                        [
                            new("Admin Overtime Verification", "Downstream", "How supervisors and HR verify overtime against clock logs and approve for payroll.", "admin", "admin-attendance-roster-overtime", "/admin/attendance/manage-overtimes"),
                            new("My Payslips", "Downstream", "Verify paid overtime earnings on your monthly payslip.", "online", "online-payslips-finance", "/online/payslips")
                        ],
                        Callouts:
                        [
                            new("note", "Pre-Approval Policy", "If your organisation requires overtime pre-approval, submit your request BEFORE working extra hours to avoid rejection.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "online-pay-benefits",
                Title: "Pay, Payslips, Allowances & Goods Loans",
                IconClass: "bi-wallet2",
                Description: "Inspect monthly payslips, recurring allowances/deductions, and staff goods loans.",
                Articles:
                [
                    new GuideArticle(
                        Id: "online-payslips-finance",
                        Title: "My Payslips, Allowances & Deductions, and Goods Loans",
                        Summary: "How payroll publishes payslips, how to inspect itemized earnings and deductions, and how to apply for and track staff Goods Loans.",
                        Route: "/online/payslips",
                        IconClass: "bi-receipt",
                        RequiredAccess: "Active Employee (Online Portal)",
                        EstimatedMinutes: "5 min",
                        Tags: ["payslips", "salary", "earnings", "allowances", "deductions", "goods loans", "installments", "tax"],
                        WhatItIs: "Your personal compensation and benefits suite covering published monthly Payslips, active Allowances & Deductions, and staff Goods Loans.",
                        HowItWorks: "When HR/Finance finalizes and publishes a monthly Payroll run (/admin/payroll/payroll), your itemized payslip (Basic Pay + Position Allowances + Recurring/One-off Allowances + Overtime - Statutory/Attendance/Loan Deductions = Net Pay) becomes immediately available on /online/payslips. Goods Loans approved by Admin automatically create monthly installment deductions until fully repaid.",
                        TabsAndSubViews:
                        [
                            new("My Payslips", "/online/payslips (or /online/my-payslips)", "Lists all published pay periods with gross pay, deductions, net pay, and a full printable payslip statement.", "Select period; inspect line items; print or save PDF."),
                            new("Allowances & Deductions", "/online/allowances-deductions", "Read-only breakdown of your active recurring allowances, position allowances, and scheduled deductions with effective dates.", "Verify salary components and end dates."),
                            new("Goods Loans", "/online/goods-loans", "Apply for staff goods/purchase loans and track approval status, principal, monthly installment, and remaining balance.", "Submit loan request; monitor repayment schedule.")
                        ],
                        FieldGuide:
                        [
                            new("Basic Pay & Position Allowances", "Assigned Position (Pay Frameworks) + Staff Profile", "Automatically inherited from your active Position in Pay Frameworks unless overridden by HR."),
                            new("Bank Account", "Staff Profile -> Bank Accounts Tab (Admin)", "Determines where your net salary is disbursed during payroll bank-sheet export.")
                        ],
                        KeyCapabilities:
                        [
                            "Instant access to historical and current printable PDF payslips",
                            "Transparent view of every active allowance and deduction",
                            "Self-service Goods Loan application and repayment tracking"
                        ],
                        Steps:
                        [
                            new(1, "View & Download Payslips", "Open Pay & Benefits -> My Payslips (/online/payslips). Select the year and month, inspect itemized earnings/deductions, and click Print / Download."),
                            new(2, "Check Active Allowances & Deductions", "Open Pay & Benefits -> Allowances & Deductions (/online/allowances-deductions) to confirm all allowances and deductions match your contract."),
                            new(3, "Apply for a Goods Loan", "Open Pay & Benefits -> Goods Loans (/online/goods-loans), submit a new loan request with amount/vendor details, and track approval and monthly deductions.")
                        ],
                        Screenshots:
                        [
                            new("online-payslips", "My Payslips", "Inspect monthly payslip breakdown and download printable salary statements.", $"{ImgBase}/online-payslips.png", "/online/payslips", ["Pay period selector", "Earnings & deductions breakdown", "Print / export payslip action"])
                        ],
                        RelatedTasks:
                        [
                            new("Admin Payroll Administration", "Upstream", "How Finance/HR calculates, reviews, and publishes monthly payslips.", "admin", "admin-payroll-finance", "/admin/payroll/payroll")
                        ],
                        Callouts:
                        [
                            new("note", "Missing Payslip?", "Payslips only appear once Finance finalizes and publishes the pay period. Contact HR/Finance if a past period is missing.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "online-services-assets",
                Title: "Services, Assets, Certificates, Documents & Signature",
                IconClass: "bi-box-seam",
                Description: "Request office items, view assigned assets, request QR-verified certificates, sign position contracts, and configure your digital signature.",
                Articles:
                [
                    new GuideArticle(
                        Id: "online-item-requests-assets",
                        Title: "Item Requests & My Assets",
                        Summary: "How to request stationery, consumables, or equipment from the organisation catalog and inspect every company asset assigned to you.",
                        Route: "/online/item-requests",
                        IconClass: "bi-box-seam",
                        RequiredAccess: "Active Employee (Online Portal)",
                        EstimatedMinutes: "4 min",
                        Tags: ["item requests", "stationery", "equipment", "assets", "my assets", "inventory", "clearance"],
                        WhatItIs: "The staff supply and asset self-service suite. Item Requests (/online/item-requests) is also the official visual design reference for PeopleAxis's 2-panel workspace layout.",
                        HowItWorks: "HR/Store Admins maintain the Item Catalogue (/admin/hr/items). When you submit an Item Request, it enters the approval and store fulfillment queue. Consumables are issued directly; tracked equipment (laptops, monitors, IDs) is recorded on your My Assets register (/online/my-assets) and checked during exit clearance if you separate.",
                        Prerequisites:
                        [
                            new("Item Catalogue Populated", "Prerequisite", "Admins must add items and stock quantities in Items & Assets before they appear in the Item Request catalog.", "admin", "admin-items-certificates-docs", "/admin/hr/items")
                        ],
                        TabsAndSubViews:
                        [
                            new("Item Requests — Left Panel", "/online/item-requests", "Create a new item request (pick items, quantities, justification) or inspect the full line-item details of a selected request.", "Add items; submit request; review approval remarks."),
                            new("Item Requests — Right Panel", "/online/item-requests", "Selectable history cards showing all your requests with reference codes and status pills (Pending, Approved, Issued, Rejected).", "Filter history; click any card to inspect details on the left."),
                            new("My Assets", "/online/my-assets", "Register of all company hardware/assets currently assigned to you with serial numbers, issue dates, service records, and condition.", "Acknowledge receipt of assets; review assigned equipment.")
                        ],
                        KeyCapabilities:
                        [
                            "2-panel request creation and history workspace with Full Width / Shrink View toggle",
                            "Real-time stock/catalog selection and multi-item requests",
                            "Complete personal register of assigned assets with serial numbers"
                        ],
                        Steps:
                        [
                            new(1, "Create an Item Request", "Open Services & Assets -> Item Requests (/online/item-requests). Click New Request, select items and quantities, add justification, and submit."),
                            new(2, "Track Fulfillment", "Select any card in the right-hand Request History panel to view approval and issuance progress."),
                            new(3, "Inspect Assigned Assets", "Open Services & Assets -> My Assets (/online/my-assets) to view all equipment currently assigned under your name.")
                        ],
                        Screenshots:
                        [
                            new("online-item-requests", "Item Requests (Design Reference Workspace)", "2-panel staff item request workspace with request form/details on the left and selectable history cards on the right.", $"{ImgBase}/online-item-requests.png", "/online/item-requests", ["Compact header with Full Width toggle", "Left panel request details & form", "Right panel selectable request history"])
                        ],
                        RelatedTasks:
                        [
                            new("Admin Items & Assets Management", "Downstream", "How store/HR admins manage the item catalogue, fulfill requests, and print asset clearance sheets.", "admin", "admin-items-certificates-docs", "/admin/hr/items")
                        ],
                        Callouts:
                        [
                            new("tip", "Exit Clearance", "All items listed in My Assets must be returned and cleared by Admin before a Staff Separation workflow can finalize.")
                        ]
                    ),
                    new GuideArticle(
                        Id: "online-documents-certificates-signature",
                        Title: "Certificates, My Documents, Position Contracts & My Signature",
                        Summary: "Set up your digital signature, view and sign Position Contracts, manage personal HR documents, and request tamper-evident QR-verified certificates.",
                        Route: "/online/documents",
                        IconClass: "bi-folder2-open",
                        RequiredAccess: "Active Employee (Online Portal); Public verification at /verify & /verify/certificate",
                        EstimatedMinutes: "5 min",
                        Tags: ["certificates", "qr verification", "documents", "position contracts", "contracts", "digital signature", "verify"],
                        WhatItIs: "Your official HR records, digital signing, and verifiable certificate hub.",
                        HowItWorks: "Once you register your signature in My Signature (/online/signature), you can digitally sign Position Contracts inside My Documents (?tab=contracts). When you request an Employment or Salary Certificate (/online/certificates), HR generates a PDF stamped with a cryptographic verification token and QR code that any external party (bank, embassy, landlord) can verify publicly at /verify/certificate/{Token} or /verify/{Code}.",
                        TabsAndSubViews:
                        [
                            new("Certificates", "/online/certificates", "Request official employment, salary, or custom HR certificates and download issued PDFs.", "Choose template; enter addressee/purpose; download verified PDF."),
                            new("My Documents", "/online/documents", "Personal vault of uploaded HR documents categorized by Document Type.", "Filter, preview, and download personal records."),
                            new("Position Contracts", "/online/documents?tab=contracts", "Dedicated tab listing your employment and position contracts with signing status.", "Review contract terms and apply your digital signature."),
                            new("My Signature", "/online/signature", "Interactive signature pad to draw or upload your official signature for contract signing.", "Draw/upload signature; save or update."),
                            new("Public Verification Pages", "/verify & /verify/certificate", "Publicly accessible verification pages (no login required) for validating signatures and QR certificates.", "Enter verification code or scan QR to confirm authenticity.")
                        ],
                        KeyCapabilities:
                        [
                            "Tamper-evident QR-verified HR certificates",
                            "Digital signature capture and contract signing",
                            "Organized personal document vault synced with HR Document Centre"
                        ],
                        Steps:
                        [
                            new(1, "Save Your Digital Signature", "Open Services & Assets -> My Signature (/online/signature), draw or upload your signature, and save."),
                            new(2, "Review & Sign Position Contracts", "Open Services & Assets -> Position Contracts (/online/documents?tab=contracts) to read and digitally sign pending contracts."),
                            new(3, "Request an Official Certificate", "Open Services & Assets -> Certificates (/online/certificates), pick the certificate type, specify the addressee, and submit. Download the QR-verified PDF once issued by HR.")
                        ],
                        Screenshots:
                        [
                            new("online-documents", "My Documents & Position Contracts", "Personal document vault and employment contract signing workspace.", $"{ImgBase}/online-documents.png", "/online/documents", ["Documents & Contracts tabs", "Download and signature status", "Document type filter"])
                        ],
                        RelatedTasks:
                        [
                            new("Admin Certificates & Document Centre", "Upstream/Downstream", "How HR creates document types, uploads contracts, and approves certificate requests.", "admin", "admin-items-certificates-docs", "/admin/hr/certificates")
                        ],
                        Callouts:
                        [
                            new("important", "Public Verification Safety", "Verification links only confirm document authenticity and issuer metadata; they never expose private employee records.")
                        ]
                    )
                ]
            ),
            new GuideSection(
                Id: "online-career-hr",
                Title: "Career, Talent, Transfers, Separation & Leadership",
                IconClass: "bi-award",
                Description: "Participate in talent assessments, apply for internal vacancies, request transfers, supervisor/position changes, separation, and act under delegated leadership.",
                Articles:
                [
                    new GuideArticle(
                        Id: "online-talent-career",
                        Title: "Talent Management, Internal Vacancies, Transfers, Separation & Leadership",
                        Summary: "Complete breakdown of career mobility, talent assessments, resignation/separation, position/supervisor change requests, and delegated leadership workspace.",
                        Route: "/online/talent",
                        IconClass: "bi-grid-3x3-gap",
                        RequiredAccess: "Active Employee (Online Portal); Leadership tab requires active Leadership Authority",
                        EstimatedMinutes: "6 min",
                        Tags: ["talent", "assessments", "internal vacancies", "recruitment", "transfers", "separation", "resignation", "position request", "supervisor request", "leadership"],
                        WhatItIs: "Your career development, internal mobility, exit management, and acting-leadership suite.",
                        HowItWorks: "Talent assessments are launched by HR (/admin/hr/talent) and appear in /online/talent for self-evaluation. Internal Vacancies (/online/recruitment) pull live published vacancies from Recruitment (/admin/hr/recruitment) and pre-fill your employee profile when applying. Transfers, Separations, Position Requests, and Supervisor Change Requests all run through PeopleAxis's approval workflow engine with full audit history.",
                        TabsAndSubViews:
                        [
                            new("Talent Management", "/online/talent & /online/talent/assessments/{Id}", "Lists assigned talent/competency assessment cycles, deadlines, and self-assessment forms.", "Open assessment; rate competencies; submit review."),
                            new("Internal Vacancies", "/online/recruitment", "Browse vacancies open to internal staff, view position requirements, apply, view merit results, and accept offers.", "Apply directly; track application stage; respond to offers."),
                            new("Staff Transfers", "/online/staff-transfers", "Request transfer to another department, unit, or location and track release/acceptance approvals.", "Submit transfer request; monitor status."),
                            new("Staff Separation", "/online/staff-separation", "Initiate formal resignation/separation, specify last working day, and track clearance checklist.", "Submit separation notice; track asset/finance clearance."),
                            new("Position & Supervisor Requests", "/online/staff-position-requests & /online/supervisor-requests", "Self-service forms to request position updates or reporting-supervisor changes.", "Submit change request for HR/management review."),
                            new("Leadership Workspace", "/online/leadership", "Visible only when HR delegates acting leadership authority to you.", "Review and approve requests on behalf of the delegated leader.")
                        ],
                        KeyCapabilities:
                        [
                            "Self-assessment participation in organisational talent cycles",
                            "One-click internal vacancy applications and digital offer acceptance",
                            "Structured transfer, separation, position, and supervisor change workflows",
                            "Time-bound acting leadership delegation workspace"
                        ],
                        Steps:
                        [
                            new(1, "Complete Talent Assessments", "Open Career & HR -> Talent Management (/online/talent) and open any active assessment cycle to complete your submission before the deadline."),
                            new(2, "Apply for Internal Vacancies", "Open Career & HR -> Internal Vacancies (/online/recruitment), review the Position requirements, and submit your application."),
                            new(3, "Request Transfers or Separation", "Use Career & HR -> Transfers (/online/staff-transfers) or Separation (/online/staff-separation) to start formal mobility or exit workflows."),
                            new(4, "Exercise Delegated Authority (If Appointed)", "If appointed as an acting supervisor/head, open Career & HR -> Leadership (/online/leadership) to action delegated approvals.")
                        ],
                        Screenshots:
                        [
                            new("online-talent", "Employee Talent Management", "View active talent cycles, assessments, and development feedback.", $"{ImgBase}/online-talent.png", "/online/talent", ["Active talent assessments", "Submission status & deadlines", "Career development indicators"])
                        ],
                        RelatedTasks:
                        [
                            new("Admin Recruitment Lifecycle", "Upstream", "How HR creates requisitions, vacancies, merit lists, and offers.", "admin", "admin-recruitment-talent", "/admin/hr/recruitment"),
                            new("Admin Leadership Delegation", "Upstream", "How HR grants temporary acting leadership authority.", "admin", "admin-staff-management", "/admin/settings/leadership/management")
                        ],
                        Callouts:
                        [
                            new("note", "Visibility of Leadership Link", "The Leadership item only appears in your sidebar when an active Leadership Authority delegation is currently in effect for your account.")
                        ]
                    )
                ]
            )
        ]
    );
}
