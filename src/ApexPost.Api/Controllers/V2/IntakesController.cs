using ApexPost.Api.Contracts.V2;
using ApexPost.Api.Security;
using ApexPost.Application.Tracking;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApexPost.Api.Controllers.V2;

/// <summary>The parcels received at a branch counter. New in v2; v1 has no intakes.</summary>
[Authorize(Roles = ApiRoles.CourierOrAdmin)]
[ApiController]
[ApiVersion(ApiRoutes.Version2)]
[Route(ApiRoutes.VersionedIntakes)]
[Tags(ApiRoutes.IntakesTag)]
[ProducesJson]
public sealed class IntakesController(IIntakeService intakes) : ControllerBase
{
    /// <summary>Record an intake</summary>
    /// <param name="cancellationToken">Cancelled when the client goes away.</param>
    /// <param name="request">The parcel, its condition, the optional location and the device.</param>
    /// <response code="201">The stored intake.</response>
    /// <response code="400">A field is missing or invalid, or the shipment does not exist.</response>
    /// <response code="415">The body is not application/json.</response>
    /// <response code="422">The Idempotency-Key was already used for another method or path.</response>
    /// <response code="401">No valid bearer token: missing, expired or not signed with the API's key.</response>
    /// <response code="403">The token has neither the Courier nor the Admin role.</response>
    /// <response code="500">An unexpected server error.</response>
    [HttpPost(Name = ApiRoutes.CreateIntake)]
    [EndpointSummary("Record an intake")]
    [EndpointDescription(
        "Stores one parcel received at a branch counter. The photo is not uploaded; it stays on the device. The " +
        "same request is also accepted on /api/intakes." + ApiRoutes.IdempotencyNote)]
    [Consumes(ApiRoutes.Json)]
    [ProducesResponseType<IntakeResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ApiRoutes.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType, ApiRoutes.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, ApiRoutes.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ApiRoutes.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ApiRoutes.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, ApiRoutes.ProblemJson)]
    public async Task<ActionResult<IntakeResponse>> Create(
        CreateIntakeRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var intake = await intakes.RecordAsync(request.ToDetails(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, intake.ToResponse());
    }
}
