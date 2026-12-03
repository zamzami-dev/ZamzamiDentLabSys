using API.Filters;
using Application.DTOs;
using Application.Features.Users;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "LabAdmin,SysAdmin")]
    public class UsersController : ControllerBase
    {
        private readonly IMediator _mediator;

        public UsersController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Permission("users.view")]
        [ProducesResponseType(typeof(List<UserListDto>), 200)]
        public async Task<ActionResult<List<UserListDto>>> GetList([FromQuery] string? search = null)
        {
            return Ok(await _mediator.Send(new GetUsersListQuery(search)));
        }

        [HttpPost]
        [Permission("users.create")]
        public async Task<ActionResult<int>> Create([FromBody] CreateUserCommandData data)
        {
            return Ok(await _mediator.Send(new CreateUserCommand(data)));
        }

        [HttpPut("{id:int}")]
        [Permission("users.update")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateUserCommandData data)
        {
            data.UserID = id;
            return Ok(await _mediator.Send(new UpdateUserCommand(data)));
        }

        [HttpDelete("{id:int}")]
        [Permission("users.delete")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteUserCommand(id)));
        }
    }
}
