# SAP Connector Profiles

| Provider Code | SAP System | Primary Protocols | Supported Capabilities |
|---|---|---|---|
| `SAP_S4HANA_CLOUD` | SAP S/4HANA Cloud (Public/Private) | OData V2/V4, Journal Entry – Post | Employees, Cost Centres, GL, Payroll Posting, Budget, Reconciliation |
| `SAP_S4HANA_ONPREMISE` | SAP S/4HANA On-Premise | HTTPS OData/SOAP via VPN / Integration Suite | Employees, Cost Centres, GL, Payroll Posting, Assets, Budget, Reconciliation |
| `SAP_ECC` | SAP ECC & SAP HCM | SOAP/HTTP, IDoc via middleware, SFTP | Employees, Cost Centres, GL, Payroll Posting, Attendance, Reconciliation |
| `SAP_SUCCESSFACTORS` | SAP SuccessFactors Employee Central | OData V2, CompoundEmployee | Employees, Organisation Structure, Attendance |
| `SAP_INTEGRATION_SUITE` | SAP BTP Integration Suite | HTTPS iFlows | All capabilities |
| `GENERIC_REST` | Generic ERP / Accounting | HTTPS JSON REST | Employees, Cost Centres, Payroll Posting, Attendance, Budget |
| `SFTP` | Secure File Transfer | SFTP (SSH key), CSV/XML | Employees, Payroll Posting, Attendance, Budget |

No Windows-only RFC/BAPI binaries are bundled into the cross-platform Worker.
