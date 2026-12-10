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

        [HttpGet("case-aging/{labId?}")]
        [Permission("reports.operations")]
        [ProducesResponseType(typeof(CaseAgingReportDto), 200)]
        public async Task<ActionResult<CaseAgingReportDto>> GetCaseAging(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] int? clinicId = null,
            [FromQuery] int? technicianId = null,
            [FromQuery] string? status = null,
            [FromQuery] bool overdueOnly = false,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(
                new GetCaseAgingReportQuery(id, from, to, clinicId, technicianId, status, overdueOnly)));
        }

        [HttpGet("ar-aging/{labId?}")]
        [Permission("reports.financial")]
        [ProducesResponseType(typeof(ArAgingReportDto), 200)]
        public async Task<ActionResult<ArAgingReportDto>> GetArAging(
            [FromQuery] DateTime? asOf = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetArAgingReportQuery(id, asOf)));
        }

        [HttpGet("rework/{labId?}")]
        [Permission("reports.operations")]
        [ProducesResponseType(typeof(ReworkReportDto), 200)]
        public async Task<ActionResult<ReworkReportDto>> GetRework(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] int? clinicId = null,
            [FromQuery] int? technicianId = null,
            [FromQuery] string? reason = null,
            [FromQuery] string groupBy = "reason",
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddMonths(-3)).Date;
            return Ok(await _mediator.Send(
                new GetReworkReportQuery(id, effectiveFrom, effectiveTo, clinicId, technicianId, reason, groupBy)));
        }

        [HttpGet("qc/{labId?}")]
        [Permission("reports.operations")]
        [ProducesResponseType(typeof(QcReportDto), 200)]
        public async Task<ActionResult<QcReportDto>> GetQc(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] int? technicianId = null,
            [FromQuery] string groupBy = "month",
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddDays(-30)).Date;
            return Ok(await _mediator.Send(new GetQcReportQuery(id, effectiveFrom, effectiveTo, technicianId, groupBy)));
        }

        [HttpGet("workload/{labId?}")]
        [Permission("reports.operations")]
        [ProducesResponseType(typeof(WorkloadReportDto), 200)]
        public async Task<ActionResult<WorkloadReportDto>> GetWorkload(
            [FromQuery] DateTime? asOf = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetWorkloadReportQuery(id, asOf)));
        }

        [HttpGet("ops-kpi/{labId?}")]
        [Permission("reports.operations")]
        [ProducesResponseType(typeof(OpsKpiReportDto), 200)]
        public async Task<ActionResult<OpsKpiReportDto>> GetOpsKpi(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] string groupBy = "month",
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddDays(-30)).Date;
            return Ok(await _mediator.Send(new GetOpsKpiReportQuery(id, effectiveFrom, effectiveTo, groupBy)));
        }

        // ---- P1 financial & operational reports ----

        [HttpGet("profitability/{labId?}")]
        [Permission("reports.financial")]
        [ProducesResponseType(typeof(ProfitabilityReportDto), 200)]
        public async Task<ActionResult<ProfitabilityReportDto>> GetProfitability(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] string groupBy = "case",
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddMonths(-3)).Date;
            return Ok(await _mediator.Send(
                new GetProfitabilityReportQuery(id, effectiveFrom, effectiveTo, groupBy)));
        }

        [HttpGet("obligations/{labId?}")]
        [Permission("reports.financial")]
        [ProducesResponseType(typeof(ObligationsReportDto), 200)]
        public async Task<ActionResult<ObligationsReportDto>> GetObligations(
            [FromQuery] DateTime? asOf = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetObligationsReportQuery(id, asOf)));
        }

        [HttpGet("inventory-usage/{labId?}")]
        [Permission("reports.view")]
        [ProducesResponseType(typeof(InventoryUsageReportDto), 200)]
        public async Task<ActionResult<InventoryUsageReportDto>> GetInventoryUsage(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddDays(-30)).Date;
            return Ok(await _mediator.Send(new GetInventoryUsageReportQuery(id, effectiveFrom, effectiveTo)));
        }

        [HttpGet("procurement/{labId?}")]
        [Permission("reports.financial")]
        [ProducesResponseType(typeof(ProcurementReportDto), 200)]
        public async Task<ActionResult<ProcurementReportDto>> GetProcurement(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddMonths(-3)).Date;
            return Ok(await _mediator.Send(new GetProcurementReportQuery(id, effectiveFrom, effectiveTo)));
        }

        [HttpGet("collections/{labId?}")]
        [Permission("reports.financial")]
        [ProducesResponseType(typeof(CollectionsReportDto), 200)]
        public async Task<ActionResult<CollectionsReportDto>> GetCollections(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddDays(-30)).Date;
            return Ok(await _mediator.Send(new GetCollectionsReportQuery(id, effectiveFrom, effectiveTo)));
        }

        [HttpGet("case-requests/{labId?}")]
        [Permission("reports.view")]
        [ProducesResponseType(typeof(CaseRequestsReportDto), 200)]
        public async Task<ActionResult<CaseRequestsReportDto>> GetCaseRequests(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddDays(-30)).Date;
            return Ok(await _mediator.Send(new GetCaseRequestsReportQuery(id, effectiveFrom, effectiveTo)));
        }

        [HttpGet("custody/{labId?}")]
        [Permission("reports.financial")]
        [ProducesResponseType(typeof(CustodyReportDto), 200)]
        public async Task<ActionResult<CustodyReportDto>> GetCustody(
            [FromQuery] DateTime? asOf = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetCustodyReportQuery(id, asOf)));
        }

        // ---- P2 compliance & audit reports ----

        [HttpGet("audit/{labId?}")]
        [Permission("reports.operations")]
        [ProducesResponseType(typeof(AuditReportDto), 200)]
        public async Task<ActionResult<AuditReportDto>> GetAudit(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] string? table = null,
            [FromQuery] string? action = null,
            [FromQuery] int? userId = null,
            [FromQuery] string? search = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddDays(-30)).Date;
            return Ok(await _mediator.Send(
                new GetAuditReportQuery(id, effectiveFrom, effectiveTo, table, action, userId, search)));
        }

        [HttpGet("user-activity/{labId?}")]
        [Permission("reports.operations")]
        [ProducesResponseType(typeof(UserActivityReportDto), 200)]
        public async Task<ActionResult<UserActivityReportDto>> GetUserActivity(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddDays(-30)).Date;
            return Ok(await _mediator.Send(
                new GetUserActivityReportQuery(id, effectiveFrom, effectiveTo)));
        }

        [HttpGet("notification-health/{labId?}")]
        [Permission("reports.operations")]
        [ProducesResponseType(typeof(NotificationHealthReportDto), 200)]
        public async Task<ActionResult<NotificationHealthReportDto>> GetNotificationHealth(int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetNotificationHealthReportQuery(id)));
        }

        [HttpGet("data-quality/{labId?}")]
        [Permission("reports.operations")]
        [ProducesResponseType(typeof(DataQualityReportDto), 200)]
        public async Task<ActionResult<DataQualityReportDto>> GetDataQuality(int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetDataQualityReportQuery(id)));
        }

        [HttpGet("salary-accrual/{labId?}")]
        [Permission("reports.financial")]
        [ProducesResponseType(typeof(SalaryAccrualReportDto), 200)]
        public async Task<ActionResult<SalaryAccrualReportDto>> GetSalaryAccrual(
            [FromQuery] int? year = null,
            [FromQuery] int? month = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetSalaryAccrualReportQuery(id, year, month)));
        }

        [HttpGet("warranty-impact/{labId?}")]
        [Permission("reports.financial")]
        [ProducesResponseType(typeof(WarrantyImpactReportDto), 200)]
        public async Task<ActionResult<WarrantyImpactReportDto>> GetWarrantyImpact(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            var effectiveTo = (to ?? DateTime.Today).Date;
            var effectiveFrom = (from ?? effectiveTo.AddMonths(-3)).Date;
            return Ok(await _mediator.Send(
                new GetWarrantyImpactReportQuery(id, effectiveFrom, effectiveTo)));
        }
    }
}
