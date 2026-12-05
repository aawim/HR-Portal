using System.ComponentModel.DataAnnotations;

namespace HRM.DTOs.Organisation;

public sealed class TenantOnboardingFlowDto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long Version { get; set; }
    public OrganisationSettingsDto Organisation { get; set; } = new();
    public string IndustryCode { get; set; } = "";
    public string DepartmentName { get; set; } = "Administration";
    public int DepartmentTypeId { get; set; }
    public List<int> OrganisationPermissionIds { get; set; } = [];
    public string IdentityNumber { get; set; } = "";
    public bool IsForeigner { get; set; }
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = "";
    public DateTime? DateOfBirth { get; set; }
    public int GenderTypeId { get; set; }
    public int NationalityId { get; set; }
    public string Email { get; set; } = "";
    public string Mobile { get; set; } = "";
    public string EmployeeNumber { get; set; } = "";
    public int JobTypeId { get; set; }
    public int PositionId { get; set; }
    public string PositionName { get; set; } = "";
    public decimal BasicSalary { get; set; }
    public DateTime JoinedDate { get; set; } = DateTime.UtcNow.AddHours(5).Date;
    public bool GrantAdminPortal { get; set; }
    public List<int> AdministratorPermissionIds { get; set; } = [];
    public List<string> PackCodes { get; set; } = [];
    public int CurrentStep { get; set; }
    public string Status { get; set; } = "Draft";
    public int? AdministratorUserId { get; set; }
    public int? DepartmentId { get; set; }
    public int? JobId { get; set; }

    public void ValidateActivation()
    {
        var today = DateTime.UtcNow.AddHours(5).Date;
        if (string.IsNullOrWhiteSpace(Organisation.Name) || Organisation.Name.Length > 250 || string.IsNullOrWhiteSpace(Organisation.RegistrationNumber) || Organisation.RegistrationNumber.Length > 50 || string.IsNullOrWhiteSpace(IndustryCode) || string.IsNullOrWhiteSpace(DepartmentName) || DepartmentName.Length > 250)
            throw new InvalidOperationException("Complete organisation information, primary industry and first department.");
        if (string.IsNullOrWhiteSpace(IdentityNumber) || IdentityNumber.Length > 50 || string.IsNullOrWhiteSpace(FirstName) || FirstName.Length > 250 || MiddleName?.Length > 250 || string.IsNullOrWhiteSpace(LastName) || LastName.Length > 250 || Email.Length > 128 || Mobile.Length > 20 || EmployeeNumber.Length > 50 || !new EmailAddressAttribute().IsValid(Email))
            throw new InvalidOperationException("Complete the administrator identity, name and valid email address.");
        if (DateOfBirth is null || DateOfBirth.Value.Year < 1850 || DateOfBirth.Value.Date >= today || GenderTypeId is < 1 or > 2 || NationalityId <= 0 || JobTypeId <= 0 || (PositionId <= 0 && string.IsNullOrWhiteSpace(PositionName)) || PositionName.Length > 250 || BasicSalary < 0 || BasicSalary > 999999999 || JoinedDate.Year < 1900 || JoinedDate.Date > today)
            throw new InvalidOperationException("Complete the administrator birth date, nationality, employment type, position and joining date.");
        if (!GrantAdminPortal || OrganisationPermissionIds.Count == 0 || AdministratorPermissionIds.Count == 0 || AdministratorPermissionIds.Except(OrganisationPermissionIds).Any())
            throw new InvalidOperationException("Enable Admin Portal access and assign administrator permissions within the organisation permission ceiling.");
    }
}

public sealed class TenantOnboardingOptionsDto
{
    public OrganisationSettingsData OrganisationOptions { get; set; } = new();
    public List<HRM.DTOs.Roles.PermissionDefinitionDto> Permissions { get; set; } = [];
    public List<OrganisationSettingsOption> Positions { get; set; } = [];
}

public sealed record TenantSetupStatusDto(bool Required, Guid? FlowId, IReadOnlyList<string> CompletedSteps);
