using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Invoices.Commands;
using Application.Features.Invoices.Queries;
using Domain.Enums;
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
    public class InvoicesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public InvoicesController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("invoices.view")]
        [ProducesResponseType(typeof(List<InvoiceListDto>), 200)]
        public async Task<ActionResult<List<InvoiceListDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] InvoiceStatus? status = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetInvoicesListQuery(id, status)));
        }

        [HttpGet("{id}")]
        [Permission("invoices.view")]
        [ProducesResponseType(typeof(InvoiceDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<InvoiceDto>> GetById(int id)
        {
            return Ok(await _mediator.Send(new GetInvoiceByIdQuery(id)));
        }

        [HttpPost]
        [Permission("invoices.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create([FromBody] CreateInvoiceCommandData data)
        {
            var result = await _mediator.Send(new Application.Features.Invoices.Commands.CreateInvoiceCommand(data));
            return Ok(result);
        }

        [HttpPost("payments")]
        [Permission("payments.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> RecordPayment([FromBody] CreatePaymentCommand data)
        {
            return Ok(await _mediator.Send(new RecordPaymentCommand(data)));
        }

        [HttpDelete("{id}")]
        [Permission("invoices.delete")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteInvoiceCommand(id)));
        }
    }
}
