# Tenant Onboarding

The only tenant-onboarding route is `/superadmin/onboarding`. Organisation editing and employee onboarding remain separate features.

## Deployment

Apply `20261205180000_TenantOnboardingFlows` to `HrmTeContext` before deploying the API/UI. It adds `dbo.TO_TenantOnboardingFlows`. Existing tenant records are preserved and are not enrolled into the new first-login gate.

```powershell
dotnet ef database update 20261205180000_TenantOnboardingFlows --context HrmTeContext --project HRM.Api/HRM.Api.csproj --startup-project HRM.Api/HRM.Api.csproj
```

The normal application reference catalogue must exist: countries, organisation/department types, employment types, account states, permissions and the CUSTOM position framework. New tenants do not need existing staff or user accounts.

## Flow

1. Organisation profile, registration, primary industry, first department and permission ceiling.
2. First administrator identity, contacts, nationality, employment type, joining date, position and salary.
3. Admin Portal access and administrator permissions within the organisation ceiling.
4. Published solution packs.
5. Review and activation.

Activation uses one serializable transaction to create the connected organisation, department, person, account, active job, position slot, administrator group, permissions and Official Hours assignment (08:00–14:00, Sun–Thu). Saved drafts have optimistic version checks. Retrying activation reuses the created tenant. Pack failure leaves a resumable provisioning record.

Identity remains unverified until an authenticated OpenID sign-in matches the account identifier. The current provider supplies `idnumber`; replacement OpenID providers must map the equivalent verified identity claim.

On first login the administrator is directed to `/admin/setup` to configure shifts, calendar, departments, staff, groups, permissions and portal grants. Progress is stored server-side. Completion requires an effective calendar and shift. Other staff are held from the new tenant until setup completes.

Only application Super Admin changes organisation permissions. Administrators of tenants created by this flow can grant Admin Portal access and organisation-scoped roles/permissions directly, with active approved employment checks and an audit reason. Existing tenants retain their configured approval flow. Self-grants and cross-tenant grants are refused.

## Verification limits

Automated tests cover validation, platform authority, connected first-account creation and idempotent retry. In-memory EF tests do not prove SQL Server transaction rollback or OpenID connectivity. Exercise those against a disposable staging database before production rollout.
