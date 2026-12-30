using Laqeetha.Web.Business.DTOs;
using Laqeetha.Web.Business.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Laqeetha.Web.Controllers.Api;

// Found Item endpoints. Thin controller: the rules are in FoundItemService.
// Anti-forgery is checked for every POST, PUT and DELETE by the global filter (Program.cs).
[ApiController]
[Route("api/found-items")]
[Tags("Found Items")]
public class FoundItemsController : ControllerBase
{
    private readonly IFoundItemService _foundItemService;

    public FoundItemsController(IFoundItemService foundItemService)
    {
        _foundItemService = foundItemService;
    }

    // EP-12: POST /api/found-items -> 201 + Location, status "Available". Officers only: a Student gets 403.
    [HttpPost]
    [Authorize(Policy = Policies.OfficerOnly)]
    [EndpointSummary("EP-12 Register a Found Item (Security Officer)")]
    [EndpointDescription("Creates a Found Item with status `Available`." + ApiDocs.FoundItemFields)]
    [ProducesResponseType<FoundItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidFieldsOrToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    public async Task<IActionResult> Create(FoundItemRequest request)
    {
        var item = await _foundItemService.CreateAsync(request);
        return Created($"/api/found-items/{item.Id}", item);
    }

    // EP-13: GET /api/found-items?keyword=&location=&dateFrom=&dateTo= -> 200 { items }, newest Date Found first.
    // Students get Available items only (Student view); Officers get every status (Officer view).
    [HttpGet]
    [Authorize(Policy = Policies.Authenticated)]
    [EndpointSummary("EP-13 Search Found Items (Student or Security Officer)")]
    [EndpointDescription("Searches the Found Items, newest date first. All filters are optional and work together. `keyword` (name or description) and `location` mean \"contains\", without case. `dateFrom` and `dateTo` are inclusive, `YYYY-MM-DD`. A Student gets only `Available` items. A Security Officer gets every status and `createdAt`.")]
    [ProducesResponseType<ListResponse<FoundItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = "`VALIDATION_FAILED`: a date is not valid, or `dateTo` is before `dateFrom`.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    public async Task<IActionResult> Search([FromQuery] FoundItemSearchRequest request)
    {
        return Ok(await _foundItemService.SearchAsync(request));
    }

    // EP-14: GET /api/found-items/{id} -> 200. Missing, or not Available for a Student -> 404 (checked in the service).
    [HttpGet("{id:int}")]
    [Authorize(Policy = Policies.Authenticated)]
    [EndpointSummary("EP-14 Get a Found Item (Student or Security Officer)")]
    [EndpointDescription("Returns one Found Item. A Security Officer also gets `createdAt`.")]
    [ProducesResponseType<FoundItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the item does not exist, or a Student asks for an item that is not `Available`.")]
    public async Task<IActionResult> GetById(int id)
    {
        return Ok(await _foundItemService.GetByIdAsync(id));
    }

    // EP-15: PUT /api/found-items/{id} -> 200 with the updated item. Officers only.
    // 404 missing, 400 invalid, 409 ITEM_NOT_AVAILABLE when Reserved or Returned (checked in the service).
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.OfficerOnly)]
    [EndpointSummary("EP-15 Edit a Found Item (Security Officer)")]
    [EndpointDescription("Changes an `Available` item." + ApiDocs.FoundItemFields)]
    [ProducesResponseType<FoundItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidFieldsOrToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the item does not exist.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`ITEM_NOT_AVAILABLE`: the item is Reserved or Returned.")]
    public async Task<IActionResult> Update(int id, FoundItemRequest request)
    {
        return Ok(await _foundItemService.UpdateAsync(id, request));
    }

    // EP-16: DELETE /api/found-items/{id} -> 204 No Content. Officers only.
    // Only an Available item with no claims; otherwise 409 ITEM_NOT_AVAILABLE or ITEM_HAS_CLAIMS (checked in the service).
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.OfficerOnly)]
    [EndpointSummary("EP-16 Delete a Found Item (Security Officer)")]
    [EndpointDescription("Deletes an `Available` item that has no claims.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the item does not exist.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`ITEM_NOT_AVAILABLE`: the item is Reserved or Returned. `ITEM_HAS_CLAIMS`: the item has at least one claim.")]
    public async Task<IActionResult> Delete(int id)
    {
        await _foundItemService.DeleteAsync(id);
        return NoContent();
    }
}
