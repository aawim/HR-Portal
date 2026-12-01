using HRM.DTOs;
using HRM.DTOs.Leadership;
using HRM.Models.Leadership;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services;

public sealed partial class LeadershipAdministrationService
{
    public async Task<ServiceResult> SaveLeadershipPersonAsync(LeadershipPersonInput input, CancellationToken ct = default)
    {
        await RequireAdministratorAsync();
        if (string.IsNullOrWhiteSpace(input.FullName) || input.FullName.Length > 200 || input.Identifier?.Length > 100 || input.Email?.Length > 254) return ServiceResult.Fail("Enter a valid person name, identifier, and email.");
        await using var db = await factory.CreateDbContextAsync(ct);
        if (input.LinkedIndividualId.HasValue && !await db.Individuals.AnyAsync(x => x.BusinessEntityId == input.LinkedIndividualId, ct)) return ServiceResult.Fail("The linked HR person does not exist.");
        var person = input.LeadershipPersonId == 0 ? new LeadershipPerson() : await db.LeadershipPeople.SingleOrDefaultAsync(x => x.LeadershipPersonId == input.LeadershipPersonId, ct) ?? throw new KeyNotFoundException("Leadership person not found.");
        person.FullName = input.FullName.Trim(); person.Identifier = input.Identifier?.Trim(); person.Email = input.Email?.Trim(); person.LinkedIndividualId = input.LinkedIndividualId; person.IsActive = input.IsActive;
        if (input.LeadershipPersonId == 0) db.LeadershipPeople.Add(person);
        await db.SaveChangesAsync(ct); return ServiceResult.Ok("Appointed person saved.");
    }

    public async Task<ServiceResult> SaveAppointingAuthorityAsync(LeadershipAppointingAuthorityInput input, CancellationToken ct = default)
    {
        await RequireAdministratorAsync();
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 200 || string.IsNullOrWhiteSpace(input.AuthorityType) || input.AuthorityType.Length > 100) return ServiceResult.Fail("Enter a valid authority name and type.");
        await using var db = await factory.CreateDbContextAsync(ct);
        if (input.LinkedOrganisationId.HasValue && !await db.Organisations.AnyAsync(x => x.BusinessEntityID == input.LinkedOrganisationId, ct)) return ServiceResult.Fail("The linked organisation does not exist.");
        if (await db.LeadershipAppointingAuthorities.AnyAsync(x => x.Name == input.Name.Trim() && x.LeadershipAppointingAuthorityId != input.LeadershipAppointingAuthorityId, ct)) return ServiceResult.Fail("Appointing authority already exists.");
        var authority = input.LeadershipAppointingAuthorityId == 0 ? new LeadershipAppointingAuthority() : await db.LeadershipAppointingAuthorities.SingleOrDefaultAsync(x => x.LeadershipAppointingAuthorityId == input.LeadershipAppointingAuthorityId, ct) ?? throw new KeyNotFoundException("Appointing authority not found.");
        authority.Name = input.Name.Trim(); authority.AuthorityType = input.AuthorityType.Trim(); authority.LinkedOrganisationId = input.LinkedOrganisationId; authority.IsActive = input.IsActive;
        if (input.LeadershipAppointingAuthorityId == 0) db.LeadershipAppointingAuthorities.Add(authority);
        await db.SaveChangesAsync(ct); return ServiceResult.Ok("Appointing authority saved.");
    }

    public async Task<ServiceResult> SaveResponsibilityTypeAsync(LeadershipResponsibilityTypeInput input, CancellationToken ct = default)
    {
        await RequireAdministratorAsync();
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 50 || input.Description?.Length > 500) return ServiceResult.Fail("Enter a valid responsibility type.");
        await using var db = await factory.CreateDbContextAsync(ct);
        if (await db.LeadershipResponsibilityTypes.AnyAsync(x => x.Name == input.Name.Trim() && x.LeadershipResponsibilityTypeId != input.LeadershipResponsibilityTypeId, ct)) return ServiceResult.Fail("Responsibility type already exists.");
        var type = input.LeadershipResponsibilityTypeId == 0 ? new LeadershipResponsibilityType() : await db.LeadershipResponsibilityTypes.SingleOrDefaultAsync(x => x.LeadershipResponsibilityTypeId == input.LeadershipResponsibilityTypeId, ct) ?? throw new KeyNotFoundException("Responsibility type not found.");
        type.Name = input.Name.Trim(); type.Description = input.Description?.Trim(); type.IsActive = input.IsActive;
        if (input.LeadershipResponsibilityTypeId == 0) db.LeadershipResponsibilityTypes.Add(type);
        await db.SaveChangesAsync(ct); return ServiceResult.Ok("Responsibility type saved.");
    }
}
