# Universal Multi-Industry HCM — Implementation Plan

- **Stage 0**: Capability inventory, gap analysis, reuse matrix (`docs/multi-industry/`).
- **Stage 1**: 19 Industry Profiles, multi-axis organisation classification, unified capability registry, simplified workspace mode, and existing-organisation migration assessor.
- **Stage 2**: `ICompensationCalculationStrategy` (9 remuneration methods), idempotent `ICompensationInputLedgerService`, and `IExpatriateWorkforceService`.
- **Stage 3**: `IHospitalityWorkforceService` (Service Charge workflow, Staff Accommodation with double-booking prevention, Staff Transport & Meals, Tourism Trips & Marine Crew certification gating, Idempotent Mobile/Field Attendance).
- **Stage 4**: `IAcademicWorkforceService` (Academic structure references, workload assignments, multi-rate lecturer remuneration into input ledger, substitute teacher validation).
- **Stage 5**: `INgoAndRetailWorkforceService` (Multi-source NGO funding allocations, non-payroll Volunteer registry, Sales Commissions with cancellation/refund reversal, Retail/SME configuration).
- **Stage 6**: Additive `MI_` SQL Server schema (`20261205_UniversalMultiIndustryHCM.sql`), REST API (`/api/multi-industry/*`), and Blazor Admin UI (`/admin/organisation/industry-workspace`).
- **Stage 7**: Automated test suite covering all 11 synthetic industry organisations, builds, security isolation, and readiness matrix documentation.
