using API.Extensions;
using Application.DTOs;
using Application.Features.WorkStages;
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
    public class WorkStagesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public WorkStagesController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<WorkStageDto>), 200)]
        public async Task<ActionResult<List<WorkStageDto>>> GetList([FromQuery] int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var effectiveLabId))
                return Forbid();

            return Ok(await _mediator.Send(new GetWorkStagesListQuery(effectiveLabId)));
        }

        [HttpPost]
        [Authorize(Roles = "LabAdmin,SysAdmin")]
        public async Task<ActionResult<int>> Create([FromBody] CreateWorkStageCommandData data)
        {
            return Ok(await _mediator.Send(new CreateWorkStageCommand(data)));
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "LabAdmin,SysAdmin")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateWorkStageCommandData data)
        {
            data.StageTypeID = id;
            return Ok(await _mediator.Send(new UpdateWorkStageCommand(data)));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "LabAdmin,SysAdmin")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteWorkStageCommand(id)));
        }
    }
}
