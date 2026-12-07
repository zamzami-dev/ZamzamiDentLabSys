using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Notifications;
using Domain.Interfaces.Services;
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
    public class NotificationRulesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public NotificationRulesController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("notifications.manage")]
        [ProducesResponseType(typeof(List<NotificationRuleDto>), 200)]
        public async Task<ActionResult<List<NotificationRuleDto>>> GetList()
        {
            if (!_currentUser.TryResolveLabId(null, out var labId))
                return Forbid();

            return Ok(await _mediator.Send(new GetNotificationRulesQuery(labId)));
        }

        [HttpGet("meta")]
        [Permission("notifications.manage")]
        [ProducesResponseType(typeof(NotificationRuleMetaDto), 200)]
        public async Task<ActionResult<NotificationRuleMetaDto>> GetMeta()
        {
            if (!_currentUser.TryResolveLabId(null, out var labId))
                return Forbid();

            return Ok(await _mediator.Send(new GetNotificationRuleMetaQuery(labId)));
        }

        [HttpPost]
        [Permission("notifications.manage")]
        public async Task<ActionResult<int>> Create([FromBody] NotificationRulePayload data)
        {
            return Ok(await _mediator.Send(new CreateNotificationRuleCommand(data)));
        }

        [HttpPut("{id}")]
        [Permission("notifications.manage")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] NotificationRulePayload data)
        {
            return Ok(await _mediator.Send(new UpdateNotificationRuleCommand(id, data)));
        }

        [HttpDelete("{id}")]
        [Permission("notifications.manage")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteNotificationRuleCommand(id)));
        }
    }
}
