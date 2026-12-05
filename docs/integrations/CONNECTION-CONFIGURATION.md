# Connection Configuration Guide

Each organisation independently configures zero, one, or multiple connections via `/admin/integrations/connections` or `POST /api/integrations/connections`.
- Supported authentication types: `OAuth2ClientCredentials`, `MutualTls`, `ClientCertificate`, `BasicAuthLegacy` (legacy ECC only), `SshKey` (SFTP), `ApiKey`.
- Connection testing (`POST /api/integrations/connections/{id}/test`) is read-only by default.
- Secrets are submitted via header `X-Integration-Secret` and persisted only as opaque `vault://org-{orgId}/...` references.
- Organisations with no configured connections remain completely unaffected.
