# Attendance & Timesheet Integration

- Uses `IAttendanceConnector` implemented across SAP, REST, and SFTP providers.
- Exports approved/finalised attendance summaries (regular hours, approved overtime, holiday work, approved leave, shift/duty allocations) via configurable allowlisted time-type mappings.
- Raw biometric events are never overwritten by external ERP systems, preserving the existing segment-based attendance reconciliation engine (`AR_*`).
