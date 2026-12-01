using HRM.DTOs.Leadership;
using Microsoft.AspNetCore.Mvc;

namespace HRM.Api.Controllers.V1;

public sealed partial class LeadershipAuthorityController
{
    [HttpPost("people")]
    public async Task<ActionResult<global::HRM.DTOs.ServiceResult>> SavePerson([FromBody] LeadershipRequest<LeadershipPersonInput> request, CancellationToken ct)
        => Ok(await administration.SaveLeadershipPersonAsync(request.Input, ct));

    [HttpPost("appointing-authorities")]
    public async Task<ActionResult<global::HRM.DTOs.ServiceResult>> SaveAppointingAuthority([FromBody] LeadershipRequest<LeadershipAppointingAuthorityInput> request, CancellationToken ct)
        => Ok(await administration.SaveAppointingAuthorityAsync(request.Input, ct));

    [HttpPost("responsibility-types")]
    public async Task<ActionResult<global::HRM.DTOs.ServiceResult>> SaveResponsibilityType([FromBody] LeadershipRequest<LeadershipResponsibilityTypeInput> request, CancellationToken ct)
        => Ok(await administration.SaveResponsibilityTypeAsync(request.Input, ct));
}
