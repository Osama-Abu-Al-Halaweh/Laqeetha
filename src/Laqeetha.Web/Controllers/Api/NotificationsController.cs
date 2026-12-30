using Laqeetha.Web.Business.DTOs;
using Laqeetha.Web.Business.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Laqeetha.Web.Controllers.Api;

// Notification endpoints (FR-21). Thin controller: the rules are in NotificationService.
// Students only: an Officer gets 403 on every endpoint. Anti-forgery is checked for POST by the global filter (Program.cs).
[ApiController]
[Route("api/notifications")]
[Authorize(Policy = Policies.StudentOnly)]
[Tags("Notifications")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    // EP-23: GET /api/notifications -> 200 { items, unreadCount }, the caller's notifications newest first.
    [HttpGet]
    [EndpointSummary("EP-23 List my Notifications (Student)")]
    [EndpointDescription("Returns the caller's notifications, newest first, and the unread count.")]
    [ProducesResponseType<NotificationListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    public async Task<IActionResult> GetMine()
    {
        return Ok(await _notificationService.GetMyNotificationsAsync());
    }

    // EP-24: GET /api/notifications/unread-count -> 200 { unreadCount }.
    [HttpGet("unread-count")]
    [EndpointSummary("EP-24 Get the unread count (Student)")]
    [EndpointDescription("Returns only the number of unread notifications (used by the navigation bar).")]
    [ProducesResponseType<UnreadCountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRole)]
    public async Task<IActionResult> GetUnreadCount()
    {
        return Ok(await _notificationService.GetUnreadCountAsync());
    }

    // EP-25: POST /api/notifications/{id}/read (no body) -> 200 with the notification, isRead true.
    // 404 missing, 403 another Student's notification (checked in the service).
    [HttpPost("{id:int}/read")]
    [EndpointSummary("EP-25 Mark a Notification as read (owner Student)")]
    [EndpointDescription("Marks one notification as read. No body.")]
    [ProducesResponseType<NotificationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.WrongRoleOrNotOwner)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound, Description = "`NOT_FOUND`: the notification does not exist.")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        return Ok(await _notificationService.MarkAsReadAsync(id));
    }
}
