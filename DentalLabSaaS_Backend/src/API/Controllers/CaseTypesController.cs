using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Pricing;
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
    public class CaseTypesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public CaseTypesController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("caseTypes.view")]
        [ProducesResponseType(typeof(List<CaseTypeDto>), 200)]
        public async Task<ActionResult<List<CaseTypeDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] bool includeInactive = false)
        {
            if (!_currentUser.TryResolveLabId(labId, out var effectiveLabId))
                return Forbid();

            return Ok(await _mediator.Send(new GetCaseTypesQuery(effectiveLabId, includeInactive)));
        }

        [HttpPost]
        [Permission("caseTypes.create")]
        public async Task<ActionResult<int>> Create([FromBody] CaseTypePayload data)
        {
            return Ok(await _mediator.Send(new CreateCaseTypeCommand(data)));
        }

        [HttpPut("{id}")]
        [Permission("caseTypes.update")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] CaseTypePayload data)
        {
            return Ok(await _mediator.Send(new UpdateCaseTypeCommand(id, data)));
        }

        [HttpDelete("{id}")]
        [Permission("caseTypes.delete")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteCaseTypeCommand(id)));
        }
    }
}
