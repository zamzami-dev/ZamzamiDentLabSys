using API.Filters;
using Application.DTOs;
using Application.Features.Roles;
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
    public class RolesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public RolesController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Permission("roles.view")]
        [ProducesResponseType(typeof(List<RoleDto>), 200)]
        public async Task<ActionResult<List<RoleDto>>> GetList()
        {
            return Ok(await _mediator.Send(new GetRolesListQuery()));
        }

        [HttpPost]
        [Permission("roles.create")]
        public async Task<ActionResult<int>> Create([FromBody] CreateRoleCommandData data)
        {
            return Ok(await _mediator.Send(new CreateRoleCommand(data)));
        }

        [HttpPut("{id:int}")]
        [Permission("roles.update")]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateRoleCommandData data)
        {
            data.RoleID = id;
            return Ok(await _mediator.Send(new UpdateRoleCommand(data)));
        }

        [HttpDelete("{id:int}")]
        [Permission("roles.delete")]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            return Ok(await _mediator.Send(new DeleteRoleCommand(id)));
        }
    }
}
