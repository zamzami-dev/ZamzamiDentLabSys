using API.Filters;
using Application.DTOs;
using Application.Features.Cases.Queries;
using Application.Features.Cash.Commands;
using Application.Features.Cash.Queries;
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
    public class CashController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public CashController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet("accounts")]
        [Permission("cash.view")]
        [ProducesResponseType(typeof(List<CashAccountDto>), 200)]
        public async Task<ActionResult<List<CashAccountDto>>> GetAccounts(
            [FromQuery] int? labId = null,
            [FromQuery] bool activeOnly = false)
        {
            var id = labId ?? _currentUser.LabId;
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetCashAccountsQuery(id.Value, activeOnly)));
        }

        [HttpPost("accounts")]
        [Permission("cash.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> CreateAccount([FromBody] CreateCashAccountCommandData data)
        {
            return Ok(await _mediator.Send(new CreateCashAccountCommand(data)));
        }

        [HttpPut("accounts/{id}")]
        [Permission("cash.update")]
        public async Task<ActionResult<bool>> UpdateAccount(int id, [FromBody] UpdateCashAccountCommandData data)
        {
            data.CashAccountID = id;
            return Ok(await _mediator.Send(new UpdateCashAccountCommand(data)));
        }

        [HttpDelete("accounts/{id}")]
        [Permission("cash.update")]
        public async Task<ActionResult<bool>> DeleteAccount(int id)
        {
            return Ok(await _mediator.Send(new DeleteCashAccountCommand(id)));
        }

        [HttpGet("transactions")]
        [Permission("cash.view")]
        [ProducesResponseType(typeof(PaginatedList<CashTransactionDto>), 200)]
        public async Task<ActionResult<PaginatedList<CashTransactionDto>>> GetTransactions(
            [FromQuery] int? labId = null,
            [FromQuery] int? accountId = null,
            [FromQuery] string? category = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 25)
        {
            var id = labId ?? _currentUser.LabId;
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetCashTransactionsQuery(
                id.Value, accountId, category, from, to, search, page, pageSize)));
        }

        [HttpPost("transfers")]
        [Permission("cash.create")]
        [ProducesResponseType(typeof(Guid), 200)]
        public async Task<ActionResult<Guid>> CreateTransfer([FromBody] CreateTransferCommandData data)
        {
            return Ok(await _mediator.Send(new CreateTransferCommand(data)));
        }

        [HttpGet("summary")]
        [Permission("cash.view")]
        [ProducesResponseType(typeof(CashSummaryDto), 200)]
        public async Task<ActionResult<CashSummaryDto>> GetSummary([FromQuery] int? labId = null)
        {
            var id = labId ?? _currentUser.LabId;
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetCashSummaryQuery(id.Value)));
        }
    }
}
