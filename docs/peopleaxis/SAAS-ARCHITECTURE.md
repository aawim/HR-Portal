# PeopleAxis Commercial SaaS Architecture

## Existing Architecture Preserved
- **Clean Architecture Layers**: `HRM.Core` (domain constants, DTOs, models) -> `HRM.Application` (contracts, interfaces, shared services) -> `HRM.Api` (REST API, EF Core persistence, auth, rate limiting, health checks) -> `HRM.UI` (Blazor Server UI communicating over HTTP clients).
- **Independent Deployability**: `HRM.UI` and `HRM.Api` remain independently deployable with separate appsettings, DataProtection keys, and health checks.
- **Companion Services Preserved**: `HRM.Payroll.Worker`, `HRM.AuditLogs`, `HRM.ActivityLogs`, `HRM.ErrorLogs`, `Intranet.*`, `DHR.Communications.*`, `DHR.TalentManagement.*`, `DHR.AttendanceConnector.*`, `HRM.AttendanceEdgeAgent`.

## Commercial SaaS Additions
- **Centralised Branding & Theme**: `IBrandingService`, `BrandingService`, `IThemeService`, `ThemeService` (`HRM.Application/Services/SaaS/`).
- **Subscription & Entitlement Engine**: `ISubscriptionService`, `IFeatureEntitlementService`, `IUsageMeteringService`, `ITenantLimitService`.
- **Resumable 14-Step Tenant Onboarding**: `ITenantOnboardingService` and `/onboarding` UI wizard.
- **Platform Administration Portal**: `IPlatformAdminService` and `PlatformSaaSManagementPanel` integrated into `/superadmin/tenants` and `/superadmin/subscriptions`.
- **Payment & Auth Abstractions**: `IPaymentGateway` (`ManualInvoicePaymentGateway`) and `ICommercialAuthProviderRegistry` (`CommercialAuthProviderRegistry`).
- **REST API Surface**: `PeopleAxisSaaSController` (`/api/saas/*`).
