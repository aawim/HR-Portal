namespace HRM.UI.Services.Payroll;

/// <summary>
/// Holds the organisation currently selected on the payroll page for this user circuit.
/// The payroll API client reads this value and sends it only on payroll requests.
/// </summary>
public sealed class PayrollOrganisationSelection
{
    public int? OrganisationId { get; private set; }

    public void Select(int? organisationId)
        => OrganisationId = organisationId is > 0 ? organisationId : null;
}
