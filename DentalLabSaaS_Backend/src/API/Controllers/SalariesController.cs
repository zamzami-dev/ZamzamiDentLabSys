using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Salaries.Commands;
using Application.Features.Salaries.Queries;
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
    public class SalariesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public SalariesController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("salaries.view")]
        [ProducesResponseType(typeof(IEnumerable<SalaryPaymentDto>), 200)]
        public async Task<ActionResult<IEnumerable<SalaryPaymentDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] int? employeeId = null,
            [FromQuery] int? periodYear = null,
            [FromQuery] int? periodMonth = null,
            [FromQuery] string? search = null,
            [FromQuery] int? year = null,
            [FromQuery] int? month = null,
            [FromQuery] string? status = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 25)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetSalaryPaymentsQuery(
                id.Value, employeeId, periodYear ?? year, periodMonth ?? month,
                search, page, pageSize, status)));
        }

        [HttpGet("employees")]
        [Permission("salaries.view")]
        [ProducesResponseType(typeof(IEnumerable<SalaryEmployeeDto>), 200)]
        public async Task<ActionResult<IEnumerable<SalaryEmployeeDto>>> GetEmployees([FromQuery] int? labId = null)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetSalaryEmployeesQuery(id.Value)));
        }

        [HttpPost("generate")]
        [Permission("salaries.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Generate([FromBody] GenerateSalariesBody body)
        {
            var labId = _currentUser.LabId;
            if (!labId.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GenerateSalariesCommand(
                labId.Value, body.Year, body.Month, _currentUser.UserId)));
        }

        [HttpPost]
        [Permission("salaries.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create([FromBody] CreateSalaryPaymentCommandData data)
        {
            if (!_currentUser.TryApplyLabId(data.LabID, out var labId)) return Forbid();
            data.LabID = labId;
            return Ok(await _mediator.Send(new CreateSalaryPaymentCommand(data)));
        }

        [HttpPut("{id}")]
        [Permission("salaries.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateSalaryBody body)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new UpdateSalaryPaymentCommand(
                id, body.Allowances, body.Deductions, labId, _currentUser.UserId)));
        }

        [HttpPost("{id}/pay")]        [Permission("salaries.pay")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Pay(int id, [FromBody] PaySalaryBody body)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new PaySalaryPaymentCommand(
                id, body.CashAccountID, labId, body.PaymentDate, _currentUser.UserId)));
        }

        [HttpPost("{id}/cancel")]
        [Permission("salaries.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Cancel(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new CancelSalaryPaymentCommand(id, labId, _currentUser.UserId)));
        }
    }

    public class PaySalaryBody
    {
        public int CashAccountID { get; set; }
        public DateTime? PaymentDate { get; set; }
    }

    public class GenerateSalariesBody
    {
        public int Year { get; set; }
        public int Month { get; set; }
    }

    public class UpdateSalaryBody
    {
        public decimal Allowances { get; set; }
        public decimal Deductions { get; set; }
    }
}
