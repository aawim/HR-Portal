# PeopleAxis — Industry Solution Packs, Intelligent Organisation Provisioning & Template Centre

> **Ready to Work from Day One** — Preconfigured by PeopleAxis, independently managed by the organisation.

## 1. Architecture Overview
- **`HRM.OrganisationProvisioning.Contracts`**: Strongly-typed enums, DTOs, `IProvisioningHandler`, and `IOrganisationProvisioningService` (referenced by `HRM.Api` and `HRM.UI` with zero circular dependencies).
- **`HRM.OrganisationProvisioning`**:
  - `Industries/ProvisioningSeedCatalogue.cs`: 23 hierarchical industries (12 parent sectors + sub-industries), 15 operating models, 22 published starter global templates, and 13 Industry Solution Packs ordered by Commercial Rollout Priority.
  - `ProvisioningHandlers/StandardProvisioningHandlers.cs`: Modular handler-based orchestration (`WorkTemplate`, `DutyTemplate`, `RotationTemplate`, `AttendancePolicy`, `WorkflowTemplate`, `PayrollConfiguration`, `LeaveConfiguration`, `RoleTemplate` integrated with `HRM.IdentityAccess`).
  - `Provisioning/OrganisationProvisioningService.cs`: Deduplicated multi-pack preview, idempotent execution, safe rollback (preserving operationally referenced configurations), immutable published global template versioning, 3-way comparison & selective upgrade, and Default Work Arrangement Policy simulation with conflict detection.
- **`Tests/HRM.OrganisationProvisioning.Tests`**: Automated unit, versioning, policy simulation, and security isolation tests.

## 2. Database Schema & Migration (`CFG_` & `WP_` Prefixes)
- Idempotent SQL script: `HRM.Api/Database/Scripts/20261205_OrganisationProvisioningAndTemplates.sql` (embedded resource + startup bootstrapper).
- EF Core migration: `HRM.Api/Migrations/20261205150000_OrganisationProvisioningAndTemplates.cs`.
- Tables: `CFG_Industries`, `CFG_OperatingModels`, `CFG_IndustryOperatingModels`, `CFG_GlobalTemplates`, `CFG_GlobalTemplateVersions`, `CFG_TemplateDependencies`, `CFG_SolutionPacks`, `CFG_SolutionPackItems`, `CFG_OrganisationPacks`, `CFG_OrganisationTemplateMappings`, `CFG_ProvisioningJobs`, `CFG_ProvisioningJobItems`, `WP_RotationTemplates`, `WP_RotationTemplateDays`, `WP_DefaultAssignmentPolicies` (with mutually exclusive `WorkTemplateCode` / `RotationTemplateCode` check constraint), and `WP_DefaultAssignmentPolicyConditions`.

## 3. API Endpoints (`/api/provisioning`)
- **Platform**: `GET /platform/dashboard`, `GET/POST /industries`, `GET /operating-models`, `GET /templates/global`, `POST /platform/templates/{id}/versions`, `POST /platform/templates/{id}/versions/{ver}/publish`, `GET /solution-packs`, `POST /platform/solution-packs/{id}/validate`.
- **Organisation**: `POST /organisation/preview`, `POST /organisation/execute`, `GET /organisation/jobs`, `POST /organisation/jobs/{id}/rollback`, `GET /organisation/dashboard`, `GET/POST/PUT /organisation/templates`, `GET /organisation/templates/{id}/compare`, `POST /organisation/templates/{id}/upgrade`, `GET/POST /organisation/rotations`, `GET/POST /organisation/assignment-policies`, `POST /organisation/assignment-policies/simulate`, `GET/PUT /organisation/onboarding-draft`.

## 4. UI Workspaces
- **Platform Provisioning Console**: `/platform/provisioning/dashboard`, `/platform/provisioning/packs`, `/platform/provisioning/templates`, `/platform/provisioning/industries` (`PlatformProvisioningPage.razor`).
- **10-Step Organisation Onboarding Wizard**: `/admin/onboarding/wizard` (`OrganisationOnboardingWizardPage.razor`).
- **Organisation Template Centre**: `/admin/administration/templates` (`TemplateCentrePage.razor` — Solution Packs, My Templates & 3-Way Upgrades, Rotation Pattern Designer, Default Work Arrangement Policy Builder & Simulator).

## 5. Deployment & Rollback
1. Run `20261205_OrganisationProvisioningAndTemplates.sql` or `dotnet ef database update` (`20261205150000_OrganisationProvisioningAndTemplates`).
2. Existing organisations are unaffected automatically; they can opt into packs anytime through `/admin/administration/templates`.
3. Rollback is non-destructive and preserves existing operational Work Planning, Attendance, and Payroll tables.
