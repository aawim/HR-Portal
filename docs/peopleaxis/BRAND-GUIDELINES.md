# PeopleAxis Brand Guidelines

## Brand Identity
- **Product Name**: PeopleAxis
- **Short Name**: PA
- **Tagline**: People. Performance. Progress.
- **Category**: Enterprise Human Capital and Workforce Management Platform
- **Brand Personality**: Professional, modern, trustworthy, intelligent, innovative, and people-centric.

## Brand Symbol Concept
The PeopleAxis mark features a central circular hub (people at the core) connected by three intersecting axes and six satellite nodes within an orbital ring, representing connected organisational structures, unity, and the central axis uniting people, processes, and technology.

## Asset Inventory (`HRM.UI/wwwroot/brand/`)
| Asset | Purpose |
|---|---|
| `peopleaxis-logo.svg` | Primary horizontal lockup |
| `peopleaxis-logo-light.svg` | Light-background horizontal lockup |
| `peopleaxis-logo-dark.svg` | Dark-background horizontal lockup |
| `peopleaxis-logo-vertical.svg` | Stacked vertical lockup for login/splash screens |
| `peopleaxis-symbol.svg` | Standalone symbol mark |
| `peopleaxis-monochrome.svg` | Monochrome dark-ink lockup for printable documents, PDFs, and payslips |
| `peopleaxis-compact.svg` | Compact 40x40 rounded badge for sidebars and headers |
| `favicon.svg` | Scalable browser favicon |
| `icons/icon-192.svg`, `icons/icon-512.svg`, `icons/apple-touch-icon.svg` | PWA & mobile icons (linked via `manifest.webmanifest`) |

## Three-Tier Branding Hierarchy
1. **Platform Level (`BrandingOptions`)**: Central PeopleAxis defaults from `appsettings.json` / environment variables.
2. **Tenant Level (`TenantBrandingOptions`)**: Isolated per-tenant display name, logos, and hex accents; never leaks across tenants.
3. **User Level (`UserAppearancePreferences`)**: Light/Dark/System mode, high contrast, font scale, and RTL support.
