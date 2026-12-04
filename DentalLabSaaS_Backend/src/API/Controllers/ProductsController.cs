using API.Filters;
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
        [Permission("products.view")]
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
        [Permission("products.create")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> Create([FromBody] CreateProductCommandData data)
        {
            var command = new Application.Features.Products.Commands.CreateProductCommand(data);
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetList), new { labId = result }, result);
        }

        [HttpGet("categories")]
        [Permission("products.view")]
        [ProducesResponseType(typeof(List<ProductCategoryDto>), 200)]
        public async Task<ActionResult<List<ProductCategoryDto>>> GetCategories([FromQuery] int labId)
        {
            return Ok(await _mediator.Send(new GetProductCategoriesQuery(labId)));
        }

        [HttpPost("categories")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("products.create")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> CreateCategory([FromBody] CreateProductCategoryCommandData data)
        {
            return Ok(await _mediator.Send(new CreateProductCategoryCommand(data)));
        }

        [HttpPut("categories/{id}")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("products.update")]
        public async Task<ActionResult<bool>> UpdateCategory(int id, [FromBody] UpdateProductCategoryCommandData data)
        {
            data.CategoryID = id;
            return Ok(await _mediator.Send(new UpdateProductCategoryCommand(data)));
        }

        [HttpDelete("categories/{id}")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("products.delete")]
        public async Task<ActionResult<bool>> DeleteCategory(int id)
        {
            return Ok(await _mediator.Send(new DeleteProductCategoryCommand(id)));
        }

        [HttpGet("{id}/materials")]
        [Permission("products.view")]
        [ProducesResponseType(typeof(List<ProductMaterialDto>), 200)]
        public async Task<ActionResult<List<ProductMaterialDto>>> GetMaterials(int id)
        {
            return Ok(await _mediator.Send(new GetProductMaterialsQuery(id)));
        }

        [HttpPost("{id}/materials")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("products.update")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> AddMaterial(int id, [FromBody] SaveProductMaterialCommandData data)
        {
            return Ok(await _mediator.Send(new AddProductMaterialCommand(id, data)));
        }

        [HttpPut("{id}/materials/{lineId}")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("products.update")]
        public async Task<ActionResult<bool>> UpdateMaterial(int id, int lineId, [FromBody] SaveProductMaterialCommandData data)
        {
            return Ok(await _mediator.Send(new UpdateProductMaterialCommand(id, lineId, data)));
        }

        [HttpDelete("{id}/materials/{lineId}")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("products.update")]
        public async Task<ActionResult<bool>> DeleteMaterial(int id, int lineId)
        {
            return Ok(await _mediator.Send(new DeleteProductMaterialCommand(id, lineId)));
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("products.update")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateProductCommandData data)
        {
            data.ProductID = id;
            return Ok(await _mediator.Send(new UpdateProductCommand(data)));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "LabAdmin")]
        [Permission("products.delete")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteProductCommand(id)));
        }
    }
}
