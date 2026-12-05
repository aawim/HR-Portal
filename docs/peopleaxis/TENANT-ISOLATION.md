# PeopleAxis Tenant Isolation Model

## Core Isolation Rules
1. **Server-Side Tenant Resolution Only**: `PeopleAxisSaaSController` resolves tenant/organisation context exclusively from `IUserAccessService` authenticated server context. Client-submitted `TenantId` fields are ignored on write operations (`SaveTenantBranding`).
2. **Branding Isolation**: `BrandingService.MergeBranding` validates `tenant.TenantId == tenantId.Value` before applying any override, sanitises URLs (relative `/` or `https://` only), and validates hex colours against strict regex.
3. **Database Schema Isolation**: All new SaaS entities (`SAAS_TenantOrganisations`, `SAAS_TenantBrandings`, `SAAS_TenantSubscriptions`, `SAAS_TenantFeatureOverrides`, `SAAS_Invoices`, `SAAS_UsageRecords`, `SAAS_PlatformSupportAccessGrants`) are keyed by `TenantId` with foreign keys to `SAAS_Tenants`.
4. **Controlled Platform Support Access**: Platform administrators do not automatically gain unrestricted access to customer employee data. Access requires an explicit, time-limited (15–240 minutes), reason-audited grant via `IPlatformAdminService.GrantSupportAccessAsync` (`SAAS_PlatformSupportAccessGrants`).
5. **Existing Organisational Access Scopes Preserved**: Continues enforcing `AC_UserAccessScopes`, `AC_StaffAccessPolicies`, and `OrganisationalAccessScopeResolver` across all HR, payroll, attendance, and recruitment modules.
