using API.Filters;
using Application.DTOs;
using Application.Features.Cases.Queries;
using Application.Features.Inventory;
using Application.Features.Inventory.Commands;
using Application.Features.Inventory.Queries;
using Domain.Enums;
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

        public InventoryController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("materials")]
        [Permission("materials.view")]
        [ProducesResponseType(typeof(List<MaterialDto>), 200)]
        public async Task<ActionResult<List<MaterialDto>>> GetMaterials(
            [FromQuery] int labId,
            [FromQuery] bool? lowStockOnly = null)
        {
            var query = new GetMaterialsListQuery(labId, lowStockOnly);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("alerts")]
        [Permission("inventory.view")]
        [ProducesResponseType(typeof(List<StockAlertDto>), 200)]
        public async Task<ActionResult<List<StockAlertDto>>> GetAlerts([FromQuery] int labId)
        {
            var query = new GetStockAlertsQuery(labId);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPost("materials")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("materials.create")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> CreateMaterial([FromBody] CreateMaterialCommandData data)
        {
            var command = new Application.Features.Inventory.Commands.CreateMaterialCommand(data);
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        [HttpPost("movements")]
        [Authorize(Roles = "LabAdmin,Technician")]
        [Permission("inventory.update")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> RecordMovement([FromBody] CreateInventoryMovementCommand data)
        {
            var command = new RecordInventoryMovementCommand(data);
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        [HttpGet("movements")]
        [Permission("inventory.view")]
        [ProducesResponseType(typeof(PaginatedList<InventoryMovementDto>), 200)]
        public async Task<ActionResult<PaginatedList<InventoryMovementDto>>> GetMovements(
            [FromQuery] int labId,
            [FromQuery] int? materialId = null,
            [FromQuery] MovementType? movementType = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50)
        {
            return Ok(await _mediator.Send(new GetInventoryMovementsQuery(
                labId, materialId, movementType, from, to, search, page, pageSize)));
        }

        [HttpGet("suppliers")]
        [ProducesResponseType(typeof(List<SupplierLookupDto>), 200)]
        public async Task<ActionResult<List<SupplierLookupDto>>> GetSuppliers([FromQuery] int labId)
        {
            return Ok(await _mediator.Send(new GetSuppliersListQuery(labId)));
        }

        [HttpPut("materials/{id}")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("materials.update")]
        public async Task<ActionResult<bool>> UpdateMaterial(int id, [FromBody] UpdateMaterialCommandData data)
        {
            data.MaterialID = id;
            return Ok(await _mediator.Send(new UpdateMaterialCommand(data)));
        }

        [HttpDelete("materials/{id}")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("materials.delete")]
        public async Task<ActionResult<bool>> DeleteMaterial(int id)
        {
            return Ok(await _mediator.Send(new DeleteMaterialCommand(id)));
        }
    }
}
