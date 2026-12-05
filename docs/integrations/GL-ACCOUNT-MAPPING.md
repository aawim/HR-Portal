# General Ledger Account Mapping

- Stored in `INT_PayrollGLMappings`, scoped by `OrganisationID`, `IntegrationConnectionID`, `CompanyCode`, and `ChartOfAccounts`.
- Zero hardcoded SAP GL account numbers in code.
- Every mapping carries `IsApprovedByFinance`, `EffectiveFrom`, `EffectiveTo`, and `CostCentreRequired`.
- Unapproved or expired GL mappings block payroll batch preparation (`VALIDATION_FAILED`) before any external SAP submission occurs.
