using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Purchases;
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
    public class PurchasesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public PurchasesController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("purchases.view")]
        [ProducesResponseType(typeof(IEnumerable<PurchaseListItemDto>), 200)]
        public async Task<ActionResult<IEnumerable<PurchaseListItemDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] int? supplierId = null,
            [FromQuery] string? status = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 25)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetPurchasesQuery(
                id, supplierId, status, from, to, search, page, pageSize)));
        }

        [HttpGet("{id}")]
        [Permission("purchases.view")]
        [ProducesResponseType(typeof(PurchaseDetailDto), 200)]
        public async Task<ActionResult<PurchaseDetailDto>> GetById(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            var purchase = await _mediator.Send(new GetPurchaseByIdQuery(id, labId));
            if (purchase == null) return NotFound();
            return Ok(purchase);
        }

        [HttpPost]
        [Permission("purchases.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create([FromBody] CreatePurchaseCommandData data)
        {
            if (!_currentUser.TryApplyLabId(data.LabID, out var labId)) return Forbid();
            data.LabID = labId;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new CreatePurchaseCommand(data)));
        }

        [HttpPut("{id}")]
        [Permission("purchases.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdatePurchaseCommandData data)
        {
            if (!_currentUser.TryResolveLabId(data.LabID, out var labId)) return Forbid();
            data.PurchaseID = id;
            data.LabID = labId;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new UpdatePurchaseCommand(data)));
        }

        [HttpDelete("{id}")]
        [Permission("purchases.delete")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new DeletePurchaseCommand(id, labId)));
        }

        [HttpPost("{id}/receive")]
        [Permission("purchases.receive")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Receive(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new ReceivePurchaseCommand(id, labId, _currentUser.UserId)));
        }

        [HttpPost("{id}/cancel")]
        [Permission("purchases.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Cancel(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new CancelPurchaseCommand(id, labId, _currentUser.UserId)));
        }

        [HttpGet("{id}/payments")]
        [Permission("purchases.view")]
        [ProducesResponseType(typeof(IEnumerable<PurchasePaymentDto>), 200)]
        public async Task<ActionResult<IEnumerable<PurchasePaymentDto>>> GetPayments(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new GetPurchasePaymentsQuery(id, labId)));
        }

        [HttpPost("{id}/payments")]
        [Permission("purchases.pay")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> AddPayment(int id, [FromBody] AddPurchasePaymentCommandData data)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            data.PurchaseID = id;
            data.LabID = labId;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new AddPurchasePaymentCommand(data)));
        }

        [HttpDelete("{id}/payments/{paymentId}")]
        [Permission("purchases.pay")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> DeletePayment(int id, int paymentId)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new DeletePurchasePaymentCommand(
                paymentId, id, labId, _currentUser.UserId)));
        }
    }
}
