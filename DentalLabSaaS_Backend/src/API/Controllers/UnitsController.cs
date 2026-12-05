using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Units.Commands;
using Application.Features.Units.Queries;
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
    public class UnitsController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public UnitsController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("units.view")]
        [ProducesResponseType(typeof(List<UnitDto>), 200)]
        public async Task<ActionResult<List<UnitDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] bool activeOnly = false)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetUnitsListQuery(id.Value, activeOnly)));
        }

        [HttpPost]
        [Permission("units.create")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> Create([FromBody] CreateUnitCommandData data)
        {
            var result = await _mediator.Send(new CreateUnitCommand(data));
            return Ok(result);
        }

        [HttpPut("{id}")]
        [Permission("units.update")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateUnitCommandData data)
        {
            data.UnitID = id;
            return Ok(await _mediator.Send(new UpdateUnitCommand(data)));
        }

        [HttpDelete("{id}")]
        [Permission("units.delete")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteUnitCommand(id)));
        }
    }
}
