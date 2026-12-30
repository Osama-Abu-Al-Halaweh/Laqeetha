using Laqeetha.Web.Business.DTOs;
using Laqeetha.Web.Business.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Laqeetha.Web.Controllers.Api;

// Handover endpoint (FR-22). Thin controller: the rules are in HandoverService.
// Anti-forgery is checked for every POST by the global filter (Program.cs).
[ApiController]
[Route("api/handovers")]
[Tags("Handovers")]
public class HandoversController : ControllerBase
{
    private readonly IHandoverService _handoverService;

    public HandoversController(IHandoverService handoverService)
    {
        _handoverService = handoverService;
    }

    // EP-26: POST /api/handovers { claimId, identityConfirmed } -> 201 + Location with { id, claimId, officerId, handoverAt }.
    // Officers only: a Student gets 403. 404, 400 HANDOVER_NOT_CONFIRMED, 409 CLAIM_NOT_APPROVED / ITEM_NOT_RESERVED
    // are checked in the service.
    [HttpPost]
    [Authorize(Policy = Policies.OfficerOnly)]
    [EndpointSummary("EP-26 Record a Handover (Security Officer)")]
    [EndpointDescription("Records that the item was given to the claimant of an `Approved` claim. The item becomes `Returned`. `identityConfirmed` must be `true`: the officer checked the identity of the recipient. It is not stored.")]
    [ProducesResponseType<HandoverResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = "`HANDOVER_NOT_CONFIRMED`: `identityConfirmed` is not `true`. " + ApiDocs.InvalidFieldsOrToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the claim does not exist.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`CLAIM_NOT_APPROVED`: the claim is not Approved. `ITEM_NOT_RESERVED`: the item is not Reserved (for example, it was already returned).")]
    public async Task<IActionResult> Record(HandoverRequest request)
    {
        var handover = await _handoverService.RecordAsync(request);
        return Created($"/api/handovers/{handover.Id}", handover);
    }
}
