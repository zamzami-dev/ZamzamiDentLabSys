using API.Filters;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class SalariesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SalariesController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Permission("salaries.view")]
        [ProducesResponseType(typeof(List<object>), 200)]
        public async Task<ActionResult> GetList()
        {
            return Ok(new List<object>());
        }

        [HttpPost]
        [Permission("salaries.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create()
        {
            return Ok(0);
        }
    }
}