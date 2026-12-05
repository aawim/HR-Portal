using HRM.DTOs.Roles;

namespace HRM.DTOs;

public enum UserSettingsTab { Accounts, Permissions, Staff, Enrollment, Organisation }
public class ManagedUserDto
{
    public int Id { get; set; }
    public int IndividualId { get; set; }
    public int? OrganisationId { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? TeamId { get; set; }
    public string? TeamName { get; set; }
    public string Username { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Mobile { get; set; }
    public bool Active { get; set; }
    public bool Approved { get; set; }
    public int StateId { get; set; }
    public string SsoStatus { get; set; } = "";
    public string EmploymentStatus { get; set; } = "Individual";
    public List<int> DirectPermissionIds { get; set; } = new();
    public List<int> RoleIds { get; set; } = new();
}
public class ManagedStaffDto
{
    public int IndividualId { get; set; }
    public int? OrganisationId { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? TeamId { get; set; }
    public string? TeamName { get; set; }
    public string Name { get; set; } = "";
    public string? EmployeeNumber { get; set; }
    public string EmploymentStatus { get; set; } = "Individual";
}
public class ManagedEnrollmentDto
{
    public int Id { get; set; }
    public int IndividualId { get; set; }
    public int? OrganisationId { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? TeamId { get; set; }
    public string? TeamName { get; set; }
    public string Name { get; set; } = "";
    public string Number { get; set; } = "";
    public string EmploymentStatus { get; set; } = "Individual";
}
public class UserSettingsData
{
    public bool IsSuperAdmin { get; set; }
    public int OrganisationId { get; set; }
    public string OrganisationName { get; set; } = "";
    public int UserOrganisationId { get; set; }
    public List<PermissionSettingOption> Organisations { get; set; } = new();
    public List<PermissionSettingOption> Departments { get; set; } = new();
    public List<PermissionSettingOption> Teams { get; set; } = new();
    public List<ManagedUserDto> Users { get; set; } = new();
    public List<ManagedStaffDto> Staff { get; set; } = new();
    public List<ManagedStaffDto> People { get; set; } = new();
    public List<ManagedEnrollmentDto> Enrollments { get; set; } = new();
    public List<PermissionDefinitionDto> Permissions { get; set; } = new();
    public List<AccessRoleDto> Roles { get; set; } = new();
    public List<int> OrganisationPermissionIds { get; set; } = new();
    public List<PermissionSettingOption> AccountStates { get; set; } = new();
}
