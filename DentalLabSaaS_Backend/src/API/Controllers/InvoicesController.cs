using Application.DTOs;
using Application.Features.Invoices.Commands;
using Application.Features.Invoices.Queries;
using Domain.Enums;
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

        public InvoicesController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<InvoiceListDto>), 200)]
        public async Task<ActionResult<List<InvoiceListDto>>> GetList(
            [FromQuery] int labId, 
            [FromQuery] InvoiceStatus? status = null)
        {
            var query = new GetInvoicesListQuery(labId, status);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(InvoiceDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<InvoiceDto>> GetById(int id)
        {
            var query = new GetInvoiceByIdQuery(id);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "LabAdmin,Receptionist")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> Create([FromBody] CreateInvoiceCommandData data)
        {
            var command = new Application.Features.Invoices.Commands.CreateInvoiceCommand(data);
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id = result }, result);
        }

        [HttpPost("payments")]
        [Authorize(Roles = "LabAdmin,Receptionist")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> RecordPayment([FromBody] CreatePaymentCommand data)
        {
            var command = new RecordPaymentCommand(data);
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "LabAdmin")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteInvoiceCommand(id)));
        }
    }
}