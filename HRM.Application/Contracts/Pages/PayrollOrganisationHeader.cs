namespace HRM.Application.Contracts.Pages;

/// <summary>
/// Header used by the payroll UI to tell the payroll API which organisation the user
/// has selected. Only payroll requests send this header.
/// </summary>
public static class PayrollOrganisationHeader
{
    public const string Name = "X-HRM-Payroll-Organisation";
}
