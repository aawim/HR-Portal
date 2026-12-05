# DHR / PeopleAxis Enterprise Integration Hub Architecture

## Solution Layout
Added to `HRM.sln` under the `Integrations` and `Tests` solution folders without altering core HR or payroll engines:
- `HRM.Integrations.Contracts`: Shared DTOs, provider interfaces (`IIntegrationProvider` + capability interfaces), permission keys, PeopleAxis entitlement keys, and enums.
- `HRM.Integrations.Core`: Provider resolution (`IntegrationProviderResolver`), allowlisted mapping engine (`AllowlistedMappingEngine`), SSRF/TLS validator (`EndpointSecurityValidator`), cost centre allocation validator, and `Jobs.SAPNumber` migration planner.
- `HRM.Integrations.Infrastructure`: AES-256-GCM secret vault (`IntegrationSecretService`), durable leased queue with backoff & dead-lettering (`DurableIntegrationQueueService`), and organisation-isolated `IntegrationHubService` (`IPayrollIntegrationOrchestrator`, `IIntegrationAuditService`).
- `HRM.Integrations.SAP`: SAP connector profiles (`SAP_S4HANA_CLOUD`, `SAP_S4HANA_ONPREMISE`, `SAP_ECC`, `SAP_SUCCESSFACTORS`, `SAP_INTEGRATION_SUITE`) and non-production `SapSimulatorEngine`.
- `HRM.Integrations.Rest`: Generic enterprise HTTPS REST connector (`GENERIC_REST`).
- `HRM.Integrations.FileTransfer`: Secure SFTP and deterministic CSV/XML payroll export (`SFTP`).
- `HRM.Integrations.Worker`: Independently deployable .NET 8 Worker Service (`IntegrationWorker`) processing queued jobs with distributed leasing.

## Core Operational Independence
Organisations without SAP or external integrations configured continue operating 100% normally; SAP downtime never blocks attendance, leave, or payroll calculation.
