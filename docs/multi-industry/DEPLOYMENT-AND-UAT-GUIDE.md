# Universal Multi-Industry HCM — Deployment & UAT Guide

## Safe Rollout Order
1. Apply additive SQL scripts in order (zero destructive operations):
   - `HRM.Api/Database/Scripts/20261205_PeopleAxisSaaSPlatform.sql` (`SAAS_`)
   - `HRM.Api/Database/Scripts/20261205_EnterpriseIntegrationHub.sql` (`INT_`)
   - `HRM.Api/Database/Scripts/20261205_SoeCommercialEmploymentFramework.sql` (`EP_`)
   - `HRM.Api/Database/Scripts/20261205_UniversalMultiIndustryHCM.sql` (`MI_`)
2. Deploy `HRM.Api`, `HRM.UI`, and `HRM.Integrations.Worker` independently.
3. Run `IIndustryProfileService.AssessExistingOrganisation` for existing government entities; keep them on `GOVERNMENT` baseline until explicitly approved for changes.
4. Enable industry capabilities per organisation via `/admin/organisation/industry-workspace`.

## Industry UAT Checklist
- **Hospitality**: Verify service charge revenue reconciliation, bed occupancy check-in/out, crew certification expiry blocking, and offline mobile check-in deduplication.
- **Education**: Verify lecturer session/practical/supervision/marking claims feed into payroll without duplicate payment.
- **NGO & Retail**: Verify 100% donor split validation, volunteer exclusion from employee payroll, cancelled sale commission reversal, and Simplified SME navigation.
