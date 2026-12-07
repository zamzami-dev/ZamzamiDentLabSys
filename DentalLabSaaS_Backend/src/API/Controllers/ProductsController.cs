using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Products.Commands;
using Application.Features.Products.Queries;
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
    public class ProductsController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public ProductsController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("products.view")]
        [ProducesResponseType(typeof(List<ProductDto>), 200)]
        public async Task<ActionResult<List<ProductDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] string? search = null,
            [FromQuery] int? categoryId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var query = new GetProductsListQuery(id, search, categoryId);
            return Ok(await _mediator.Send(query));
        }

        [HttpPost]
        [Permission("products.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create([FromBody] CreateProductCommandData data)
        {
            var result = await _mediator.Send(new Application.Features.Products.Commands.CreateProductCommand(data));
            return Ok(result);
        }

        [HttpGet("categories")]
        [Permission("products.view")]
        [ProducesResponseType(typeof(List<ProductCategoryDto>), 200)]
        public async Task<ActionResult<List<ProductCategoryDto>>> GetCategories([FromQuery] int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetProductCategoriesQuery(id)));
        }

        [HttpPost("categories")]
        [Permission("products.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> CreateCategory([FromBody] CreateProductCategoryCommandData data)
        {
            return Ok(await _mediator.Send(new CreateProductCategoryCommand(data)));
        }

        [HttpPut("categories/{id}")]
        [Permission("products.update")]
        public async Task<ActionResult<bool>> UpdateCategory(int id, [FromBody] UpdateProductCategoryCommandData data)
        {
            data.CategoryID = id;
            return Ok(await _mediator.Send(new UpdateProductCategoryCommand(data)));
        }

        [HttpDelete("categories/{id}")]
        [Permission("products.delete")]
        public async Task<ActionResult<bool>> DeleteCategory(int id)
        {
            return Ok(await _mediator.Send(new DeleteProductCategoryCommand(id)));
        }

        [HttpGet("{id}/stages")]
        [Permission("products.view")]
        [ProducesResponseType(typeof(List<ProductStageDto>), 200)]
        public async Task<ActionResult<List<ProductStageDto>>> GetStages(int id)
        {
            return Ok(await _mediator.Send(new GetProductStagesQuery(id)));
        }

        [HttpPut("{id}/stages")]
        [Permission("products.update")]
        public async Task<ActionResult<bool>> SaveStages(int id, [FromBody] List<SaveProductStageItem> stages)
        {
            return Ok(await _mediator.Send(new SaveProductStagesCommand(id, stages)));
        }

        [HttpGet("{id}/materials")]
        [Permission("products.view")]
        [ProducesResponseType(typeof(List<ProductMaterialDto>), 200)]
        public async Task<ActionResult<List<ProductMaterialDto>>> GetMaterials(int id)
        {
            return Ok(await _mediator.Send(new GetProductMaterialsQuery(id)));
        }

        [HttpPost("{id}/materials")]
        [Permission("products.update")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> AddMaterial(int id, [FromBody] SaveProductMaterialCommandData data)
        {
            return Ok(await _mediator.Send(new AddProductMaterialCommand(id, data)));
        }

        [HttpPut("{id}/materials/{lineId}")]
        [Permission("products.update")]
        public async Task<ActionResult<bool>> UpdateMaterial(int id, int lineId, [FromBody] SaveProductMaterialCommandData data)
        {
            return Ok(await _mediator.Send(new UpdateProductMaterialCommand(id, lineId, data)));
        }

        [HttpDelete("{id}/materials/{lineId}")]
        [Permission("products.update")]
        public async Task<ActionResult<bool>> DeleteMaterial(int id, int lineId)
        {
            return Ok(await _mediator.Send(new DeleteProductMaterialCommand(id, lineId)));
        }

        [HttpPut("{id}")]
        [Permission("products.update")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateProductCommandData data)
        {
            data.ProductID = id;
            return Ok(await _mediator.Send(new UpdateProductCommand(data)));
        }

        [HttpDelete("{id}")]
        [Permission("products.delete")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteProductCommand(id)));
        }
    }
}
