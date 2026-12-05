# Financial & Operational Reconciliation

- `IReconciliationConnector` and `IntegrationHubService.ReconcileBatchAsync` compare DHR payroll journal totals against confirmed SAP document totals.
- Supports all 10 classifications (`MATCHED`, `MISSING_IN_TARGET`, `MISSING_IN_SOURCE`, `AMOUNT_MISMATCH`, `REFERENCE_MISMATCH`, `CURRENCY_MISMATCH`, `PERIOD_MISMATCH`, `DUPLICATE_DOCUMENT`, `PENDING_CONFIRMATION`, `REQUIRES_REVIEW`).
- Mismatched transactions transition to `RECONCILIATION_REQUIRED` and are never silently marked reconciled.
