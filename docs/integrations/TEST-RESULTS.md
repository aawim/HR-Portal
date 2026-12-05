# Enterprise Integration Hub & SAP Integration — Test Results

## Build Verification
- **Tailwind CSS** (`npm.cmd run build:css`): **Passed** (0 errors).
- **Integrations Projects** (`Contracts`, `Core`, `Infrastructure`, `SAP`, `Rest`, `FileTransfer`, `Worker`): **Passed** (0 errors, 0 warnings).
- **`HRM.UI`**: **Passed** (0 errors; 1 pre-existing warning in `OrganisationGroupsTab.razor`).
- **`HRM.Api`**: Compiled cleanly in `Release` (Debug output directory was locked by a running local `HRM.Api.exe` process).

## Automated Test Suites Executed (19/19 Passed)
### 1. `Tests/HRM.Integrations.UnitTests` — **5/5 Passed**
- `AllowlistedMappingEngine_TransformsFieldsSafelyWithoutScriptExecution`
- `CostCentreAllocationValidator_RequiresExact100PercentAndActiveCostCentres`
- `SapNumberMigrationPlanner_ImportsValidAndFlagsDuplicatesAndMissing`
- `DurableQueue_RetriesTransientErrorsAndDeadLettersPermanentErrors`
- `SecureFileTransferProvider_GeneratesDeterministicPayrollCsv`

### 2. `Tests/HRM.Integrations.IntegrationTests` (SAP Simulator) — **3/3 Passed**
- `PayrollPostingLifecycle_EndToEnd_BalancesPostsAndReconciles` (verifies balanced 1,420,000 journal, finance approval, simulator posting, idempotent replay prevention, and `MATCHED` reconciliation)
- `LostSapResponse_TransitionsToAwaitingConfirmationAndRecoversWithoutDuplicate`
- `DraftPayroll_And_ClosedPeriod_AreProperlyBlocked`

### 3. `Tests/HRM.Integrations.SecurityTests` — **11/11 Passed**
- `EndpointValidator_BlocksSsrfAndNonHttpsEndpoints` (7 theory cases: HTTP, localhost, 127.0.0.1, 169.254.169.254, 10.x, 192.168.x, metadata.google.internal)
- `EndpointValidator_AllowsValidHttpsEnterpriseEndpoint`
- `SecretService_EnforcesOrganisationIsolationAndRedactsLogs`
- `PayrollApproval_EnforcesSeparationOfDutiesAndOrgIsolation`
- `SapSimulator_StrictlyRefusesProductionEnvironment`

## Validations Not Performed
- Live SAP ERP environment connectivity tests (no authorised SAP sandbox/production credentials or endpoints are provisioned in this workspace).
- Live SQL Server execution of `20261205_EnterpriseIntegrationHub.sql`.
