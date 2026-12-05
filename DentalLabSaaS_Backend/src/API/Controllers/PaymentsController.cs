using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Payments;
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
    public class PaymentsController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public PaymentsController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("payments.view")]
        [ProducesResponseType(typeof(List<PaymentListDto>), 200)]
        public async Task<ActionResult<List<PaymentListDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] int? invoiceId = null,
            [FromQuery] string? search = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetPaymentsListQuery(id, invoiceId, search)));
        }
    }
}
