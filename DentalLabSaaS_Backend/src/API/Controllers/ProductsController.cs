using Application.DTOs;
using Application.Features.Products.Commands;
using Application.Features.Products.Queries;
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
    public class ProductsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ProductsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<ProductDto>), 200)]
        public async Task<ActionResult<List<ProductDto>>> GetList(
            [FromQuery] int labId, 
            [FromQuery] string? search = null, 
            [FromQuery] int? categoryId = null)
        {
            var query = new GetProductsListQuery(labId, search, categoryId);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "LabAdmin")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> Create([FromBody] CreateProductCommandData data)
        {
            var command = new Application.Features.Products.Commands.CreateProductCommand(data);
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetList), new { labId = result }, result);
        }

        [HttpGet("categories")]
        [ProducesResponseType(typeof(List<ProductCategoryDto>), 200)]
        public async Task<ActionResult<List<ProductCategoryDto>>> GetCategories([FromQuery] int labId)
        {
            return Ok(await _mediator.Send(new GetProductCategoriesQuery(labId)));
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "LabAdmin")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateProductCommandData data)
        {
            data.ProductID = id;
            return Ok(await _mediator.Send(new UpdateProductCommand(data)));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "LabAdmin")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteProductCommand(id)));
        }
    }
}