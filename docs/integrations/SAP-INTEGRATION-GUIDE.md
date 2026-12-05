# SAP Integration Guide

## Official SAP Technical References
- SAP Business Accelerator Hub (`https://api.sap.com`) — Supported OData/SOAP/REST API contracts.
- SAP S/4HANA Cloud *Journal Entry – Post* — Asynchronous/synchronous accounting document creation.
- SAP SuccessFactors *Employee Central OData V2* & *CompoundEmployee API* — Employee master data exchange.
- SAP Integration Suite & SAP Cloud Connector — Supported enterprise middleware and BTP-to-on-premise connectivity.

## Readiness Distinction
- **Implemented**: Provider-independent hub, SAP connector profiles, allowlisted mapping engine, cost centre & GL mapping, balanced payroll journal orchestrator, idempotency, reconciliation, worker, API, UI.
- **Simulator-Verified**: End-to-end payroll posting, lost-response recovery, closed period, invalid GL/cost centre, duplicate reference prevention via `SapSimulatorEngine` (`SIM-SAP-` prefixed references, blocked in Production).
- **Live SAP-Verified**: **Pending** — requires customer-authorised SAP endpoints, communication arrangements, OAuth/mTLS credentials, and finance-approved GL mappings.
