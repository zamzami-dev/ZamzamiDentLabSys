using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Custodies;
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
    public class CustodyController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public CustodyController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("custody.view")]
        [ProducesResponseType(typeof(IEnumerable<CustodyDto>), 200)]
        public async Task<ActionResult<IEnumerable<CustodyDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] string? status = null,
            [FromQuery] int? employeeId = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 25)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetCustodyListQuery(
                id, status, employeeId, search, page, pageSize)));
        }

        [HttpGet("employees")]
        [Permission("custody.view")]
        [ProducesResponseType(typeof(IEnumerable<CustodyEmployeeDto>), 200)]
        public async Task<ActionResult<IEnumerable<CustodyEmployeeDto>>> GetEmployees([FromQuery] int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetCustodyEmployeesQuery(id)));
        }

        [HttpGet("{id}")]
        [Permission("custody.view")]
        [ProducesResponseType(typeof(CustodyDto), 200)]
        public async Task<ActionResult<CustodyDto>> GetById(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            var custody = await _mediator.Send(new GetCustodyByIdQuery(id, labId));
            if (custody == null) return NotFound();
            return Ok(custody);
        }

        [HttpPost]
        [Permission("custody.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create([FromBody] CreateCustodyCommandData data)
        {
            if (!_currentUser.TryApplyLabId(data.LabID, out var labId)) return Forbid();
            data.LabID = labId;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new CreateCustodyCommand(data)));
        }

        [HttpPost("{id}/settlements")]
        [Permission("custody.settle")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Settle(int id, [FromBody] CreateCustodySettlementCommandData data)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            data.CustodyID = id;
            data.LabID = labId;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new CreateCustodySettlementCommand(data)));
        }

        [HttpPost("{id}/cancel")]
        [Permission("custody.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Cancel(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new CancelCustodyCommand(id, labId, _currentUser.UserId)));
        }
    }
}
