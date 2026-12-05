using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Cases.Queries;
using Application.Features.Inventory;
using Application.Features.Inventory.Commands;
using Application.Features.Inventory.Queries;
using Domain.Enums;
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
    public class InventoryController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public InventoryController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet("materials")]
        [Permission("materials.view")]
        [ProducesResponseType(typeof(List<MaterialDto>), 200)]
        public async Task<ActionResult<List<MaterialDto>>> GetMaterials(
            [FromQuery] int? labId = null,
            [FromQuery] bool? lowStockOnly = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetMaterialsListQuery(id, lowStockOnly)));
        }

        [HttpGet("alerts")]
        [Permission("inventory.view")]
        [ProducesResponseType(typeof(List<StockAlertDto>), 200)]
        public async Task<ActionResult<List<StockAlertDto>>> GetAlerts([FromQuery] int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetStockAlertsQuery(id)));
        }

        [HttpPost("materials")]
        [Permission("materials.create")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> CreateMaterial([FromBody] CreateMaterialCommandData data)
        {
            return Ok(await _mediator.Send(new Application.Features.Inventory.Commands.CreateMaterialCommand(data)));
        }

        [HttpPost("movements")]
        [Permission("inventory.update")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> RecordMovement([FromBody] CreateInventoryMovementCommand data)
        {
            return Ok(await _mediator.Send(new RecordInventoryMovementCommand(data)));
        }

        [HttpGet("movements")]
        [Permission("inventory.view")]
        [ProducesResponseType(typeof(PaginatedList<InventoryMovementDto>), 200)]
        public async Task<ActionResult<PaginatedList<InventoryMovementDto>>> GetMovements(
            [FromQuery] int? labId = null,
            [FromQuery] int? materialId = null,
            [FromQuery] MovementType? movementType = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetInventoryMovementsQuery(
                id, materialId, movementType, from, to, search, page, pageSize)));
        }

        [HttpGet("suppliers")]
        [Permission("suppliers.view")]
        [ProducesResponseType(typeof(List<SupplierLookupDto>), 200)]
        public async Task<ActionResult<List<SupplierLookupDto>>> GetSuppliers([FromQuery] int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetSuppliersListQuery(id)));
        }

        [HttpPut("materials/{id}")]
        [Permission("materials.update")]
        public async Task<ActionResult<bool>> UpdateMaterial(int id, [FromBody] UpdateMaterialCommandData data)
        {
            data.MaterialID = id;
            return Ok(await _mediator.Send(new UpdateMaterialCommand(data)));
        }

        [HttpDelete("materials/{id}")]
        [Permission("materials.delete")]
        public async Task<ActionResult<bool>> DeleteMaterial(int id)
        {
            return Ok(await _mediator.Send(new DeleteMaterialCommand(id)));
        }
    }
}
