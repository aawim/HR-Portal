# PeopleAxis Feature Entitlement Engine

## Dual-Check Enforcement (`IFeatureEntitlementService`)
Every feature evaluation requires **both**:
1. **Subscription Entitlement**: Active/Trial/GracePeriod subscription whose plan (or tenant override) enables the feature key.
2. **User Permission**: Authenticated user holds the required RBAC/scope permission.

Subscription access never automatically grants user-level authorisation.

## Stable Feature Keys (`HRM.Core/Constants/FeatureKeys.cs`)
- `core.employees`
- `time.attendance`
- `time.advanced-scheduling`
- `leave.management`
- `payroll.processing`
- `recruitment.management`
- `talent.performance`
- `work.projects`
- `assets.management`
- `connect.intranet`
- `insights.advanced`
- `ai.assistant`
- `enterprise.multi-organisation`
- `enterprise.custom-branding`
- `enterprise.sso`

## Upgrade UX
When a feature is unavailable due to subscription tier, `FeatureEntitlementResult.RequiredPlanCode` identifies the minimum eligible edition, allowing `FeatureGateBanner.razor` to display upgrade guidance without exposing any restricted tenant data.
