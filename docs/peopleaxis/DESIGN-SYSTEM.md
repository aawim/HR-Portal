# PeopleAxis Design System

## Colour Tokens (`HRM.UI/wwwroot/css/theme.css` & `tailwind.config.js`)
### Primary Brand Palette
- **Brand Navy**: `#101D36` (`--pa-brand-navy`, `brand-navy`)
- **Primary Blue**: `#2563EB` (`--pa-primary`, `brand-primary`)
- **Primary Hover**: `#1D4ED8` (`--pa-primary-hover`, `brand-hover`)
- **Accent Blue**: `#60A5FA` (`--pa-accent`, `brand-accent`)
- **Secondary Teal**: `#0D9488` (`--pa-secondary`, `brand-teal`)
- **Light Blue**: `#DBEAFE` (`--pa-light-blue`, `brand-light`)

### Neutral & Dark Theme Surfaces
- Light: Page `#F8FAFC`, Card `#FFFFFF`, Secondary `#F1F5F9`, Border `#E2E8F0`, Primary Text `#0F172A`, Secondary `#475569`, Muted `#64748B`.
- Dark (`[data-theme="dark"]`): Background `#0B1220`, Surface `#0F172A`, Elevated `#1E293B`, Border `#334155`, Primary Text `#F8FAFC`, Secondary `#CBD5E1`, Accent `#60A5FA`.
- High Contrast (`[data-contrast="high"]`): Reinforced border and text contrast in both light and dark modes.

## Distinct Portal Themes (Preserved)
| Portal | Shell Class | Light Sidebar | Dark Sidebar | Accent |
|---|---|---|---|---|
| Employee (`Online`) | `.portal-online` | `#075985` | `#0C2A3E` | `#2563EB` |
| Organisation (`Admin`) | `.portal-admin` | `#008080` | `#0B3536` | `#0D9488` |
| Platform (`SuperAdmin`) | `.portal-superadmin` | `#ADD8E6` (dark navy ink) | `#163A4A` | `#0369A1` |
| Technical (`Developer`) | `.portal-developer` | `#92400E` | `#451A03` | `#D97706` |

## Typography & RTL
- Primary font: `Inter`, system sans-serif fallback.
- Dhivehi / Arabic support: `.font-dhivehi`, `[lang="dv"]`, `[lang="ar"]`, and `[dir="rtl"]` mirroring utilities.
- Scale classes: `.pa-metric-value` (28–32px), `.pa-page-title` (24px), `.pa-section-heading` (17px), `.pa-card-heading` (15px), `.pa-body` (14px), `.pa-table-text` (13px), `.pa-meta-label` (12px).

## Shared Components
- `PeopleAxisPageHeader.razor`: Compact, transparent, borderless page header aligned with `HRM.UI/docs/UI_DESIGN_STANDARD.md`.
- `MetricCard.razor`: Standardised KPI metric card.
- `FeatureGateBanner.razor`: Subscription upgrade prompt without exposing restricted data.
