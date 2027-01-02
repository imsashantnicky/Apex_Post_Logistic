using ApexPost.Api.Contracts.V2;
using ApexPost.Api.Security;
using ApexPost.Application.Tracking;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApexPost.Api.Controllers;

/// <summary>
/// POST /api/intakes, the same as <see cref="V2.IntakesController"/>. It is a controller of its own because a request
/// without a version counts as v1, which has no intakes. Like the /api/shipments alias, it is not documented.
/// </summary>
[Authorize(Roles = ApiRoles.CourierOrAdmin)]
[ApiController]
[ApiVersionNeutral]
[ApiExplorerSettings(IgnoreApi = true)]
[Route(ApiRoutes.Intakes)]
[ProducesJson]
public sealed class IntakesAliasController(IIntakeService intakes) : ControllerBase
{
    /// <summary>Record an intake.</summary>
    /// <param name="request">The parcel, its condition, the optional location and the device.</param>
    /// <param name="cancellationToken">Cancelled when the client goes away.</param>
    [HttpPost]
    [Consumes(ApiRoutes.Json)]
    public async Task<ActionResult<IntakeResponse>> Create(
        CreateIntakeRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var intake = await intakes.RecordAsync(request.ToDetails(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, intake.ToResponse());
    }
}
