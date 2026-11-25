using Application.DTOs;
using Application.Features.Dentists;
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
    public class DentistsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DentistsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<DentistDto>), 200)]
        public async Task<ActionResult<List<DentistDto>>> GetList(
            [FromQuery] int labId,
            [FromQuery] string? search = null,
            [FromQuery] int? clinicId = null)
        {
            var result = await _mediator.Send(new GetDentistsListQuery(labId, search, clinicId));
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "LabAdmin,Receptionist,SysAdmin")]
        public async Task<ActionResult<int>> Create([FromBody] CreateDentistCommandData data)
        {
            var result = await _mediator.Send(new CreateDentistCommand(data));
            return Ok(result);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "LabAdmin,Receptionist,SysAdmin")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateDentistCommandData data)
        {
            data.DentistID = id;
            return Ok(await _mediator.Send(new UpdateDentistCommand(data)));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "LabAdmin,SysAdmin")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteDentistCommand(id)));
        }
    }
}
