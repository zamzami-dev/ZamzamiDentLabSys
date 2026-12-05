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
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 25)
        {
            var id = labId ?? _currentUser.LabId;
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetSalaryPaymentsQuery(
                id.Value, employeeId, periodYear, periodMonth, search, page, pageSize)));
        }

        [HttpPost]
        [Permission("salaries.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create([FromBody] CreateSalaryPaymentCommandData data)
        {
            if (data.LabID == 0) data.LabID = _currentUser.LabId ?? 0;
            return Ok(await _mediator.Send(new CreateSalaryPaymentCommand(data)));
        }

        [HttpPost("{id}/pay")]
        [Permission("salaries.pay")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Pay(int id, [FromBody] PaySalaryBody body)
        {
            return Ok(await _mediator.Send(new PaySalaryPaymentCommand(
                id, body.CashAccountID, body.PaymentDate, _currentUser.UserId)));
        }

        [HttpPost("{id}/cancel")]
        [Permission("salaries.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Cancel(int id)
        {
            return Ok(await _mediator.Send(new CancelSalaryPaymentCommand(id, _currentUser.UserId)));
        }
    }

    public class PaySalaryBody
    {
        public int CashAccountID { get; set; }
        public DateTime? PaymentDate { get; set; }
    }
}
