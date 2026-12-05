# Integration Hub Security Architecture

## Enforced Security Controls
1. **TLS & SSRF Prevention (`EndpointSecurityValidator`)**: Enforces `https://` only; blocks `localhost`, `127.0.0.0/8`, `169.254.0.0/16` (cloud metadata), `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `.local`, and `.internal`. Never disables TLS certificate validation.
2. **AES-256-GCM Secret Storage (`IntegrationSecretService`)**: Secrets are encrypted with organisation-bound AAD (`org:{orgId}|ref:{reference}`). Plain-text secrets are never returned by API responses.
3. **Log Redaction**: Automatically redacts Bearer tokens, passwords, `client_secret`, API keys, and IBANs from audit logs.
4. **Organisation Isolation**: Every endpoint in `IntegrationsController` resolves `OrganisationId` strictly from authenticated server context (`IUserAccessService`).
5. **Separation of Duties**: `IntegrationHubService.ApproveBatchAsync` enforces `approverUserId != batch.PreparedByUserId`.
6. **Production Environment Guards**: Simulator mode is strictly forbidden in `Production`; `prod` secret references cannot be bound to non-production connections.
7. **Allowlisted Transformations**: `AllowlistedMappingEngine` executes only predefined transformations — zero arbitrary script execution.
