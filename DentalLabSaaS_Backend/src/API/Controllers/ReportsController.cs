using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Reports.Queries;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public ReportsController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet("dashboard/{labId?}")]
        [Permission("dashboard.view")]
        [ProducesResponseType(typeof(DashboardReportDto), 200)]
        public async Task<ActionResult<DashboardReportDto>> GetDashboard(int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetDashboardReportQuery(id)));
        }

        [HttpGet("revenue/{labId?}")]
        [Permission("reports.financial")]
        [ProducesResponseType(typeof(List<RevenueReportDto>), 200)]
        public async Task<ActionResult<List<RevenueReportDto>>> GetRevenue(
            [FromQuery] DateTime from,
            [FromQuery] DateTime to,
            [FromQuery] string groupBy = "month",
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetRevenueReportQuery(id, from, to, groupBy)));
        }

        [HttpGet("clinic-ar/{labId?}")]
        [Permission("reports.financial")]
        [ProducesResponseType(typeof(List<ClinicARReportDto>), 200)]
        public async Task<ActionResult<List<ClinicARReportDto>>> GetClinicAR(int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetClinicARReportQuery(id)));
        }

        [HttpGet("technician-performance/{labId?}")]
        [Permission("reports.view")]
        [ProducesResponseType(typeof(List<TechnicianPerformanceDto>), 200)]
        public async Task<ActionResult<List<TechnicianPerformanceDto>>> GetTechnicianPerformance(int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetTechnicianPerformanceQuery(id)));
        }
    }
}
