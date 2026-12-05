using HRM.Api.Infrastructure;
using HRM.DTOs.Organisation;
using HRM.Models;
using HRM.Services;
using HRM.Services.Interfaces;
using HRM.OrganisationProvisioning.Contracts;
using HRM.OrganisationProvisioning.Contracts.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRM.Api.Controllers.V1;

[Route("api/v1/tenant-onboarding")]
public sealed class TenantOnboardingFlowController(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IOperationLogService logs, IOrganisationProvisioningService packs, HRM.OrganisationProvisioning.Provisioning.ProvisioningDataStore packStore, HRM.Application.Interfaces.MultiIndustry.IIndustryProfileService profiles, HRM.Api.Services.Persistence.EnterprisePlatformSqlStore sqlStore) : HrmApiController
{
    private TenantOnboardingFlowService Service => new(factory, access, logs);

    [HttpGet("options")]
    public async Task<IActionResult> Options([FromServices] HRM.Services.Contracts.OrganisationSettingsServiceContracts.IOperations organisations, CancellationToken ct)
    {
        await Service.ListAsync(ct);
        await using var db = await factory.CreateDbContextAsync(ct);
        await PermissionSettingsService.EnsureCanonicalSiteMapCatalogAsync(db);
        return Ok(new TenantOnboardingOptionsDto {
            OrganisationOptions = await organisations.LoadAsync(),
            Permissions = await db.Roles.Where(x => x.RoleKey != "Super.Admin.Manage" && x.RoleKey != "Developer" && x.RoleKey != "UserOrganisations.Roles.Edit").OrderBy(x => x.Name).Select(x => new HRM.DTOs.Roles.PermissionDefinitionDto { Id = x.RoleID, Key = x.RoleKey, Name = x.Name }).ToListAsync(ct),
            Positions = await db.Positions.Where(x => x.IsGlobal && x.IsActive == true && x.PositionMatrixId == null).OrderBy(x => x.Name).Select(x => new OrganisationSettingsOption(x.PositionId, x.Name)).ToListAsync(ct)
        });
    }

    [HttpGet("my-setup")]
    public async Task<IActionResult> Setup(CancellationToken ct)
    {
        var actor = await access.RequireContextAsync();
        await using var db = await factory.CreateDbContextAsync(ct);
        var row = await db.Set<TenantOnboardingFlow>().SingleOrDefaultAsync(x => x.AdministratorUserId == actor.UserId, ct);
        if (row is null) return Ok(new TenantSetupStatusDto(false, null, []));
        var identity = User.FindFirst("idnumber")?.Value;
        var account = await db.Users.SingleAsync(x => x.UserId == actor.UserId, ct);
        if (!string.Equals(identity?.Trim(), account.Username, StringComparison.OrdinalIgnoreCase)) return Forbid();
        if (row.IdentityVerifiedAtUtc is null)
        {
            row.IdentityVerifiedAtUtc = DateTime.UtcNow;
            row.Version++;
            await db.SaveChangesAsync(ct);
        }
        return Ok(new TenantSetupStatusDto(row.SetupCompletedAtUtc is null, row.Id, System.Text.Json.JsonSerializer.Deserialize<string[]>(row.SetupProgressJson) ?? []));
    }

    [HttpPost("my-setup/{step}")]
    public async Task<IActionResult> ReviewStep(string step, CancellationToken ct)
    {
        string[] steps = ["shifts", "calendar", "departments", "staff", "groups", "permissions", "portal-access"];
        var actor = await access.RequireContextAsync();
        await using var db = await factory.CreateDbContextAsync(ct);
        var row = await db.Set<TenantOnboardingFlow>().SingleAsync(x => x.AdministratorUserId == actor.UserId, ct);
        if (row.OrganisationId != await access.GetCurrentOrganisationIdAsync() || row.IdentityVerifiedAtUtc is null || !await access.HasPermissionAsync("Admin")) return Forbid();
        if (!await db.Users.AnyAsync(x => x.UserId == actor.UserId && x.IsActive && x.LocalUserStateId == 1 && x.AdminPortalAccessEnabled && x.AdminPortalAccessOrganisationId == x.UserOrganisationId, ct)) return Forbid();
        var reviewed = (System.Text.Json.JsonSerializer.Deserialize<string[]>(row.SetupProgressJson) ?? []).ToHashSet();
        if (step == "complete")
        {
            if (steps.Any(x => !reviewed.Contains(x))) return BadRequest(new { title = "Review every organisation setup step before completing setup." });
            var today = DateTime.UtcNow.AddHours(5).Date;
            if (!await db.BusinessEntityCalendars.AnyAsync(x => x.BusinessEntityId == row.OrganisationId && x.IsLinked && x.StartDate <= today && (x.EndDate == null || x.EndDate >= today), ct))
                return BadRequest(new { title = "Assign an effective organisation calendar before completing setup." });
            if (!await db.Set<ScopeScheduleAssignment>().AnyAsync(x => x.OrganisationId == row.OrganisationId && x.IsActive && x.EffectiveFrom <= today && (x.EffectiveTo == null || x.EffectiveTo >= today), ct))
                return BadRequest(new { title = "Assign an effective organisation shift before completing setup." });
            row.SetupCompletedAtUtc = DateTime.UtcNow;
        }
        else
        {
            if (!steps.Contains(step)) return BadRequest();
            reviewed.Add(step);
        }
        row.SetupProgressJson = System.Text.Json.JsonSerializer.Serialize(reviewed);
        row.Version++;
        await logs.CreateAsync(db, HRM.Components.Shared.SharedConfig.OperationLogActionTypes.REQUESTS_UPDATE, $"Tenant setup {row.Id}: {step} reviewed by administrator {actor.UserId} for organisation {row.OrganisationId}.");
        await db.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await Service.ListAsync(ct));

    [HttpPut]
    public async Task<IActionResult> Save(TenantOnboardingFlowDto input, CancellationToken ct) => Ok(await Service.SaveAsync(input, ct));

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        var draft = (await Service.ListAsync(ct)).Single(x => x.Id == id);
        if (!packs.ListIndustries().Any(x => x.Code == draft.IndustryCode && x.IsActive))
            return BadRequest(new { title = "Select an active primary industry." });
        var published = packs.ListSolutionPacks().Where(x => x.Status == TemplateLifecycleStatus.Published).Select(x => x.PackCode).ToHashSet();
        if (draft.PackCodes.Any(x => !published.Contains(x))) return BadRequest(new { title = "Select published solution packs." });
        var result = await Service.ActivateAsync(id, ct);
        var profileCode = result.IndustryCode switch
        {
            "LOCAL_GOV" or "CITY_COUNCIL" or "ISLAND_COUNCIL" => "LOCAL_COUNCIL",
            "MINISTRY" => "GOVERNMENT",
            "GOV_AUTHORITY" => "INDEPENDENT_AUTHORITY",
            "PRIVATE_CO" => "CORPORATE",
            _ => result.IndustryCode
        };
        if (!profiles.GetCatalog().Any(x => x.ProfileCode == profileCode)) profileCode = "CUSTOM";
        var profile = profiles.AssignProfile(result.Organisation.Id, new HRM.Core.DTOs.MultiIndustry.OrganisationIndustryProfileDto {
            PrimaryProfileCode = profileCode, OperationalActivity = result.IndustryCode,
            OwnershipType = "Unspecified", LegalEntityType = "Organisation"
        });
        await sqlStore.TryPersistOrganisationIndustryProfileAsync(profile, ct);
        await TenantOnboardingPackSnapshots.RestoreAsync(factory, packStore, result.Organisation.Id, ct);
        if (result.PackCodes.Count > 0)
        {
            var actor = await access.RequireContextAsync();
            var key = "tenant-onboarding:" + id.ToString("N");
            var previous = packs.ListProvisioningJobs(result.Organisation.Id).FirstOrDefault(x => x.IdempotencyKey == key);
            var job = previous is { FailedItems: > 0 }
                ? await packs.RetryFailedItemsAsync(actor.UserId, result.Organisation.Id, previous.JobId, ct)
                : await packs.ExecuteProvisioningAsync(new ProvisioningContext { OrganisationId = result.Organisation.Id, ActorUserId = actor.UserId, PackCodes = result.PackCodes, IdempotencyKey = key }, ct);
            await TenantOnboardingPackSnapshots.SaveAsync(factory, packStore, result.Organisation.Id, ct);
            if (job.FailedItems > 0) return Conflict(new { title = "Tenant records were created. Pack provisioning requires retry; retry activation to resume without recreating the tenant." });
        }
        await using (var db = await factory.CreateDbContextAsync(ct))
        {
            var row = await db.Set<TenantOnboardingFlow>().SingleAsync(x => x.Id == id, ct);
            if (row.Status != "Activated")
            {
                row.Status = "Activated";
                row.Version++;
                row.UpdatedAtUtc = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
            }
            result.Status = row.Status;
            result.Version = row.Version;
        }
        return Ok(result);
    }
}
