using API.Filters;
using Application.DTOs;
using Application.Features.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public NotificationsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Permission("notifications.view")]
        [ProducesResponseType(typeof(List<NotificationDto>), 200)]
        public async Task<ActionResult<List<NotificationDto>>> GetList(
            [FromQuery] bool unreadOnly = false,
            [FromQuery] int take = 20)
        {
            return Ok(await _mediator.Send(new GetNotificationsQuery(unreadOnly, take)));
        }

        [HttpGet("unread-count")]
        [Permission("notifications.view")]
        public async Task<ActionResult<int>> GetUnreadCount()
        {
            return Ok(await _mediator.Send(new GetUnreadNotificationCountQuery()));
        }

        [HttpPost("{id}/read")]
        [Permission("notifications.view")]
        public async Task<ActionResult<bool>> MarkRead(int id)
        {
            return Ok(await _mediator.Send(new MarkNotificationReadCommand(id)));
        }

        [HttpPost("read-all")]
        [Permission("notifications.view")]
        public async Task<ActionResult<int>> MarkAllRead()
        {
            return Ok(await _mediator.Send(new MarkAllNotificationsReadCommand()));
        }

        [HttpPost("test")]
        [Permission("notifications.view")]
        public async Task<ActionResult<bool>> SendTest()
        {
            return Ok(await _mediator.Send(new SendTestNotificationCommand()));
        }

        [HttpGet("preferences")]
        [Permission("notifications.view")]
        [ProducesResponseType(typeof(List<NotificationPreferenceDto>), 200)]
        public async Task<ActionResult<List<NotificationPreferenceDto>>> GetPreferences()
        {
            return Ok(await _mediator.Send(new GetNotificationPreferencesQuery()));
        }

        [HttpPut("preferences")]
        [Permission("notifications.update")]
        [ProducesResponseType(typeof(List<NotificationPreferenceDto>), 200)]
        public async Task<ActionResult<List<NotificationPreferenceDto>>> UpdatePreferences(
            [FromBody] List<NotificationPreferencePayload> items)
        {
            return Ok(await _mediator.Send(new UpdateNotificationPreferencesCommand(items)));
        }
    }
}
