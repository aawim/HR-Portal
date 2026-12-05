# PeopleAxis — Enterprise Design System, Multi-Tenant Branding & Settings Architecture

## 1. PeopleAxis Signature Design System
- **Semantic Design Tokens (`HRM.UI/wwwroot/css/theme.css`)**:
  - Signature defaults: Primary `#4F46E5`, Primary Hover `#4338CA`, Accent `#818CF8`, Secondary `#334155`, Sidebar `#172033`, App Background `#F5F7FB`, Surface `#FFFFFF`, Font `Inter` with `Faruma` Dhivehi/RTL fallback.
  - Distinct portal visual identities preserved: Online (`#075985`), Admin (`#008080`), SuperAdmin (`#ADD8E6` light blue), Developer (`#92400E`).
  - Supports Light, Dark, System, High Contrast (`data-contrast="high"`), Display Density (`Compact`, `Comfortable`, `Spacious`), and Reduced Motion.
- **Command Palette (`CommandPalette.razor`)**: Unified `Ctrl+K` / `Cmd+K` search across authorised workspaces, settings, IAM, and provisioning routes.

## 2. Centralised 5-Level Settings Engine
- **Service**: `HRM.Application/Services/Settings/EnterpriseSettingsService.cs` (`IEnterpriseSettingsService`).
- **Resolution Order**: `UserOrganisation` → `UserGlobal` → `RoleWorkspace` → `Organisation` → `Platform`, with mandatory enforcement overrides (`PlatformEnforced`, `OrganisationEnforced`, `SubscriptionRestricted`) taking precedence (except WCAG accessibility preferences, which remain always user-overridable).
- **Caching**: Deterministic versioned cache keys (`pa:settings:org:{orgId}:u:{userId}:ws:{ws}:tv:{themeVer}:pv:{policyVer}`).

## 3. PeopleAxis Theme Studio & Branding Governance
- **12 Accessible Presets**: `PeopleAxis Signature`, `Corporate`, `Healthcare`, `Hospitality`, `Executive`, `Education`, `Minimal Light`, `Modern Dark`, `Ocean`, `Forest`, `Slate`, `High Contrast`.
- **Immutable Versioning & Rollback**: Published versions cannot be mutated in place; rollback publishes a new auditable version and bumps tenant policy version.
- **Security & WCAG 2.2 AA**: Strict 6-digit hex validation (no arbitrary CSS injection), WCAG luminance contrast check, subscription entitlement enforcement (`FeatureKeys.EnterpriseCustomBranding`), and branding asset validation blocking `.exe`/`.js`/`.html`/unsanitised `<script>` SVG.

## 4. Database Schema & API
- **SQL Schema (`SET_` prefix)**: `HRM.Api/Database/Scripts/20261205_MultiTenantSettingsAndThemeStudio.sql` & EF migration `20261205160000_MultiTenantSettingsAndThemeStudio`.
- **API Controller**: `/api/settings` (`EnterpriseSettingsController.cs`) & UI HTTP client (`EnterpriseSettingsApiClient.cs`).
- **UI Pages**:
  - Theme Studio: `/admin/settings/theme-studio` (`ThemeStudioPage.razor`)
  - Organisation Settings Centre: `/admin/settings/enterprise` (`OrganisationSettingsCentrePage.razor`)
  - My Settings: `/online/settings` & `/my/settings` (`MySettingsPage.razor`)

## 5. Developer Guidelines
- Always use semantic CSS variables (`--pa-primary`, `--app-page-bg`, `--app-surface-bg`, etc.) and Tailwind utilities; never hardcode tenant brand colours or inject raw CSS.
- Always route UI settings/theme mutations through `EnterpriseSettingsApiClient` — never query `SET_*` tables directly from `HRM.UI`.
