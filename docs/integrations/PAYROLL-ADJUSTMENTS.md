# Payroll Adjustments, Supplementary Runs & Reversals

- Already-posted SAP financial documents are never silently overwritten.
- `PayrollJournalPreviewRequest.PostingPurpose` distinguishes `RegularPayroll`, `Adjustment`, `Supplementary`, and `Reversal`, ensuring separate deterministic idempotency keys per posting purpose.
- Reversals require an explicit audit reason (`POST /api/integrations/payroll/batches/{id}/request-reversal`) and record `ReversalReference` on linked `INT_PayrollIntegrationDocuments`.
