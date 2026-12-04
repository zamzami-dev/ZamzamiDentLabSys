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
    public class VouchersController : ControllerBase
    {
        private readonly IMediator _mediator;

        public VouchersController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Permission("vouchers.view")]
        [ProducesResponseType(typeof(List<object>), 200)]
        public async Task<ActionResult> GetList()
        {
            return Ok(new List<object>());
        }

        [HttpPost]
        [Permission("vouchers.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create()
        {
            return Ok(0);
        }

        [HttpPost("{id}/post")]
        [Permission("vouchers.post")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Post(int id)
        {
            return Ok(true);
        }

        [HttpPost("{id}/cancel")]
        [Permission("vouchers.cancel")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Cancel(int id)
        {
            return Ok(true);
        }
    }
}