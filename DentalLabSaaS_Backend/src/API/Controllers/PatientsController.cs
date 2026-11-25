using Application.DTOs;
using Application.Features.Patients;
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
    public class PatientsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PatientsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<PatientDto>), 200)]
        public async Task<ActionResult<List<PatientDto>>> GetList(
            [FromQuery] int labId,
            [FromQuery] string? search = null,
            [FromQuery] int? clinicId = null)
        {
            var result = await _mediator.Send(new GetPatientsListQuery(labId, search, clinicId));
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "LabAdmin,Receptionist,SysAdmin")]
        public async Task<ActionResult<int>> Create([FromBody] CreatePatientCommandData data)
        {
            var result = await _mediator.Send(new CreatePatientCommand(data));
            return Ok(result);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "LabAdmin,Receptionist,SysAdmin")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdatePatientCommandData data)
        {
            data.PatientID = id;
            return Ok(await _mediator.Send(new UpdatePatientCommand(data)));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "LabAdmin,SysAdmin")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeletePatientCommand(id)));
        }
    }
}
