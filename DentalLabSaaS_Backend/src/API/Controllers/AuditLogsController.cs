using API.Filters;
using Application.Features.AuditLogs;
using Application.Features.Cases.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    /// <summary>
    /// Read-only access to the tenant audit trail. No create/update/delete
    /// endpoints are exposed; records are appended atomically with data changes.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AuditLogsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public AuditLogsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Permission("audit.view")]
        [ProducesResponseType(typeof(PaginatedList<AuditLogDto>), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        public async Task<ActionResult<PaginatedList<AuditLogDto>>> GetList([FromQuery] GetAuditLogsQuery query)
        {
            return Ok(await _mediator.Send(query));
        }

        [HttpGet("{id:long}")]
        [Permission("audit.view")]
        [ProducesResponseType(typeof(AuditLogDto), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<AuditLogDto>> GetById(long id)
        {
            var result = await _mediator.Send(new GetAuditLogDetailQuery(id));
            return result == null ? NotFound() : Ok(result);
        }
    }
}
