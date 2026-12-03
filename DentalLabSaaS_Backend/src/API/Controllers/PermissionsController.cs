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
    public class PermissionsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PermissionsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Permission("roles.view")]
        [ProducesResponseType(typeof(List<PermissionGroupDto>), 200)]
        public async Task<ActionResult<List<PermissionGroupDto>>> GetCatalog()
        {
            return Ok(await _mediator.Send(new GetPermissionCatalogQuery()));
        }
    }
}
