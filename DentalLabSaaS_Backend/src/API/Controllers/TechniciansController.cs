using Application.DTOs;
using Application.Features.Technicians;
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
    public class TechniciansController : ControllerBase
    {
        private readonly IMediator _mediator;

        public TechniciansController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<TechnicianDto>), 200)]
        public async Task<ActionResult<List<TechnicianDto>>> GetList(
            [FromQuery] int labId,
            [FromQuery] string? search = null)
        {
            var result = await _mediator.Send(new GetTechniciansListQuery(labId, search));
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "LabAdmin,SysAdmin")]
        public async Task<ActionResult<int>> Create([FromBody] CreateTechnicianCommandData data)
        {
            var result = await _mediator.Send(new CreateTechnicianCommand(data));
            return Ok(result);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "LabAdmin,SysAdmin")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateTechnicianCommandData data)
        {
            data.TechnicianID = id;
            return Ok(await _mediator.Send(new UpdateTechnicianCommand(data)));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "LabAdmin,SysAdmin")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteTechnicianCommand(id)));
        }
    }
}
