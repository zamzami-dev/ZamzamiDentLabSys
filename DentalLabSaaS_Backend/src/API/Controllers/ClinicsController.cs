using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Clinics.Commands;
using Application.Features.Clinics.Queries;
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
    public class ClinicsController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public ClinicsController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("clinics.view")]
        [ProducesResponseType(typeof(List<ClinicDto>), 200)]
        public async Task<ActionResult<List<ClinicDto>>> GetList(
            [FromQuery] int? labId = null, [FromQuery] string? search = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var effectiveLabId))
                return Forbid();

            var query = new GetClinicsListQuery(effectiveLabId, search);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Permission("clinics.view")]
        [ProducesResponseType(typeof(ClinicDetailDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<ClinicDetailDto>> GetById(int id)
        {
            var query = new GetClinicByIdQuery(id);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPost]
        [Permission("clinics.create")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> Create([FromBody] CreateClinicCommandData data)
        {
            var command = new Application.Features.Clinics.Commands.CreateClinicCommand(data);
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id = result }, result);
        }

        [HttpPut("{id}")]
        [Permission("clinics.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateClinicCommandData data)
        {
            data.ClinicID = id;
            var command = new Application.Features.Clinics.Commands.UpdateClinicCommand(data);
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Permission("clinics.delete")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteClinicCommand(id)));
        }
    }
}
