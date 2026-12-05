using HRM.Application.Interfaces.MultiIndustry;
using HRM.Core.DTOs.MultiIndustry;
using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers.MultiIndustry;

[ApiController]
[Route("api/multi-industry")]
[Authorize]
public sealed class MultiIndustryController : ControllerBase
{
    private readonly IIndustryProfileService _profiles;
    private readonly ICompensationInputLedgerService _ledger;
    private readonly IExpatriateWorkforceService _expatriates;
    private readonly IHospitalityWorkforceService _hospitality;
    private readonly IAcademicWorkforceService _academic;
    private readonly INgoAndRetailWorkforceService _ngoRetail;
    private readonly IUserAccessService _userAccess;
    private readonly HRM.Api.Services.Persistence.EnterprisePlatformSqlStore _sqlStore;

    public MultiIndustryController(
        IIndustryProfileService profiles,
        ICompensationInputLedgerService ledger,
        IExpatriateWorkforceService expatriates,
        IHospitalityWorkforceService hospitality,
        IAcademicWorkforceService academic,
        INgoAndRetailWorkforceService ngoRetail,
        IUserAccessService userAccess,
        HRM.Api.Services.Persistence.EnterprisePlatformSqlStore sqlStore)
    {
        _profiles = profiles;
        _ledger = ledger;
        _expatriates = expatriates;
        _hospitality = hospitality;
        _academic = academic;
        _ngoRetail = ngoRetail;
        _userAccess = userAccess;
        _sqlStore = sqlStore;
    }

    private async Task<(int OrgId, bool IsAdmin)> RequireOrgAsync()
    {
        var actor = await _userAccess.RequireContextAsync();
        var orgId = actor.Organisation?.OrganisationBusinessEntityId ?? actor.BusinessEntityId;
        var isAdmin = actor.IsSuperAdministrator || await _userAccess.HasPermissionAsync("Admin");
        return (orgId, isAdmin);
    }

    [HttpGet("profiles/catalog")]
    public ActionResult<IReadOnlyList<IndustryProfileDescriptor>> GetCatalog() => Ok(_profiles.GetCatalog());

    [HttpGet("profiles/current")]
    public async Task<ActionResult<OrganisationIndustryProfileDto>> GetCurrentProfile()
    {
        var (orgId, _) = await RequireOrgAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_profiles.GetOrganisationProfile(orgId));
    }

    [HttpPut("profiles/current")]
    public async Task<ActionResult<OrganisationIndustryProfileDto>> AssignProfile([FromBody] OrganisationIndustryProfileDto dto, CancellationToken ct)
    {
        var (orgId, isAdmin) = await RequireOrgAsync();
        if (orgId <= 0 || !isAdmin) return Forbid();
        var saved = _profiles.AssignProfile(orgId, dto);
        await _sqlStore.TryPersistOrganisationIndustryProfileAsync(saved, ct);
        return Ok(saved);
    }

    [HttpGet("payroll-inputs")]
    public async Task<ActionResult<IReadOnlyList<ApprovedPayrollInputDto>>> ListPayrollInputs([FromQuery] bool unconsumedOnly = false)
    {
        var (orgId, _) = await RequireOrgAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_ledger.ListInputs(orgId, unconsumedOnly));
    }

    [HttpGet("expatriates/expiring")]
    public async Task<ActionResult<IReadOnlyList<ExpatriateRecordDto>>> GetExpiringPermits([FromQuery] int withinDays = 60)
    {
        var (orgId, _) = await RequireOrgAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_expatriates.GetExpiringPermits(orgId, withinDays));
    }

    [HttpGet("hospitality/service-charges")]
    public async Task<ActionResult<IReadOnlyList<ServiceChargePeriodDto>>> ListServiceCharges()
    {
        var (orgId, _) = await RequireOrgAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_hospitality.ListServiceChargePeriods(orgId));
    }

    [HttpGet("hospitality/rooms")]
    public async Task<ActionResult<IReadOnlyList<AccommodationRoomDto>>> ListRooms()
    {
        var (orgId, _) = await RequireOrgAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_hospitality.ListRooms(orgId));
    }

    [HttpPost("field-attendance/ingest")]
    public async Task<ActionResult<FieldAttendanceEventDto>> IngestFieldAttendance([FromBody] FieldAttendanceEventDto evt, CancellationToken ct)
    {
        var (orgId, _) = await RequireOrgAsync();
        if (orgId <= 0) return Forbid();
        var saved = _hospitality.IngestFieldAttendance(orgId, evt);
        if (!saved.IsDuplicateIgnored)
            await _sqlStore.TryPersistFieldAttendanceEventAsync(saved, ct);
        return Ok(saved);
    }

    [HttpGet("academic/workloads")]
    public async Task<ActionResult<IReadOnlyList<AcademicWorkloadAssignmentDto>>> ListAcademicWorkloads()
    {
        var (orgId, _) = await RequireOrgAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_academic.ListWorkloads(orgId));
    }

    [HttpGet("ngo/volunteers")]
    public async Task<ActionResult<IReadOnlyList<VolunteerRecordDto>>> ListVolunteers()
    {
        var (orgId, _) = await RequireOrgAsync();
        if (orgId <= 0) return Forbid();
        return Ok(_ngoRetail.ListVolunteers(orgId));
    }
}
