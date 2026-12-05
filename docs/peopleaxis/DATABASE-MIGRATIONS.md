# PeopleAxis Database Migrations & Table Naming

## Safe Rebranding Policy
- Zero existing production tables were renamed or dropped.
- All historical migrations and legacy schemas (`BE_`, `PF_`, `PAY_`, `AR_`, `DMS_`, `AM_`, `ST_`, `SEP_`, `TL_`, `WF_`, `AC_`, etc.) remain 100% intact.

## Additive Commercial SaaS Schema
- Script: `HRM.Api/Database/Scripts/20261205_PeopleAxisSaaSPlatform.sql` (idempotent `IF OBJECT_ID(...) IS NULL` guards).
- Registry updated: `HRM.Api/Database/Scripts/TableNaming.md`.
- Physical prefix: `SAAS_` (PascalCase plural names):
  - `SAAS_Tenants`
  - `SAAS_TenantOrganisations`
  - `SAAS_TenantBrandings`
  - `SAAS_SubscriptionPlans`
  - `SAAS_PlanFeatures`
  - `SAAS_TenantSubscriptions`
  - `SAAS_SubscriptionHistories`
  - `SAAS_TenantFeatureOverrides`
  - `SAAS_BillingAccounts`
  - `SAAS_Invoices`
  - `SAAS_PaymentTransactions`
  - `SAAS_UsageRecords`
  - `SAAS_TenantOnboardingSessions`
  - `SAAS_PlatformSupportAccessGrants`
  - `SAAS_PlatformAuditLogs`
