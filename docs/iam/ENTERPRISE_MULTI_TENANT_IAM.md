# PeopleAxis — Enterprise Multi-Tenant Identity & Access Management (IAM)

## 1. Existing Architecture Assessment & Reused Components
- **Reused & Preserved**:
  - `EfaasAuthentication.cs` (Maldives eFaas OIDC authentication preserved intact for government organisations; optional for commercial tenants).
  - `EffectivePermissionService`, `UserAccessService`, `PermissionSettingsService`, and `AC_UserAccessScopes` (retained for backward compatibility during progressive migration).
  - `PeopleAxisSaaSService` (`IFeatureEntitlementService`, `ISubscriptionService`, `ITenantLimitService`) integrated directly into `EnterprisePermissionEvaluator`.
  - `HRM.AuditLogs`, `HRM.ActivityLogs`, `HRM.Communications`, and `SuperAdminPortalPage.razor` (`#ADD8E6` light-blue platform theme vs `#008080` teal Admin theme).

## 2. Updated Modular Solution Architecture
- `HRM.IdentityAccess.Contracts` — Shared IAM enums, DTOs, `IPermissionEvaluator`, and `IIamAdministrationService` (referenced by both `HRM.Api` and `HRM.UI` with zero circular dependencies).
- `HRM.IdentityAccess` — Standalone modular IAM engine (hosted initially inside `HRM.Api`, extractable later into a dedicated microservice):
  - `Permissions/MasterPermissionCatalogue.cs` (43 dot-notation permissions, 11 versioned role templates, mandatory Separation of Duty rules).
  - `Authorization/IamDataStore.cs` & `EnterprisePermissionEvaluator.cs` (default-deny 10-step evaluation pipeline with scoped role binding and versioned cache invalidation).
  - `Delegation/IamAdministrationService.cs` (tenant isolation, delegation ceilings, privilege-escalation prevention, single-use SHA-256 invitations, Maker-Checker approvals, controlled support access, service accounts, access reviews, employee lifecycle hooks).
- `Tests/HRM.IdentityAccess.Tests` — Automated security & isolation test suite.

## 3. Database Schema & Migration (`IAM_` Prefix)
- Idempotent SQL script: `HRM.Api/Database/Scripts/20261205_EnterpriseMultiTenantIAM.sql` (embedded resource + startup bootstrapper).
- EF Core migration: `HRM.Api/Migrations/20261205140000_EnterpriseMultiTenantIAM.cs`.
- Tables (22): `IAM_OrganisationConfigs`, `IAM_OrganisationMemberships`, `IAM_Permissions`, `IAM_RoleTemplates`, `IAM_RoleTemplatePermissions`, `IAM_Roles`, `IAM_RolePermissions`, `IAM_MembershipRoles` (with tenant-aware composite FKs preventing cross-tenant role assignment at the database layer), `IAM_AccessScopes`, `IAM_RoleAssignmentScopes`, `IAM_DelegationPolicies`, `IAM_DelegatedAdministrators`, `IAM_Invitations`, `IAM_AccessRequests`, `IAM_TemporaryAccessGrants`, `IAM_AccessReviews`, `IAM_AccessReviewItems`, `IAM_AuthenticationPolicies`, `IAM_ExternalIdentities`, `IAM_UserSessions`, `IAM_SupportAccessRequests`, `IAM_ServiceAccounts`, `IAM_SecurityEvents`.

## 4. API Endpoint Inventory (`/api/iam`)
- **Catalogue**: `GET /api/iam/catalogue/permissions`, `GET /api/iam/catalogue/role-templates`
- **Platform Admin**: `GET /api/iam/platform/dashboard`, `GET /api/iam/platform/organisations`, `PUT /api/iam/platform/organisations/{orgId}/mode`, `POST /api/iam/platform/demo-organisations`, `GET/POST /api/iam/platform/support-requests`, `GET /api/iam/platform/security-events`
- **Organisation Admin**: `GET /api/iam/org/dashboard`, `GET/POST /api/iam/org/memberships`, `POST /api/iam/org/memberships/{id}/status`, `GET /api/iam/org/memberships/{userId}/effective-access`, `GET/POST/PUT /api/iam/org/roles`, `POST /api/iam/org/roles/provision-defaults`, `POST /api/iam/org/roles/{id}/impact`, `POST /api/iam/org/memberships/{id}/roles`, `GET/POST /api/iam/org/invitations`, `GET/PUT /api/iam/org/auth-policy`, `GET/POST /api/iam/org/sessions`, `GET/POST /api/iam/org/temporary-access`, `GET/POST /api/iam/org/support-requests`, `GET/POST /api/iam/org/service-accounts`, `GET/POST /api/iam/org/access-reviews`, `GET /api/iam/org/security-events`, `POST /api/iam/switch-organisation`.

## 5. Administration UI Pages
- **Platform Administration**: `/platform/administration` (`/superadmin/iam`) — `PlatformAdministrationPage.razor`
- **Organisation Administration**: `/admin/administration` — `OrganisationAdministrationPage.razor` (3-panel User & Effective Access Workspace, 3-panel Role & Module Permission Matrix with Impact Preview, Invitations, Auth Policies & Periodic Access Reviews).

## 6. Deployment, Migration & Rollback
1. Apply `20261205_EnterpriseMultiTenantIAM.sql` (or run `dotnet ef database update` with migration `20261205140000_EnterpriseMultiTenantIAM`).
2. Run `GenerateLegacyMigrationReport` to inventory legacy users and resolve any flagged ambiguous mappings before backfilling `IAM_OrganisationMemberships`.
3. Rollback is non-destructive (`Down()` preserves `IAM_*` tables and existing legacy `Users` / `AC_*` tables remain untouched).

## 7. Known Limitations & Remaining External Dependencies
- Live external IdP integrations (Microsoft Entra ID, Google Workspace, SAML 2.0) require customer-supplied client IDs/secrets and redirect URIs in `appsettings`.
- Live SQL Server write-through for all 22 `IAM_*` tables should be validated against a dedicated staging SQL Server instance prior to production cutover.
