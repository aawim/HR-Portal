# PeopleAxis Rebranding & Transformation Changelog

## Phase 1–2: Brand Identity & Centralised Configuration
- Created original PeopleAxis SVG brand suite under `HRM.UI/wwwroot/brand/` (`peopleaxis-logo.svg`, `peopleaxis-logo-light.svg`, `peopleaxis-logo-dark.svg`, `peopleaxis-logo-vertical.svg`, `peopleaxis-symbol.svg`, `peopleaxis-monochrome.svg`, `peopleaxis-compact.svg`, `favicon.svg`, PWA icons) and `HRM.UI/wwwroot/manifest.webmanifest`.
- Added strongly typed `BrandingOptions`, `TenantBrandingOptions`, `UserAppearancePreferences`, `EffectiveBrandingDto`, `IBrandingService`, `BrandingService`, `IThemeService`, `ThemeService`.
- Added `"Branding"` configuration blocks to `HRM.UI/appsettings.json` and `HRM.Api/appsettings.json`.

## Phase 3: Colour System, Typography & Distinct Portal Themes
- Implemented PeopleAxis colour tokens (`#101D36`, `#2563EB`, `#1D4ED8`, `#60A5FA`, `#0D9488`, `#DBEAFE`, dark mode `#0B1220`/`#0F172A`/`#1E293B`/`#334155`, high-contrast mode, RTL Dhivehi/Arabic typography) in `HRM.UI/wwwroot/css/theme.css`, `tailwind.config.js`, and `HRM.UI/wwwroot/js/theme.js`.
- Preserved distinct visual identities for Online (`.portal-online`), Admin (`.portal-admin`), SuperAdmin (`.portal-superadmin`, `#ADD8E6`), and Developer (`.portal-developer`) portals.

## Phase 4–5: Icons, Layouts, Shared UI & Commercial SaaS Platform
- Expanded `HRM.UI/Components/AppIcon.razor` with all 31 canonical PeopleAxis module icons.
- Updated `App.razor`, `MainLayout.razor`, `Sidebar.razor`, `Topbar.razor`, `Index.razor`, `GlobalHelpdeskWidget.razor`, `DocumentQrVerificationBar.razor`, `CertificateVerificationPage.razor`, and `SuperAdminPortalPage.razor`.
- Added reusable components: `PeopleAxisPageHeader.razor`, `MetricCard.razor`, `FeatureGateBanner.razor`.
- Added PeopleAxis Product Ecosystem page (`/modules`), 14-step Resumable Tenant Onboarding Wizard (`/onboarding`), Platform Admin SaaS Panel (`/superadmin/tenants`, `/superadmin/subscriptions`), and Tenant Branding & Subscription Settings (`/admin/settings/subscription`, `/admin/settings/branding`).
- Added `PeopleAxisSaaSService`, `ManualInvoicePaymentGateway`, `CommercialAuthProviderRegistry`, `PeopleAxisSaaSController` (`/api/saas/*`), and additive `SAAS_` SQL schema script.
