namespace HRM.Integrations.Contracts;

public static class IntegrationProviderCodes
{
    public const string SapS4HanaCloud = "SAP_S4HANA_CLOUD";
    public const string SapS4HanaOnPremise = "SAP_S4HANA_ONPREMISE";
    public const string SapEcc = "SAP_ECC";
    public const string SapSuccessFactors = "SAP_SUCCESSFACTORS";
    public const string SapIntegrationSuite = "SAP_INTEGRATION_SUITE";
    public const string GenericRest = "GENERIC_REST";
    public const string GenericSoap = "GENERIC_SOAP";
    public const string Sftp = "SFTP";
    public const string FileExport = "FILE_EXPORT";
}

public static class IntegrationCapabilities
{
    public const string EmployeeMasterData = "EmployeeMasterData";
    public const string OrganisationStructure = "OrganisationStructure";
    public const string CostCentres = "CostCentres";
    public const string GeneralLedger = "GeneralLedger";
    public const string PayrollPosting = "PayrollPosting";
    public const string Attendance = "Attendance";
    public const string Assets = "Assets";
    public const string Budget = "Budget";
    public const string PaymentStatus = "PaymentStatus";
    public const string Reconciliation = "Reconciliation";
}

public static class IntegrationPermissions
{
    public const string View = "integrations.view";
    public const string ConnectionsView = "integrations.connections.view";
    public const string ConnectionsCreate = "integrations.connections.create";
    public const string ConnectionsUpdate = "integrations.connections.update";
    public const string ConnectionsDisable = "integrations.connections.disable";
    public const string ConnectionsTest = "integrations.connections.test";
    public const string CredentialsManage = "integrations.credentials.manage";
    public const string MappingsView = "integrations.mappings.view";
    public const string MappingsManage = "integrations.mappings.manage";
    public const string MappingsApprove = "integrations.mappings.approve";
    public const string JobsView = "integrations.jobs.view";
    public const string JobsExecute = "integrations.jobs.execute";
    public const string JobsRetry = "integrations.jobs.retry";
    public const string JobsCancel = "integrations.jobs.cancel";
    public const string ConflictsResolve = "integrations.conflicts.resolve";
    public const string LogsView = "integrations.logs.view";
    public const string PayloadsView = "integrations.payloads.view";
    public const string ReconciliationView = "integrations.reconciliation.view";
    public const string ReconciliationApprove = "integrations.reconciliation.approve";
    public const string PayrollPrepare = "integrations.payroll.prepare";
    public const string PayrollApprove = "integrations.payroll.approve";
    public const string PayrollPost = "integrations.payroll.post";
    public const string PayrollReverse = "integrations.payroll.reverse";
    public const string HealthView = "integrations.health.view";
}

public static class IntegrationFeatureKeys
{
    public const string Core = "integrations.core";
    public const string Sap = "integrations.sap";
    public const string SapEmployee = "integrations.sap.employee";
    public const string SapFinance = "integrations.sap.finance";
    public const string SapPayroll = "integrations.sap.payroll";
    public const string SapAttendance = "integrations.sap.attendance";
    public const string SapAssets = "integrations.sap.assets";
    public const string SapBudget = "integrations.sap.budget";
    public const string Reconciliation = "integrations.reconciliation";
    public const string CustomApi = "integrations.custom-api";
    public const string Sftp = "integrations.sftp";
}
