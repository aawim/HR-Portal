# PeopleAxis — Enterprise Work & Performance Management

> **Plan what can be planned, capture what actually happens, verify what was accomplished, and evaluate employees based on meaningful outcomes.**

## 1. Modular Architecture (`WorkManagement/`)
- `HRM.WorkManagement.Contracts` — Enums, DTOs, integration event contracts, `IWorkManagementService` (referenced by `HRM.Api` and `HRM.UI` with zero circular dependencies).
- `HRM.WorkManagement.Domain` — `WorkCaptureEligibilityDomain` (business-context self-service exclusion, clinical PHI & confidential source redaction, anti-self-approval invariants).
- `HRM.WorkManagement.Application` — `WorkManagementService` (Individual Work Plans, 10 industry role templates, Unified Planned/Unplanned Work Register, Automatic Semantic Capture Engine with concurrency-safe deduplication & daily aggregation, Recurring Work with leave coverage, Batch Verification, 5 configurable Evaluation Frameworks, Immutable Evaluation Snapshots, and Rule Simulator).
- `HRM.WorkManagement.Infrastructure` — DI registration (`AddPeopleAxisWorkManagement`).
- `Tests/HRM.WorkManagement.Tests` — Automated acceptance suite verifying self-service exclusion, 50-transaction daily aggregation, concurrent worker deduplication, project task de-duplication, anti-self-approval, cross-tenant & department evidence isolation, PHI redaction, source reversal, leave-aware recurrence, and immutable evaluation snapshots.

## 2. Database Schema & Migration (`WM_` Prefix)
- SQL script: `HRM.Api/Database/Scripts/20261205_WorkAndPerformanceManagement.sql` (11 `WM_` tables with `UQ_WM_CaptureEvents_Org_Dedup` unique constraint).
- EF Core migration: `HRM.Api/Migrations/20261205170000_WorkAndPerformanceManagement.cs`.

## 3. API & UI
- API Controller: `/api/work-management/*` (`WorkManagementController.cs`) & `WorkManagementApiClient.cs`.
- Employee Workspace: `/online/my-work` (`MyWorkPage.razor`).
- Supervisor Workspace: `/admin/work-management/team` (`TeamWorkPage.razor`).
- Organisation Admin: `/admin/work-management/admin` (`WorkManagementAdminPage.razor`).

## 4. Regulatory & External Boundaries
- The **Maldives Civil Service (`MALDIVES_CSC`)** framework is flagged `RequiresRegulatoryValidation = true` until official CSC appraisal weights and forms are confirmed by an authorised administrator.
- External engineering/service-desk adapters (`Jira`, `GitHub`, `Azure DevOps`, `External PMS/HIS`) expose documented provider contracts requiring per-organisation credentials and verified identity mappings.
