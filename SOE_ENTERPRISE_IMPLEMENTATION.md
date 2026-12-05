# DHR / PeopleAxis — SOE & Enterprise Commercial Employment Policy Framework

## 1. Executive Summary
This document tracks the implementation of the **Enterprise Commercial Employment and SOE Policy Framework** within the shared DHR / PeopleAxis platform. Government organisations and Civil Service employment policies remain fully preserved and unaffected, while SOEs, government-owned corporations, holding companies, subsidiaries, and private enterprises gain a centralised, multi-tenant, policy-driven employment architecture.

## 2. Implementation Checklist

### Existing Features Identified & Reused
- [x] Existing Clean Architecture (`HRM.Core`, `HRM.Application`, `HRM.Api`, `HRM.UI`) and DI conventions.
- [x] Existing Position Framework (`PF_*`), Enterprise Payroll (`PAY_*`), Unified Leave (`LT_*`), Segment Attendance (`AR_*`, `WP_*`), Talent Management (`TL_*`), Asset Management (`AM_*`), Separation (`SEP_*`), and Organisational Access Isolation (`AC_*`).
- [x] Existing Audit/Activity/Error logging and PeopleAxis branding / distinct portal themes (`Online`, `Admin`, `SuperAdmin`, `Developer`).
- [x] Existing Enterprise Integration Hub (`HRM.Integrations.*` and `INT_*`) for SAP ERP payroll/cost-centre/GL integration.

### New & Extended Features Implemented
- [x] **Organisation Classification & Employment Regimes**: 16 organisation classifications (`OrganisationClassification`) separated from 11 employment regimes (`EmploymentRegimeType`), legal entities, and jurisdictions.
- [x] **Centralised Employment Policy Engine (`EmploymentPolicyEngine`)**:
  - Implements `IEmploymentPolicyResolver`, `IEmploymentPolicyService`, `IEmploymentPolicyValidationService`, `IStatutoryComplianceService`, and `IEmploymentPolicySimulationService`.
  - Resolves policies across 9+ scope levels (`JurisdictionStatutory` -> `OrganisationFramework` -> `EmploymentRegime` -> `CollectiveAgreement` -> `BusinessUnitDivision` -> `EmployeeCategory` -> `JobPosition` -> `IndividualContract` -> `ApprovedException`) with effective dates, caching + invalidation, conflict explanations, and mandatory statutory floors/ceilings.
  - Safe allowlisted payroll/incentive formula validator (`ValidateSafeFormulaExpression`) blocking SQL, C#, or arbitrary script injection.
  - 9 editable starter templates (`CIVIL_SERVICE`, `SOE_STANDARD`, `CORPORATE_OFFICE`, `CORPORATE_SHIFT`, `HOLDING_GROUP`, `PRIVATE_SME`, `HOSPITALITY_RESORT`, `EDUCATIONAL`, `NGO`), explicitly marked as editable starting points (`IsLegallyCertified = false`).
- [x] **Corporate Employment & Governance (`CommercialEmploymentService`)**:
  - Corporate grades & salary bands (`FixedStep` and `FlexibleBand` modes, compa-ratio, exception workflow flags, preserving existing `JobID`).
  - Immutable versioned employment contracts (`RenewOrAmendContract` preserves original signed contract).
  - Workforce budgets, performance-gated merit increments, and safe-formula incentive schemes with automatic escalation to `BoardOfDirectors` / `RemunerationCommittee` when exceeding management approval limits.
  - Corporate groups & consolidated reporting (`ContainsIndividualSalaryDetails = false` to prevent unauthorized salary leakage).
  - Final settlement calculation excluding disputed/unapproved liabilities and enforcing HR -> Finance approval order.
- [x] **REST API**: `HRM.Api/Controllers/EmploymentPolicies/EmploymentPoliciesController.cs` (`/api/employment-policies/*`) with strict server-side organisation isolation.
- [x] **Blazor Admin UI (Tailwind CSS)**:
  - `/admin/organisation/employment-policies` (`EmploymentPolicyManagementPage.razor`) — 17-tab Organisation Policy Management Centre with template drafts, activation, duplication, salary bands, and live policy simulator.
  - `/admin/compensation/incentives` (`IncentiveManagementPage.razor`) — Incentive scheme & formula configuration.
  - `/admin/executive/dashboard` (`CorporateExecutiveDashboardPage.razor`) — Executive KPI dashboard explicitly marking unavailable external financial feeds as `Unavailable`.

### Database Changes (Additive, Non-Destructive)
- [x] Script: `HRM.Api/Database/Scripts/20261205_SoeCommercialEmploymentFramework.sql` (`EP_` prefix per `TableNaming.md`).
- [x] Tables: `EP_JurisdictionComplianceRules`, `EP_EmploymentRegimes`, `EP_OrganisationEmploymentRegimes`, `EP_EmploymentPolicyFrameworks`, `EP_EmploymentPolicies`, `EP_EmploymentPolicyExceptions`, `EP_EmploymentPolicyResolutionHistories`, `EP_CorporateSalaryBands`, `EP_EmploymentContracts`, `EP_IncentiveSchemes`, `EP_EmployeeIncentiveAllocations`, `EP_BenefitPlans`, `EP_WorkforceBudgets`, `EP_CorporateGroups`, `EP_CorporateGroupMemberships`, `EP_FinalSettlementCalculations`.
- [x] Updated `HRM.Api/Database/Scripts/TableNaming.md`.
- [x] **Rollback Strategy**: All `EP_*` tables are additive with no destructive changes to existing `PF_*`, `PAY_*`, `LT_*`, `AR_*`, or `SEP_*` tables; rollback simply disables commercial policy feature flags and optionally drops unused `EP_*` tables if no records exist.

### Security Considerations
- [x] Strict server-side organisation isolation on all API and service calls.
- [x] Mandatory statutory compliance enforcement prevents activation of sub-statutory policies and logs rejected attempts.
- [x] Allowlisted arithmetic formula engine prevents code/SQL injection.
- [x] Group consolidated reporting never exposes individual employee salaries.
- [x] Disputed/unapproved liabilities are excluded from automatic final settlement deductions.

### Mandatory Automated Test Scenarios (Scenarios A–L)
Implemented in `Tests/HRM.Api.UnitTests/EmploymentPolicies/SoeEmploymentPolicyScenarioTests.cs`:
- [x] **Scenario A** — Government organisation retains Civil Service baseline without regression.
- [x] **Scenario B** — SOE corporate employee receives salary within corporate band, medical benefit, and performance bonus.
- [x] **Scenario C** — Two SOEs maintain independent policies with strict isolation.
- [x] **Scenario D** — Multiple employment regimes within one organisation resolve independently.
- [x] **Scenario E** — Performance-based merit increment requires approved performance and budget validation.
- [x] **Scenario F** — Executive bonus exceeding management limit automatically routes to `BoardOfDirectors`.
- [x] **Scenario G** — Backdated policy change preserves original payroll immutably and produces retroactive delta.
- [x] **Scenario H** — Corporate group consolidated reporting aggregates totals without individual salary leakage.
- [x] **Scenario I** — Fixed-term contract renewal preserves original signed contract version immutably.
- [x] **Scenario J** — Statutory policy conflict rejects activation, explains conflict, and records audit event.
- [x] **Scenario K** — Final settlement excludes disputed liabilities and enforces HR -> Finance approval sequence.
- [x] **Scenario L** — Cross-organisation tampering and unsafe formula injection are blocked.

### Remaining External Prerequisites
- Apply `20261205_SoeCommercialEmploymentFramework.sql` to target SQL Server databases and bind EF Core / SQL repositories to replace in-memory service state for production persistence.
- Have qualified legal/regulatory officers review and mark jurisdiction rules (`IsVerifiedRegulatorySource = true`) before activating mandatory statutory enforcement in production.
- Connect approved ERP/Finance feeds for live Revenue/Profit per Employee executive ratios.
