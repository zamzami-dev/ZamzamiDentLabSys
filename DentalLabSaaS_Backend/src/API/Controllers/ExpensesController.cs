using API.Filters;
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
    public class ExpensesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ExpensesController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("categories")]
        [Permission("expenses.view")]
        [ProducesResponseType(typeof(List<object>), 200)]
        public async Task<ActionResult> GetCategories()
        {
            return Ok(new List<object>());
        }

        [HttpGet]
        [Permission("expenses.view")]
        [ProducesResponseType(typeof(List<object>), 200)]
        public async Task<ActionResult> GetList()
        {
            return Ok(new List<object>());
        }

        [HttpPost]
        [Permission("expenses.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create()
        {
            return Ok(0);
        }
    }
}