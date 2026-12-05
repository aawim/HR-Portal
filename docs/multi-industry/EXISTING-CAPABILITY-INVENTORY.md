# Universal Multi-Industry HCM — Existing Capability Inventory (Stage 0)

| Domain / Requirement | Classification | Existing Implementation | Projects / Tables | Action |
|---|---|---|---|---|
| Employee Master, Jobs & Positions | `EXISTING_COMPLETE` | `BE_Individuals`, `Jobs`, `PF_*` | `HRM.Core`, `HRM.Api` | Reuse as authoritative master |
| Attendance, Work Planning & Segments | `EXISTING_COMPLETE` | `AR_*`, `WP_*`, `DHR.AttendanceConnector`, `HRM.AttendanceEdgeAgent` | `HRM.Api`, `HRM.AttendanceEdgeAgent` | Reuse; extend with mobile/field idempotent ingestion |
| Enterprise Payroll & Adjustments | `EXISTING_COMPLETE` | `PAY_*`, `HRM.Payroll.Worker`, `PayrollPage.razor` | `HRM.Api`, `HRM.Payroll.Worker`, `HRM.UI` | Reuse; extend with calculation strategies & approved input ledger |
| Leave & Handover Engine | `EXISTING_COMPLETE` | `LT_*`, `LH_*`, `LA_*` | `HRM.Api`, `HRM.UI` | Reuse |
| Assets, Transfers, Separations & Talent | `EXISTING_COMPLETE` | `AM_*`, `ST_*`, `SEP_*`, `TL_*` | `HRM.Api`, `DHR.TalentManagement` | Reuse |
| Multi-Tenant SaaS & Entitlements | `EXISTING_COMPLETE` | `SAAS_*`, `PeopleAxisSaaSService`, `IFeatureEntitlementService` | `HRM.Application`, `HRM.Api`, `HRM.UI` | Reuse |
| Enterprise Integration Hub & SAP | `EXISTING_COMPLETE` | `HRM.Integrations.*` (7 projects), `INT_*` | `Integrations/*`, `HRM.Api`, `HRM.UI` | Reuse; extend with hospitality/education/POS inputs |
| Employment Policy Engine & SOE Framework | `EXISTING_PARTIAL` | `EP_*`, `EmploymentPolicyEngine`, `CommercialEmploymentService` | `HRM.Core`, `HRM.Application`, `HRM.Api`, `HRM.UI` | Reuse & extend with Industry Profiles & Capability Matrix |
| Multi-Axis Industry Profiles & SME Mode | `MISSING` | None | New `MI_*` + `IIndustryProfileService` | Implement in Stage 1 |
| Universal Compensation Strategies & Input Ledger | `MISSING` | Fixed/manual components only | New `ICompensationCalculationStrategy` + `ICompensationInputLedgerService` | Implement in Stage 2 |
| Expatriate Work Permit / Visa Tracking | `MISSING` | Basic identity docs only | New `IExpatriateWorkforceService` | Implement in Stage 2 |
| Hospitality Service Charge, Accommodation, Transport & Trips | `MISSING` | None | New `IHospitalityWorkforceService` | Implement in Stage 3 |
| Mobile / Field Attendance Ingestion | `MISSING` | Biometric edge agent only | New field ingestion in `IHospitalityWorkforceService` | Implement in Stage 3 |
| Education Academic Workload, Lecturer Pay & Substitutes | `MISSING` | None | New `IAcademicWorkforceService` | Implement in Stage 4 |
| NGO Funding Allocations, Volunteers & Sales Commissions | `MISSING` | Cost centres exist (`INT_`), no donor/volunteer/commission ledger | New `INgoAndRetailWorkforceService` | Implement in Stage 5 |
