# Cost Centre Mapping & Multi-Split Allocations

## Schema & Validation
- `INT_FinanceCostCentres`: Effective-dated organisation cost centres mapped to SAP `ExternalCostCentreCode`, `CompanyCode`, and `ControllingArea`.
- `INT_JobCostCentreAllocations`: Multi-split employee allocations (e.g., 60% / 30% / 10%).
- `INT_PayrollCostCentreAllocations`: Immutable payroll-run allocation snapshots.
- `CostCentreAllocationValidator.ValidateAllocations` enforces exact `100.00m` total using `decimal` arithmetic and rejects expired or inactive cost centres before financial posting.
