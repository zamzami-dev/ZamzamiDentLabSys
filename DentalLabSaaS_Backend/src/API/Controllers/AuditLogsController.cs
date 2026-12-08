using API.Filters;
using Application.DTOs;
using Application.Features.AuditLogs.Queries;
using Application.Features.Cases.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace API.Controllers
{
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
        [Permission("auditLogs.view")]
        [ProducesResponseType(typeof(PaginatedList<AuditLogDto>), 200)]
        public async Task<ActionResult<PaginatedList<AuditLogDto>>> GetList(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 25,
            [FromQuery] string? search = null,
            [FromQuery] string? tableName = null)
        {
            var result = await _mediator.Send(
                new GetAuditLogsListQuery(page, pageSize, search, tableName));
            return Ok(result);
        }
    }
}
