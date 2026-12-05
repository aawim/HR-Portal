# Integration Hub Deployment Guide

## Independently Deployable Services
1. `HRM.UI` — Blazor Server UI hosting `/admin/integrations`.
2. `HRM.Api` — REST API hosting `/api/integrations/*`.
3. `HRM.Integrations.Worker` — Cross-platform .NET 8 Worker Service (Windows & Linux compatible; no Windows-only SAP RFC binaries).

## Pre-Production Checklist
1. Execute `HRM.Api/Database/Scripts/20261205_EnterpriseIntegrationHub.sql` on SQL Server.
2. Provision a 32-byte AES-256 master key or cloud KMS/Key Vault provider for `IIntegrationSecretService`.
3. Verify `UseSimulator = false` on all Production connections (enforced automatically by `SapSimulatorEngine.GuardNotProduction`).
4. Configure approved HTTPS SAP endpoints, communication arrangements, and finance-approved GL mappings per organisation.
