using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SharedNote.Application.Services.Notifications;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(
        INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<ActionResult> GetMine(
        CancellationToken cancellationToken)
    {
        var result =
            await _notificationService
                .GetMyNotificationsAsync(
                    cancellationToken);

        return Ok(
            new
            {
                data = result
            });
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _notificationService.MarkAsReadAsync(
            id,
            cancellationToken);

        return NoContent();
    }
}