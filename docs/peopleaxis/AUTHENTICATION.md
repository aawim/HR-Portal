# PeopleAxis Commercial Authentication & Government Decoupling

## Configurable Identity Architecture (`ICommercialAuthProviderRegistry`)
PeopleAxis decouples from mandatory government-only authentication via `CommercialAuthProviderRegistry` (`HRM.Application/Services/SaaS/CommercialAuthProviderRegistry.cs`), exposed at `GET /api/saas/auth/providers`:
- **PeopleAxis Local Accounts** (`local`): Configurable commercial accounts (email verification, password reset, MFA/passkey roadmap).
- **OpenID Connect / Enterprise SSO** (`oidc`): Standards-based OIDC 1.0 provider.
- **Microsoft Entra ID** (`entra`): Corporate Azure AD / M365 SSO.
- **Google Workspace Identity** (`google`): Google OIDC sign-in.
- **eFaas (Optional Regional Provider)** (`efaas`): Controlled by `Branding:EnableEfaasIdentityProvider` (default `true` for backward compatibility; set `false` for non-Maldives or commercial-only deployments).

## Government Decoupling Checklist
- Customer-facing "Government HR Platform / Maldives Digital Service" strings replaced with centralised `IBrandingService` PeopleAxis branding.
- Onboarding wizard supports selectable jurisdiction/statutory profiles (`StandardCommercial`, `MaldivesPrivateSector`, `HospitalityResort`, `InternationalMultiJurisdiction`, and optional `MaldivesCivilServiceOptional`).
- Zero government secrets, certificates, or confidential datasets are embedded in commercial configuration.
- Existing `EfaasAuthentication.cs` and backend auth proxy remain intact so existing deployments experience zero breaking changes.
