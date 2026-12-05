using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Balances;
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
    public class BalancesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public BalancesController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet("summary")]
        [Permission("balances.view")]
        [ProducesResponseType(typeof(BalanceSummaryDto), 200)]
        public async Task<ActionResult<BalanceSummaryDto>> Summary([FromQuery] int? labId = null)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetBalanceSummaryQuery(id.Value)));
        }

        [HttpGet("clinics")]
        [Permission("balances.view")]
        [ProducesResponseType(typeof(IEnumerable<ClinicBalanceDto>), 200)]
        public async Task<ActionResult<IEnumerable<ClinicBalanceDto>>> Clinics([FromQuery] int? labId = null)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetClinicBalancesQuery(id.Value)));
        }

        [HttpGet("suppliers")]
        [Permission("balances.view")]
        [ProducesResponseType(typeof(IEnumerable<SupplierBalanceDto>), 200)]
        public async Task<ActionResult<IEnumerable<SupplierBalanceDto>>> Suppliers([FromQuery] int? labId = null)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetSupplierBalancesQuery(id.Value)));
        }

        [HttpGet("cash")]
        [Permission("balances.view")]
        [ProducesResponseType(typeof(IEnumerable<CashBalanceDto>), 200)]
        public async Task<ActionResult<IEnumerable<CashBalanceDto>>> Cash([FromQuery] int? labId = null)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetCashBalancesQuery(id.Value)));
        }

        [HttpGet("custody")]
        [Permission("balances.view")]
        [ProducesResponseType(typeof(IEnumerable<CustodyBalanceDto>), 200)]
        public async Task<ActionResult<IEnumerable<CustodyBalanceDto>>> Custody([FromQuery] int? labId = null)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetCustodyBalancesQuery(id.Value)));
        }

        [HttpGet("salaries")]
        [Permission("balances.view")]
        [ProducesResponseType(typeof(IEnumerable<SalaryBalanceDto>), 200)]
        public async Task<ActionResult<IEnumerable<SalaryBalanceDto>>> Salaries([FromQuery] int? labId = null)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetSalaryBalancesQuery(id.Value)));
        }

        [HttpGet("overview")]
        [Permission("balances.view")]
        [ProducesResponseType(typeof(BalancesOverviewDto), 200)]
        public async Task<ActionResult<BalancesOverviewDto>> Overview([FromQuery] int? labId = null)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetBalancesOverviewQuery(id.Value)));
        }
    }
}
