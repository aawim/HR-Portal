# PeopleAxis Commercial Subscription Model

## Configurable Commercial Editions
All pricing, limits, trial durations, grace periods, and features are stored in `SAAS_SubscriptionPlans` and `SAAS_PlanFeatures` and configurable by platform administrators via `ISubscriptionService.SavePlanAsync`.

| Edition (`PlanCode`) | Target Segment | Default Max Orgs | Default Trial | Highlighted Capabilities |
|---|---|---|---|---|
| `essentials` | Small businesses | 1 | 14 days | Core HR, Employee Self-Service, Attendance, Leave |
| `professional` | Growing organisations | 1 | 14 days | Essentials + Payroll, Advanced Scheduling, Recruitment, Workflows |
| `business` | Medium & large organisations | 3 | 14 days | Professional + Talent/Performance, Assets, Projects/Tasks, Intranet, Advanced Insights |
| `enterprise` | Large enterprises, resorts & groups | Unlimited (`0`) | 30 days | Business + Multi-Organisation, Custom Branding, Enterprise SSO, AI Assistant |

## Lifecycle & Data Preservation
- Supported statuses: `Trial`, `Active`, `PastDue`, `GracePeriod`, `Suspended`, `Cancelled`, `Expired`.
- Supports `Monthly` and `Annual` cycles, `PerEmployee`, `FlatRate`, `Tiered`, and `UsageBased` pricing models, percentage discounts, and promo codes.
- **No Silent Data Deletion**: Subscription expiry or suspension transitions the workspace into controlled read-only mode (`IsReadOnlyDueToExpiry = true`), preserving all customer records for export or reactivation.
