# PeopleAxis Deployment Guide

## Independent Deployability
- `HRM.Api` and `HRM.UI` remain independently deployable services communicating over HTTPS (`Backend:Origin` / `Application:PublicOrigin`).
- Configure environment-specific domains via `appsettings.{Environment}.json` or environment variables (e.g. `app.peopleaxis.example`, `api.peopleaxis.example`, `admin.peopleaxis.example`) — no unverified domains are hardcoded in source.

## Pre-Deployment Checklist
1. Apply additive SQL script `HRM.Api/Database/Scripts/20261205_PeopleAxisSaaSPlatform.sql` to the target SQL Server database.
2. Configure `Branding:*` settings in `HRM.Api` and `HRM.UI` for your environment (`SupportEmail`, `WebsiteUrl`, `TermsOfServiceUrl`, `PrivacyPolicyUrl`, `EnableEfaasIdentityProvider`).
3. Configure `Authentication:*` credentials per environment (never reuse government eFaas secrets in commercial environments).
4. Configure separate `ConnectionStrings:*` (`DefaultConnection`, `AuditConnection`, `ErrorLogsConnection`, `AuditLogsConnection`, `ActivityLogsConnection`) and `DataProtection:*` keys per environment.
5. Rebuild Tailwind CSS (`npm run build:css` / `npm.cmd run build:css`) before publishing `HRM.UI`.
6. Verify `/health/live` on `HRM.UI` and `/health` on `HRM.Api`.
