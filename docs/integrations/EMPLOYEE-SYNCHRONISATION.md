# Employee Master Data Synchronisation & Legacy SAPNumber Migration

## Legacy `Jobs.SAPNumber` Migration (`SapNumberMigrationPlanner`)
- Existing `Jobs.SAPNumber` (`varchar(50)`) is preserved for backward compatibility.
- `INT_IntegrationExternalReferences` supports multiple SAP systems, clients, company codes, historical assignments, transfers, and re-employment.
- `SapNumberMigrationPlanner.PlanMigration` imports valid mappings while flagging duplicates across individuals, missing active-job numbers, and ambiguous multi-job assignments for manual review — never overwriting existing references.

## Field Ownership & Conflict Protection
- Default policy: `FieldOwnershipManualReview` (never unrestricted last-write-wins).
- Missing external records never automatically terminate employees in DHR.
- Sensitive personal/bank fields are synchronised only when explicitly mapped and authorised.
