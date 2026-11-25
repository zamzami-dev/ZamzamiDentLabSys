using Application.DTOs;
using Application.Features.Labs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class LabsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public LabsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("current")]
        [ProducesResponseType(typeof(LabSettingsDto), 200)]
        public async Task<ActionResult<LabSettingsDto>> GetCurrent()
        {
            return Ok(await _mediator.Send(new GetCurrentLabQuery()));
        }

        [HttpPut("current")]
        [Authorize(Roles = "LabAdmin,SysAdmin")]
        public async Task<ActionResult<bool>> UpdateCurrent([FromBody] UpdateLabSettingsCommand data)
        {
            return Ok(await _mediator.Send(new UpdateCurrentLabCommand(data)));
        }
    }
}
