using API.Filters;
using Application.DTOs;
using Application.Features.Vouchers;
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
    public class VouchersController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public VouchersController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("vouchers.view")]
        [ProducesResponseType(typeof(IEnumerable<VoucherDto>), 200)]
        public async Task<ActionResult<IEnumerable<VoucherDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] string? type = null,
            [FromQuery] string? status = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 25)
        {
            var id = labId ?? _currentUser.LabId;
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetVouchersQuery(id.Value, type, status, search, page, pageSize)));
        }

        [HttpGet("{id}")]
        [Permission("vouchers.view")]
        [ProducesResponseType(typeof(VoucherDto), 200)]
        public async Task<ActionResult<VoucherDto>> GetById(int id)
        {
            var voucher = await _mediator.Send(new GetVoucherByIdQuery(id));
            if (voucher == null) return NotFound();
            return Ok(voucher);
        }

        [HttpPost]
        [Permission("vouchers.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create([FromBody] CreateVoucherCommandData data)
        {
            if (data.LabID == 0) data.LabID = _currentUser.LabId ?? 0;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new CreateVoucherCommand(data)));
        }

        [HttpPut("{id}")]
        [Permission("vouchers.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateVoucherCommandData data)
        {
            data.VoucherID = id;
            return Ok(await _mediator.Send(new UpdateVoucherCommand(data)));
        }

        [HttpDelete("{id}")]
        [Permission("vouchers.delete")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteVoucherCommand(id)));
        }

        [HttpPost("{id}/post")]
        [Permission("vouchers.post")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Post(int id)
        {
            return Ok(await _mediator.Send(new PostVoucherCommand(id, _currentUser.UserId)));
        }

        [HttpPost("{id}/cancel")]
        [Permission("vouchers.post")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Cancel(int id)
        {
            return Ok(await _mediator.Send(new CancelVoucherCommand(id, _currentUser.UserId)));
        }
    }
}
