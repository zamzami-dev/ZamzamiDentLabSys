using Application.DTOs;
using Application.Features.Payments;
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
    public class PaymentsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PaymentsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<PaymentListDto>), 200)]
        public async Task<ActionResult<List<PaymentListDto>>> GetList(
            [FromQuery] int labId,
            [FromQuery] int? invoiceId = null,
            [FromQuery] string? search = null)
        {
            return Ok(await _mediator.Send(new GetPaymentsListQuery(labId, invoiceId, search)));
        }
    }
}
