using Asp.Versioning;
using FamilyTree.Application.Commands;
using FamilyTree.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyTree.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NotificationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("user/{userId:guid}")]
    public async Task<IActionResult> GetByUser(Guid userId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        return Ok(await _mediator.Send(new GetNotificationsByUserQuery
        {
            UserId = userId,
            PageNumber = pageNumber,
            PageSize = pageSize
        }));
    }

    [HttpGet("user/{userId:guid}/unread")]
    public async Task<IActionResult> GetUnread(Guid userId)
    {
        return Ok(await _mediator.Send(new GetUnreadNotificationsQuery { UserId = userId }));
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        return Ok(await _mediator.Send(new MarkNotificationAsReadCommand { NotificationId = id }));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        return Ok(await _mediator.Send(new DeleteNotificationCommand { NotificationId = id }));
    }
}
