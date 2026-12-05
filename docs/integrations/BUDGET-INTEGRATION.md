# Budget & Expenditure Integration

- Uses `IBudgetConnector` to import authorised SAP budget snapshots (annual allocations, cost centre budgets, commitments, actuals) as reference data without overwriting SAP as the financial source of truth.
- Never blocks DHR payroll calculation on budget variance unless an explicit organisation policy is configured.
