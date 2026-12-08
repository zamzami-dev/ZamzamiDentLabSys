using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Dentists;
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
    public class DentistsController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public DentistsController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("dentists.view")]
        [ProducesResponseType(typeof(List<DentistDto>), 200)]
        public async Task<ActionResult<List<DentistDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] string? search = null,
            [FromQuery] int? clinicId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var effectiveLabId))
                return Forbid();

            var result = await _mediator.Send(new GetDentistsListQuery(effectiveLabId, search, clinicId));
            return Ok(result);
        }

        [HttpPost]
        [Permission("dentists.create")]
        public async Task<ActionResult<int>> Create([FromBody] CreateDentistCommandData data)
        {
            var result = await _mediator.Send(new CreateDentistCommand(data));
            return Ok(result);
        }

        [HttpPut("{id}")]
        [Permission("dentists.update")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateDentistCommandData data)
        {
            data.DentistID = id;
            return Ok(await _mediator.Send(new UpdateDentistCommand(data)));
        }

        [HttpDelete("{id}")]
        [Permission("dentists.delete")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteDentistCommand(id)));
        }
    }
}
