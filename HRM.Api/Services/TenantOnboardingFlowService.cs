using System.Data;
using System.Text.Json;
using HRM.Components.Shared;
using HRM.DTOs.Organisation;
using HRM.Models;
using HRM.Models.Archives;
using HRM.Models.WorkPlanning;
using HRM.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services;

public sealed class TenantOnboardingFlowService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IOperationLogService logs)
{
    private async Task<int> RequireSuperAsync()
    {
        var actor = await access.RequireContextAsync();
        await using var db = await factory.CreateDbContextAsync();
        if (!await HRM.Helpers.PlatformAdministratorAccess.HasAsync(db, actor.UserId))
            throw new UnauthorizedAccessException("Super Admin access is required for Tenant Onboarding.");
        return actor.UserId;
    }

    public async Task<List<TenantOnboardingFlowDto>> ListAsync(CancellationToken ct)
    {
        await RequireSuperAsync();
        await using var db = await factory.CreateDbContextAsync(ct);
        var rows = await db.Set<TenantOnboardingFlow>().AsNoTracking().OrderByDescending(x => x.UpdatedAtUtc).Take(100).ToListAsync(ct);
        return rows.Select(Read).ToList();
    }

    private static TenantOnboardingFlowDto Read(TenantOnboardingFlow row)
    {
        var value = JsonSerializer.Deserialize<TenantOnboardingFlowDto>(row.PayloadJson)!;
        value.Id = row.Id;
        value.Version = row.Version;
        value.Status = row.Status;
        value.Organisation.Id = row.OrganisationId ?? 0;
        value.AdministratorUserId = row.AdministratorUserId;
        return value;
    }

    public async Task<TenantOnboardingFlowDto> SaveAsync(TenantOnboardingFlowDto input, CancellationToken ct)
    {
        var actor = await RequireSuperAsync();
        if (input.Id == Guid.Empty) throw new InvalidOperationException("A draft identifier is required.");
        await using var db = await factory.CreateDbContextAsync(ct);
        var row = await db.Set<TenantOnboardingFlow>().SingleOrDefaultAsync(x => x.Id == input.Id, ct);
        if (row is null)
        {
            if (input.Version != 0) throw new InvalidOperationException("Draft not found.");
            row = new() { Id = input.Id, CreatedByUserId = actor };
            db.Add(row);
        }
        if (row.Status != "Draft") throw new InvalidOperationException("An activated onboarding record cannot be edited.");
        if (row.Version != input.Version) throw new InvalidOperationException("The draft changed. Reload before saving.");
        input.Organisation.Id = 0;
        input.AdministratorUserId = null;
        input.DepartmentId = null;
        input.JobId = null;
        input.CurrentStep = Math.Clamp(input.CurrentStep, 0, 4);
        row.PayloadJson = JsonSerializer.Serialize(input);
        row.UpdatedAtUtc = DateTime.UtcNow;
        row.Version++;
        await db.SaveChangesAsync(ct);
        return Read(row);
    }

    public async Task<TenantOnboardingFlowDto> ActivateAsync(Guid id, CancellationToken ct)
    {
        var actor = await RequireSuperAsync();
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var row = await db.Set<TenantOnboardingFlow>().SingleAsync(x => x.Id == id, ct);
        if (row.Status != "Draft") return Read(row);
        var i = Read(row);
        i.ValidateActivation();
        var identity = i.IdentityNumber.Trim().ToUpperInvariant();
        if (await db.Users.AnyAsync(x => x.Username == identity, ct) || await db.Idcards.AnyAsync(x => x.IdcardNumber == identity, ct) || await db.Passports.AnyAsync(x => x.PassportNumber == identity, ct))
            throw new InvalidOperationException("This identity is already registered. Resolve the existing identity before provisioning a first administrator.");
        if (await db.Organisations.AnyAsync(x => x.RegistrationNumber == i.Organisation.RegistrationNumber.Trim(), ct))
            throw new InvalidOperationException("An organisation with this registration number already exists.");
        if (!await db.OrganisationTypes.AnyAsync(x => x.OrganisationTypeId == i.Organisation.TypeId, ct) ||
            !await db.Countries.AnyAsync(x => x.CountryId == i.Organisation.CountryId, ct) ||
            !await db.Countries.AnyAsync(x => x.CountryId == i.NationalityId, ct) ||
            !await db.OrganisationStructureTypes.AnyAsync(x => x.OrganisationStructureTypeId == i.DepartmentTypeId, ct) ||
            !await db.JobTypes.AnyAsync(x => x.JobTypeId == i.JobTypeId, ct))
            throw new InvalidOperationException("Select valid organisation, nationality, department and employment types.");
        var permissionIds = i.OrganisationPermissionIds.Distinct().ToArray();
        var permissions = await db.Roles.Where(x => permissionIds.Contains(x.RoleID)).ToListAsync(ct);
        if (permissions.Count != permissionIds.Length || permissions.Any(x => x.RoleKey == "Super.Admin.Manage" || x.RoleKey == "Developer" || x.RoleKey == "UserOrganisations.Roles.Edit"))
            throw new InvalidOperationException("Tenant permissions cannot include platform authority or organisation permission-ceiling management.");
        var adminIds = i.AdministratorPermissionIds.Distinct().ToArray();
        if (!permissions.Any(x => adminIds.Contains(x.RoleID) && x.RoleKey == "Admin"))
            throw new InvalidOperationException("The first administrator requires the organisation Admin permission.");
        var sourcePosition = i.PositionId > 0 ? await db.Positions.SingleOrDefaultAsync(x => x.PositionId == i.PositionId && x.IsActive == true && x.IsGlobal && x.PositionMatrixId == null, ct)
            ?? throw new InvalidOperationException("Select an active global position catalogue entry for the first administrator.") : null;
        var audit = await logs.CreateAsync(db, SharedConfig.OperationLogActionTypes.BUSINESS_ENTITY_CREATE, $"Tenant Onboarding {id}: organisation, department, first administrator, employment, Official Hours and permission grants. Identity verification pending OpenID sign-in.");
        var logId = audit.OperationLogId;
        var orgType = await db.BusinessEntityTypes.Where(x => x.TypeName == "Organisation").Select(x => x.BusinessEntityTypeId).SingleAsync(ct);
        var personType = await db.BusinessEntityTypes.Where(x => x.TypeName == "Individual").Select(x => x.BusinessEntityTypeId).SingleAsync(ct);
        var orgEntity = new BusinessEntity { BusinessEntityTypeId = orgType, BusinessEntityStateId = 2, OperationLogId = logId };
        var personEntity = new BusinessEntity { BusinessEntityTypeId = personType, BusinessEntityStateId = 2, OperationLogId = logId };
        db.AddRange(orgEntity, personEntity);
        await db.SaveChangesAsync(ct);
        var org = new Organisation { BusinessEntityID = orgEntity.BusinessEntityID, OrganisationName = i.Organisation.Name.Trim(), OrganisationNameDhivehi = i.Organisation.DhivehiName, RegistrationNumber = i.Organisation.RegistrationNumber.Trim(), RegistrationDate = i.Organisation.RegistrationDate, OrganisationTypeId = i.Organisation.TypeId, CountryId = i.Organisation.CountryId };
        var person = new Individual { BusinessEntityId = personEntity.BusinessEntityID, FirstNameEnglish = i.FirstName.Trim(), MiddleNameEnglish = i.MiddleName?.Trim(), LastNameEnglish = i.LastName.Trim(), IsForeigner = i.IsForeigner, DateOfBirth = i.DateOfBirth, GenderTypeId = i.GenderTypeId, CountryId = i.NationalityId };
        db.AddRange(org, person);
        await db.SaveChangesAsync(ct);
        if (i.IsForeigner) db.Passports.Add(new() { BusinessEntityId = person.BusinessEntityId, PassportNumber = identity, CountryId = i.NationalityId, PassportStateId = 1, OperationLogId = logId });
        else db.Idcards.Add(new() { BusinessEntityId = person.BusinessEntityId, IdcardNumber = identity, IdcardStateId = 1, OperationLogId = logId });
        var department = new OrganisationStructure { OrganisationBusinessEntityID = org.BusinessEntityID, Name = i.DepartmentName.Trim(), OrganisationStructureTypeId = i.DepartmentTypeId, OrganisationStructureStateId = 3, OperationLogId = logId };
        var userOrg = new UserOrganisation { BusinessEntityID = org.BusinessEntityID, OperationLogId = logId };
        db.AddRange(department, userOrg);
        await db.SaveChangesAsync(ct);
        db.Staffs.Add(new() { IndividualId = person.BusinessEntityId, EmployeeNumber = i.EmployeeNumber.Trim(), OperationLogId = logId });
        var user = new User { BusinessEntityID = person.BusinessEntityId, Username = identity, FullName = string.Join(" ", new[] { i.FirstName, i.MiddleName, i.LastName }.Where(x => !string.IsNullOrWhiteSpace(x))), Email = i.Email.Trim(), Mobile = i.Mobile.Trim(), IsActive = true, IsApproved = true, LocalUserStateId = 1, SsouserStateId = 1, SsouserKey = Guid.Empty, UserKey = Guid.NewGuid(), ApplicationName = "HRM", UserOrganisationId = userOrg.UserOrganisationID, AdminPortalAccessEnabled = true, AdminPortalAccessOrganisationId = userOrg.UserOrganisationID, CreationDate = DateTime.UtcNow, CreatedByUserId = actor, OperationLogId = logId };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        var job = new Job { IndividualID = person.BusinessEntityId, OrganisationID = org.BusinessEntityID, OrganisationStructureId = department.OrganisationStructureId, JobTypeId = i.JobTypeId, JobStateId = 4, JoinedDate = i.JoinedDate.Date, BasicSalary = i.BasicSalary, OperationLogId = logId };
        db.Jobs.Add(job);
        var group = new UserGroup { UserOrganisationId = userOrg.UserOrganisationID, GroupName = "Organisation Administrator", OperationLogId = logId };
        db.UserGroups.Add(group);
        foreach (var roleId in permissionIds) db.UserOrganisationRoles.Add(new() { UserOrganisationID = userOrg.UserOrganisationID, RoleID = roleId, IsActive = true, OperationLogId = logId });
        await db.SaveChangesAsync(ct);
        db.UserAssignedUserGroups.Add(new() { UserId = user.UserId, UserGroupId = group.UserGroupId, OperationLogId = logId });
        foreach (var roleId in adminIds) db.UserGroupRoles.Add(new() { UserGroupId = group.UserGroupId, RoleId = roleId, IsActive = true, OperationLogId = logId });
        if (sourcePosition is null)
        {
            var customFramework = await db.PositionFrameworks.SingleAsync(x => x.Code == "CUSTOM" && x.IsActive, ct);
            sourcePosition = new Position { Name = i.PositionName.Trim(), OrganisationId = org.BusinessEntityID, PositionFrameworkId = customFramework.FrameworkId, IsActive = true, IsGlobal = false, OperationLogId = logId };
            db.Positions.Add(sourcePosition);
            await db.SaveChangesAsync(ct);
        }
        var position = new Position { Name = sourcePosition.Name, OrganisationId = org.BusinessEntityID, IsActive = true, IsGlobal = false, IsSalaryGivenBasedOnPostion = true, PositionFrameworkId = sourcePosition.PositionFrameworkId, PositionClassificationId = sourcePosition.PositionClassificationId, PositionRankId = sourcePosition.PositionRankId, OperationLogId = logId };
        var matrix = new PositionMatrix { OrganisationId = org.BusinessEntityID, SourcePositionId = sourcePosition.PositionId, ApprovedSlots = 1, EffectiveFrom = i.JoinedDate.Date, IsActive = true, OperationLogId = logId };
        db.PositionMatrices.Add(matrix);
        await db.SaveChangesAsync(ct);
        position.PositionMatrixId = matrix.PositionMatrixId;
        db.Positions.Add(position);
        await db.SaveChangesAsync(ct);
        db.PositionBasicSalaries.Add(new() { PositionId = position.PositionId, Amount = (double)i.BasicSalary, EffectiveDate = DateOnly.FromDateTime(i.JoinedDate), IsValid = true, OperationLogId = logId });
        db.JobPositions.Add(new() { JobId = job.JobId, PositionId = position.PositionId, FromDate = i.JoinedDate.Date, JobPositionStateId = 4, OperationLogId = logId });
        var templateType = await db.WorkTemplateTypes.Where(x => x.IsActive && (x.Code == "OFFICIAL" || x.Name == "Official Hours")).FirstOrDefaultAsync(ct);
        if (templateType is null) { templateType = new() { Code = "OFFICIAL", Name = "Official Hours", IsActive = true }; db.Add(templateType); }
        var segmentType = await db.WorkSegmentTypes.Where(x => x.IsActive && x.Code == "WORK").FirstOrDefaultAsync(ct);
        if (segmentType is null) { segmentType = new() { Code = "WORK", Name = "Work", IsActive = true }; db.Add(segmentType); }
        await db.SaveChangesAsync(ct);
        var template = await db.WorkTemplates.FirstOrDefaultAsync(x => x.IsGlobal && x.IsActive && x.Code == "OFFICIAL-0800-1400" && x.DefaultStartTime == new TimeOnly(8, 0) && x.DefaultEndTime == new TimeOnly(14, 0), ct);
        if (template is null)
        {
            template = new WorkTemplate { Name = "Official Hours", Code = "OFFICIAL-0800-1400", IsGlobal = true, WorkTemplateTypeId = templateType.WorkTemplateTypeId, DefaultStartTime = new(8, 0), DefaultEndTime = new(14, 0), IsActive = true, IsRepeatable = true, RequiresAttendance = true, RequiresCheckOut = true, OperationLogId = logId };
            template.WorkTemplateSegments.Add(new() { Name = "Official Hours", WorkSegmentTypeId = segmentType.WorkSegmentTypeId, DurationMinutes = 360, SequenceNumber = 1, IsActive = true, IsMandatory = true, IsPaid = true, RequiresAttendance = true, OperationLogId = logId });
            db.Add(template);
            await db.SaveChangesAsync(ct);
        }
        db.Set<ScopeScheduleAssignment>().Add(new() { OrganisationId = org.BusinessEntityID, WorkTemplateId = template.WorkTemplateId, EffectiveFrom = i.JoinedDate.Date, WorkingDaysMask = 31, OperationLogId = logId });
        var provider = await db.PlanningProviders.Where(x => x.Code == "WORK_PLANNING" && x.IsActive).FirstOrDefaultAsync(ct);
        if (provider is null)
        {
            provider = new PlanningProvider { OrganisationBusinessEntityID = org.BusinessEntityID, Code = "WORK_PLANNING", Name = "Work Planning", IsActive = true };
            db.PlanningProviders.Add(provider);
            await db.SaveChangesAsync(ct);
        }
        db.OrganisationWorkPlanningSettings.Add(new() { OrganisationBusinessEntityId = org.BusinessEntityID, PlanningProviderId = provider.PlanningProviderId, EffectiveFrom = i.JoinedDate.Date, IsActive = true, OperationLogId = logId });
        i.Organisation.Id = org.BusinessEntityID;
        i.AdministratorUserId = user.UserId;
        i.DepartmentId = department.OrganisationStructureId;
        i.JobId = job.JobId;
        row.OrganisationId = org.BusinessEntityID;
        row.AdministratorUserId = user.UserId;
        row.Status = "Provisioned";
        row.Version++;
        row.UpdatedAtUtc = DateTime.UtcNow;
        row.PayloadJson = JsonSerializer.Serialize(i);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Read(row);
    }
}
