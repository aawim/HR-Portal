# Asset Management Integration

- Uses `IAssetConnector` to synchronise asset custody, issuance, transfers, and offboarding returns with SAP equipment/asset records where configured.
- Differentiates employee-issued inventory from financial fixed assets; never automatically posts depreciation or disposal accounting entries without finance approval.
- Preserves existing `AM_*` asset issuance, acceptance, maintenance, and clearance workflows.
