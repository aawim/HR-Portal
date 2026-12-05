# SAP Payroll Financial Posting Orchestration

## Independent Lifecycle
Payroll calculation, approval, finalisation, ERP posting (`PayrollIntegrationStatus` — 17 states), reconciliation, and bank payment settlement remain independent. Posting a journal to SAP never automatically marks employees as paid.

## Controlled Posting Flow
1. Only finalised payroll runs (`IsPayrollFinalised == true`) can be prepared (`POST /api/integrations/payroll/{runId}/prepare`).
2. `IntegrationHubService` validates all GL mappings, finance approvals, active cost centres, and exact `decimal` Debit = Credit balance.
3. Generates deterministic SHA-256 `SnapshotHash` and `IdempotencyKey` (`ORG:...|CONN:...|RUN:...|PURPOSE:...|SNAP:...`).
4. Finance approver (distinct from preparer — separation of duties) approves via `POST /api/integrations/payroll/batches/{id}/approve`.
5. Submission (`POST /api/integrations/payroll/batches/{id}/submit`) transmits to SAP and records confirmed `INT_PayrollIntegrationDocuments` (supporting multiple SAP documents per payroll run).
6. Uncertain outcomes (`AWAITING_CONFIRMATION`) require `POST /api/integrations/payroll/batches/{id}/verify` before any retry.
