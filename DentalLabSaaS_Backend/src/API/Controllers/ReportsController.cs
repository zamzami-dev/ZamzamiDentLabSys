using Application.DTOs;
using Application.Features.Reports.Queries;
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

        public ReportsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("dashboard/{labId}")]
        [ProducesResponseType(typeof(DashboardReportDto), 200)]
        public async Task<ActionResult<DashboardReportDto>> GetDashboard(int labId)
        {
            var query = new GetDashboardReportQuery(labId);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("revenue/{labId}")]
        [ProducesResponseType(typeof(List<RevenueReportDto>), 200)]
        public async Task<ActionResult<List<RevenueReportDto>>> GetRevenue(
            int labId, 
            [FromQuery] DateTime from, 
            [FromQuery] DateTime to, 
            [FromQuery] string groupBy = "month")
        {
            var query = new GetRevenueReportQuery(labId, from, to, groupBy);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("clinic-ar/{labId}")]
        [ProducesResponseType(typeof(List<ClinicARReportDto>), 200)]
        public async Task<ActionResult<List<ClinicARReportDto>>> GetClinicAR(int labId)
        {
            var query = new GetClinicARReportQuery(labId);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("technician-performance/{labId}")]
        [ProducesResponseType(typeof(List<TechnicianPerformanceDto>), 200)]
        public async Task<ActionResult<List<TechnicianPerformanceDto>>> GetTechnicianPerformance(int labId)
        {
            var query = new GetTechnicianPerformanceQuery(labId);
            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}