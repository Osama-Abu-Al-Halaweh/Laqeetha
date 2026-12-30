using Laqeetha.Web.Business.DTOs;
using Laqeetha.Web.Business.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Laqeetha.Web.Controllers.Api;

// Lost Report endpoints. Thin controller: the rules are in LostReportService.
// Anti-forgery is checked for every POST, PUT and DELETE by the global filter (Program.cs).
[ApiController]
[Route("api/lost-reports")]
[Tags("Lost Reports")]
public class LostReportsController : ControllerBase
{
    private readonly ILostReportService _lostReportService;

    public LostReportsController(ILostReportService lostReportService)
    {
        _lostReportService = lostReportService;
    }

    // EP-05: POST /api/lost-reports -> 201 + Location. Students only (BR-03): an Officer gets 403.
    [HttpPost]
    [Authorize(Policy = Policies.StudentOnly)]
    [EndpointSummary("EP-05 Create a Lost Report (Student)")]
    [EndpointDescription("Creates a Lost Report with status `Open`. The owner is the logged-in Student." + ApiDocs.LostReportFields)]
    [ProducesResponseType<LostReportResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidFieldsOrToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    public async Task<IActionResult> Create(LostReportRequest request)
    {
        var report = await _lostReportService.CreateAsync(request);
        return Created($"/api/lost-reports/{report.Id}", report);
    }

    // EP-07: GET /api/lost-reports -> 200 { items } with every report and its owner, newest first. Officers only.
    [HttpGet]
    [Authorize(Policy = Policies.OfficerOnly)]
    [EndpointSummary("EP-07 List all Lost Reports (Security Officer)")]
    [EndpointDescription("Returns every report with its owner, newest first. Read only.")]
    [ProducesResponseType<ListResponse<LostReportResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _lostReportService.GetAllAsync());
    }

    // EP-06: GET /api/lost-reports/my -> 200 { items } with the caller's reports, newest first. Students only.
    [HttpGet("my")]
    [Authorize(Policy = Policies.StudentOnly)]
    [EndpointSummary("EP-06 List my Lost Reports (Student)")]
    [EndpointDescription("Returns the caller's own reports, newest first.")]
    [ProducesResponseType<ListResponse<LostReportResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    public async Task<IActionResult> GetMine()
    {
        return Ok(await _lostReportService.GetMyReportsAsync());
    }

    // EP-08: GET /api/lost-reports/{id} -> 200. Owner Student or any Officer (Officers also get "owner").
    // Another Student -> 403, missing -> 404 (checked in the service).
    [HttpGet("{id:int}")]
    [Authorize(Policy = Policies.Authenticated)]
    [EndpointSummary("EP-08 Get a Lost Report (owner Student or Security Officer)")]
    [EndpointDescription("Returns one report. A Security Officer also gets `owner`.")]
    [ProducesResponseType<LostReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = "`FORBIDDEN`: the report belongs to another Student.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the report does not exist.")]
    public async Task<IActionResult> GetById(int id)
    {
        return Ok(await _lostReportService.GetByIdAsync(id));
    }

    // EP-09: PUT /api/lost-reports/{id} -> 200 with the updated report. Owner Student only (an Officer gets 403).
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.StudentOnly)]
    [EndpointSummary("EP-09 Edit a Lost Report (owner Student)")]
    [EndpointDescription("Changes an `Open` report." + ApiDocs.LostReportFields)]
    [ProducesResponseType<LostReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidFieldsOrToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRoleOrNotOwner)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the report does not exist.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`REPORT_RESOLVED`: the report is Resolved and can no longer be changed.")]
    public async Task<IActionResult> Update(int id, LostReportRequest request)
    {
        return Ok(await _lostReportService.UpdateAsync(id, request));
    }

    // EP-10: DELETE /api/lost-reports/{id} -> 204 No Content while Open. Owner Student only.
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.StudentOnly)]
    [EndpointSummary("EP-10 Delete a Lost Report (owner Student)")]
    [EndpointDescription("Deletes an `Open` report.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRoleOrNotOwner)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the report does not exist.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`REPORT_RESOLVED`: the report is Resolved and can no longer be deleted.")]
    public async Task<IActionResult> Delete(int id)
    {
        await _lostReportService.DeleteAsync(id);
        return NoContent();
    }

    // EP-11: POST /api/lost-reports/{id}/resolve -> 200 with status "Resolved". Owner Student only. No body.
    [HttpPost("{id:int}/resolve")]
    [Authorize(Policy = Policies.StudentOnly)]
    [EndpointSummary("EP-11 Mark a Lost Report as Resolved (owner Student)")]
    [EndpointDescription("Changes the status from `Open` to `Resolved`. This is final. No body.")]
    [ProducesResponseType<LostReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRoleOrNotOwner)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the report does not exist.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`REPORT_RESOLVED`: the report is already Resolved.")]
    public async Task<IActionResult> Resolve(int id)
    {
        return Ok(await _lostReportService.ResolveAsync(id));
    }
}
