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
            var id = labId ?? _currentUser.LabId;
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetCustodyListQuery(
                id.Value, status, employeeId, search, page, pageSize)));
        }

        [HttpGet("employees")]
        [Permission("custody.view")]
        [ProducesResponseType(typeof(IEnumerable<CustodyEmployeeDto>), 200)]
        public async Task<ActionResult<IEnumerable<CustodyEmployeeDto>>> GetEmployees([FromQuery] int? labId = null)
        {
            var id = labId ?? _currentUser.LabId;
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetCustodyEmployeesQuery(id.Value)));
        }

        [HttpGet("{id}")]
        [Permission("custody.view")]
        [ProducesResponseType(typeof(CustodyDto), 200)]
        public async Task<ActionResult<CustodyDto>> GetById(int id)
        {
            var custody = await _mediator.Send(new GetCustodyByIdQuery(id));
            if (custody == null) return NotFound();
            return Ok(custody);
        }

        [HttpPost]
        [Permission("custody.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create([FromBody] CreateCustodyCommandData data)
        {
            if (data.LabID == 0) data.LabID = _currentUser.LabId ?? 0;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new CreateCustodyCommand(data)));
        }

        [HttpPost("{id}/settlements")]
        [Permission("custody.settle")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Settle(int id, [FromBody] CreateCustodySettlementCommandData data)
        {
            data.CustodyID = id;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new CreateCustodySettlementCommand(data)));
        }

        [HttpPost("{id}/cancel")]
        [Permission("custody.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Cancel(int id)
        {
            return Ok(await _mediator.Send(new CancelCustodyCommand(id, _currentUser.UserId)));
        }
    }
}
