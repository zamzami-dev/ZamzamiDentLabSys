using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Suppliers.Commands;
using Application.Features.Suppliers.Queries;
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
    public class SuppliersController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public SuppliersController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("suppliers.view")]
        [ProducesResponseType(typeof(List<SupplierDto>), 200)]
        public async Task<ActionResult<List<SupplierDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] string? search = null,
            [FromQuery] bool activeOnly = false)
        {
            var id = _currentUser.ResolveLabId(labId);
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetSuppliersListQuery(id.Value, search, activeOnly)));
        }

        [HttpGet("{id}")]
        [Permission("suppliers.view")]
        [ProducesResponseType(typeof(SupplierDto), 200)]
        public async Task<ActionResult<SupplierDto>> GetById(int id)
        {
            return Ok(await _mediator.Send(new GetSupplierByIdQuery(id)));
        }

        [HttpPost]
        [Permission("suppliers.create")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> Create([FromBody] CreateSupplierCommandData data)
        {
            return Ok(await _mediator.Send(new CreateSupplierCommand(data)));
        }

        [HttpPut("{id}")]
        [Permission("suppliers.update")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateSupplierCommandData data)
        {
            data.SupplierID = id;
            return Ok(await _mediator.Send(new UpdateSupplierCommand(data)));
        }

        [HttpDelete("{id}")]
        [Permission("suppliers.delete")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteSupplierCommand(id)));
        }

        [HttpGet("{id}/statement")]
        [Permission("suppliers.view")]
        [ProducesResponseType(typeof(SupplierStatementDto), 200)]
        public async Task<ActionResult<SupplierStatementDto>> GetStatement(int id)
        {
            return Ok(await _mediator.Send(new GetSupplierStatementQuery(id)));
        }
    }
}
