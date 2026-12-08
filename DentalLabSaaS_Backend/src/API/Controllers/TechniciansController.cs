using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Technicians;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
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
        private readonly ICurrentUserService _currentUser;

        public TechniciansController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<TechnicianDto>), 200)]
        public async Task<ActionResult<List<TechnicianDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] string? search = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var effectiveLabId))
                return Forbid();

            var result = await _mediator.Send(new GetTechniciansListQuery(effectiveLabId, search));
            return Ok(result);
        }

        [HttpGet("balances")]
        [Permission("technicians.view")]
        [ProducesResponseType(typeof(List<TechnicianBalanceDto>), 200)]
        public async Task<ActionResult<List<TechnicianBalanceDto>>> GetBalances([FromQuery] int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var effectiveLabId))
                return Forbid();

            var result = await _mediator.Send(new GetTechnicianBalancesQuery(effectiveLabId));
            return Ok(result);
        }

        [HttpGet("{id}/statement")]
        [Permission("technicians.view")]
        [ProducesResponseType(typeof(TechnicianStatementDto), 200)]
        public async Task<ActionResult<TechnicianStatementDto>> GetStatement(
            int id,
            [FromQuery] int? labId = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var effectiveLabId))
                return Forbid();

            var result = await _mediator.Send(new GetTechnicianStatementQuery(effectiveLabId, id, from, to));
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
