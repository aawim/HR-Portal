# Integration Hub Database Design

- Additive, idempotent SQL Server script: `HRM.Api/Database/Scripts/20261205_EnterpriseIntegrationHub.sql`.
- Physical table naming prefix: `INT_` (documented in `HRM.Api/Database/Scripts/TableNaming.md`).
- Zero existing DHR tables or `Jobs.SAPNumber` columns were dropped or modified.

## Physical Tables Created
- **Configuration & Mappings**: `INT_IntegrationProviders`, `INT_IntegrationConnections`, `INT_IntegrationDefinitions`, `INT_IntegrationExternalReferences`, `INT_IntegrationMappings`, `INT_IntegrationMappingFields`.
- **Execution & Reliability**: `INT_IntegrationJobs`, `INT_IntegrationJobItems`, `INT_IntegrationSyncCheckpoints`, `INT_IntegrationSchedules`, `INT_IntegrationOutbox`, `INT_IntegrationInbox`, `INT_IntegrationConflicts`, `INT_IntegrationDeadLetters`, `INT_IntegrationReconciliations`.
- **Financial & Payroll Posting**: `INT_FinanceCostCentres`, `INT_JobCostCentreAllocations`, `INT_PayrollCostCentreAllocations`, `INT_PayrollGLMappings`, `INT_PayrollIntegrationBatches` (with `CK_INT_PayBatch_Balanced` and `UQ_INT_PayBatch_Idempotency`), `INT_PayrollIntegrationBatchLines`, `INT_PayrollIntegrationDocuments`.
