# Universal Multi-Industry HCM — Reuse Matrix & Gap Analysis

## Zero-Duplication Guarantee
The following core engines are **reused as-is** and never duplicated:
1. Employee master (`BE_Individuals`), Jobs (`Jobs`), Position Matrix (`PF_*`).
2. Segment-based attendance & work planning (`AR_*`, `WP_*`, `HRM.AttendanceEdgeAgent`).
3. Enterprise payroll & adjustment engine (`PAY_*`, `HRM.Payroll.Worker`).
4. Leave (`LT_*`), Assets (`AM_*`), Transfers (`ST_*`), Separation (`SEP_*`), Talent (`TL_*`).
5. Audit/Activity/Error logging (`HRM.AuditLogs`, `HRM.ActivityLogs`, `HRM.ErrorLogs`).
6. Enterprise Integration Hub (`HRM.Integrations.*`, `INT_*`).
7. Commercial SaaS Branding & Subscriptions (`SAAS_*`, `PeopleAxisSaaSService`).
8. Centralised Employment Policy Engine (`EP_*`, `EmploymentPolicyEngine`).

## Genuine Gaps Addressed
- Multi-axis Industry Profiles (`GOVERNMENT` .. `CUSTOM`) and unified capability registry (`MI_*`).
- Extensible `ICompensationCalculationStrategy` (monthly, daily, hourly, shift, session, trip, commission, service charge) feeding an idempotent `ICompensationInputLedgerService`.
- Expatriate permit/visa lifecycle and expiry alerting.
- Hospitality service charge collection/distribution, bed-level accommodation occupancy, staff ferry/transport manifests, meal entitlements, tourism trips, marine crew certification gating, and idempotent mobile/field attendance ingestion.
- Academic workload references, multi-rate lecturer remuneration, and substitute teacher conflict/qualification validation.
- NGO multi-donor funding split validation, volunteer registry excluded from employee payroll, sales commission with refund reversal, and simplified Retail/SME workspace mode.
