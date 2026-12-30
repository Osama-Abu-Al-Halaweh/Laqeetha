using Laqeetha.Web.Business.DTOs;
using Laqeetha.Web.Business.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Laqeetha.Web.Controllers.Api;

// Claim endpoints. Thin controller: the rules are in ClaimService.
// Anti-forgery is checked for every POST, PUT and DELETE by the global filter (Program.cs).
[ApiController]
[Route("api/claims")]
[Tags("Claims")]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claimService;

    public ClaimsController(IClaimService claimService)
    {
        _claimService = claimService;
    }

    // EP-17: POST /api/claims { foundItemId, proofDetails } -> 201 + Location, claimStatus "Pending".
    // Students only: an Officer gets 403. 404, 400, 409 ITEM_NOT_AVAILABLE / CLAIM_ALREADY_PENDING are checked in the service.
    [HttpPost]
    [Authorize(Policy = Policies.StudentOnly)]
    [EndpointSummary("EP-17 Submit a Claim (Student)")]
    [EndpointDescription("Claims an `Available` Found Item. The new claim is `Pending`. `proofDetails` is required, at most 2000 characters: details that prove the ownership.")]
    [ProducesResponseType<ClaimResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidFieldsOrToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the Found Item does not exist.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`ITEM_NOT_AVAILABLE`: the item is Reserved or Returned. `CLAIM_ALREADY_PENDING`: the Student already has a Pending claim on this item.")]
    public async Task<IActionResult> Submit(ClaimRequest request)
    {
        var claim = await _claimService.SubmitAsync(request);
        return Created($"/api/claims/{claim.Id}", claim);
    }

    // EP-19: GET /api/claims?status= -> 200 { items } with every claim and its claimant, newest first. Officers only.
    // status is optional; an unknown status -> 400 (checked in the service).
    [HttpGet]
    [Authorize(Policy = Policies.OfficerOnly)]
    [EndpointSummary("EP-19 List all Claims (Security Officer)")]
    [EndpointDescription("Returns every claim with its claimant, newest first. `status` is optional: `Pending`, `Approved`, `Rejected` or `Closed`.")]
    [ProducesResponseType<ListResponse<ClaimResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = "`VALIDATION_FAILED`: the status is not one of the four values.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    public async Task<IActionResult> GetAll([FromQuery] string? status)
    {
        return Ok(await _claimService.GetAllAsync(status));
    }

    // EP-18: GET /api/claims/my -> 200 { items } with the caller's claims, newest first. Students only.
    [HttpGet("my")]
    [Authorize(Policy = Policies.StudentOnly)]
    [EndpointSummary("EP-18 List my Claims (Student)")]
    [EndpointDescription("Returns the caller's own claims, newest first.")]
    [ProducesResponseType<ListResponse<ClaimResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    public async Task<IActionResult> GetMine()
    {
        return Ok(await _claimService.GetMyClaimsAsync());
    }

    // EP-20: GET /api/claims/{id} -> 200. Owner Student or any Officer (Officers also get claimant and reviewedAt).
    // Another Student -> 403 (no claim data), missing -> 404 (checked in the service).
    [HttpGet("{id:int}")]
    [Authorize(Policy = Policies.Authenticated)]
    [EndpointSummary("EP-20 Get a Claim (owner Student or Security Officer)")]
    [EndpointDescription("Returns one claim. A Security Officer also gets `claimant` and `reviewedAt`.")]
    [ProducesResponseType<ClaimResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = "`FORBIDDEN`: the claim belongs to another Student.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the claim does not exist.")]
    public async Task<IActionResult> GetById(int id)
    {
        return Ok(await _claimService.GetByIdAsync(id));
    }

    // EP-21: POST /api/claims/{id}/approve (no body) -> 200 with the claim (Officer view): claimStatus "Approved",
    // itemStatus "Reserved". Officers only: a Student gets 403. 404 and 409 CLAIM_NOT_PENDING / ITEM_NOT_AVAILABLE
    // are checked in the service. The reviewer is the caller from the cookie.
    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = Policies.OfficerOnly)]
    [EndpointSummary("EP-21 Approve a Claim (Security Officer)")]
    [EndpointDescription("Approves a `Pending` claim. The item becomes `Reserved`, the other Pending claims on it become `Closed`, and the Students get notifications. No body.")]
    [ProducesResponseType<ClaimResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the claim does not exist.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`CLAIM_NOT_PENDING`: the claim was already decided. `ITEM_NOT_AVAILABLE`: the item is not Available any more.")]
    public async Task<IActionResult> Approve(int id)
    {
        return Ok(await _claimService.ApproveAsync(id));
    }

    // EP-22: POST /api/claims/{id}/reject (no body) -> 200 with the claim (Officer view), claimStatus "Rejected".
    // Officers only: a Student gets 403. 404 and 409 CLAIM_NOT_PENDING are checked in the service.
    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = Policies.OfficerOnly)]
    [EndpointSummary("EP-22 Reject a Claim (Security Officer)")]
    [EndpointDescription("Rejects a `Pending` claim and notifies the Student. The item stays `Available`. No body.")]
    [ProducesResponseType<ClaimResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the claim does not exist.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`CLAIM_NOT_PENDING`: the claim was already decided.")]
    public async Task<IActionResult> Reject(int id)
    {
        return Ok(await _claimService.RejectAsync(id));
    }
}
