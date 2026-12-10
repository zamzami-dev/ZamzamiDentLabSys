using Application.Common.Security;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reports.Queries
{
    public record GetOpsKpiReportQuery(
        int LabID,
        DateTime From,
        DateTime To,
        string GroupBy = "month") : IRequest<OpsKpiReportDto>;

    public class GetOpsKpiReportQueryHandler : IRequestHandler<GetOpsKpiReportQuery, OpsKpiReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICaseVisibilityService _caseVisibility;
        private readonly ICurrentUserService _currentUser;

        public GetOpsKpiReportQueryHandler(
            IUnitOfWork unitOfWork,
            ICaseVisibilityService caseVisibility,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _caseVisibility = caseVisibility;
            _currentUser = currentUser;
        }

        public async Task<OpsKpiReportDto> Handle(GetOpsKpiReportQuery request, CancellationToken cancellationToken)
        {
            var from = request.From.Date;
            var toExclusive = request.To.Date.AddDays(1);

            var scopedCases = _caseVisibility.Apply(
                _unitOfWork.Repository<Case>().Query()
                    .Where(c => c.LabID == request.LabID && !c.IsDeleted &&
                                c.ReceivedDate >= from && c.ReceivedDate < toExclusive));

            var caseRows = await scopedCases
                .Select(c => new
                {
                    c.CaseID,
                    c.ReceivedDate,
                    c.DueDate,
                    c.DeliveredDate,
                    c.Status
                })
                .ToListAsync(cancellationToken);

            var delivered = caseRows.Where(c => c.DeliveredDate.HasValue).ToList();
            var onTime = delivered.Count(c => c.DeliveredDate!.Value.Date <= c.DueDate.Date);
            var wip = caseRows.Count(c => c.Status != CaseStatus.Delivered && c.Status != CaseStatus.Cancelled);
            var cancelled = caseRows.Count(c => c.Status == CaseStatus.Cancelled);

            var turnaroundDays = delivered
                .Select(c => Math.Max(0, (c.DeliveredDate!.Value.Date - c.ReceivedDate.Date).TotalDays))
                .ToList();

            var trend = caseRows
                .GroupBy(c => PeriodKey(c.ReceivedDate, request.GroupBy))
                .Select(g =>
                {
                    var groupDelivered = g.Where(c => c.DeliveredDate.HasValue).ToList();
                    var groupOnTime = groupDelivered.Count(c => c.DeliveredDate!.Value.Date <= c.DueDate.Date);
                    var groupTurnaround = groupDelivered
                        .Select(c => Math.Max(0, (c.DeliveredDate!.Value.Date - c.ReceivedDate.Date).TotalDays))
                        .ToList();

                    return new OpsKpiTrendDto
                    {
                        Period = g.Key,
                        Received = g.Count(),
                        Delivered = groupDelivered.Count,
                        OnTimeRate = groupDelivered.Count > 0
                            ? Math.Round((double)groupOnTime / groupDelivered.Count * 100, 1)
                            : 0,
                        AvgTurnaroundDays = groupTurnaround.Count > 0
                            ? Math.Round(groupTurnaround.Average(), 1)
                            : 0
                    };
                })
                .OrderBy(t => t.Period)
                .ToList();

            var visibleCaseIds = scopedCases.Select(c => c.CaseID);
            var reworkCount = await _unitOfWork.Repository<ReworkRequest>().Query()
                .CountAsync(r => r.LabID == request.LabID &&
                                 r.RequestDate >= from && r.RequestDate < toExclusive &&
                                 visibleCaseIds.Contains(r.OriginalCaseID), cancellationToken);

            var qcQuery = _unitOfWork.Repository<CaseStep>().Query()
                .Where(s => s.Case != null && s.Case.LabID == request.LabID && !s.Case.IsDeleted &&
                            s.Status == StepStatus.Done && s.QCPassed.HasValue &&
                            s.CompletedAt.HasValue &&
                            s.CompletedAt >= from && s.CompletedAt < toExclusive);

            var linkedType = _currentUser.LinkedEntityType;
            var linkedId = _currentUser.LinkedEntityId;
            if (linkedId.HasValue)
            {
                if (string.Equals(linkedType, "Technician", StringComparison.OrdinalIgnoreCase))
                    qcQuery = qcQuery.Where(s => s.TechnicianID == linkedId.Value);
                else if (string.Equals(linkedType, "Clinic", StringComparison.OrdinalIgnoreCase))
                    qcQuery = qcQuery.Where(s => s.Case!.ClinicID == linkedId.Value);
                else if (string.Equals(linkedType, "Dentist", StringComparison.OrdinalIgnoreCase))
                    qcQuery = qcQuery.Where(s => s.Case!.DentistID == linkedId.Value);
            }

            var qcInspected = await qcQuery.CountAsync(cancellationToken);
            var qcPassed = await qcQuery.CountAsync(s => s.QCPassed == true, cancellationToken);

            return new OpsKpiReportDto
            {
                From = from,
                To = request.To.Date,
                Received = caseRows.Count,
                Delivered = delivered.Count,
                Cancelled = cancelled,
                Wip = wip,
                OnTimeDelivered = onTime,
                LateDelivered = delivered.Count - onTime,
                OnTimeRate = delivered.Count > 0
                    ? Math.Round((double)onTime / delivered.Count * 100, 1)
                    : 0,
                AvgTurnaroundDays = turnaroundDays.Count > 0
                    ? Math.Round(turnaroundDays.Average(), 1)
                    : 0,
                ReworkRate = caseRows.Count > 0
                    ? Math.Round((double)reworkCount / caseRows.Count * 100, 1)
                    : 0,
                QcPassRate = qcInspected > 0
                    ? Math.Round((double)qcPassed / qcInspected * 100, 1)
                    : 0,
                CancellationRate = caseRows.Count > 0
                    ? Math.Round((double)cancelled / caseRows.Count * 100, 1)
                    : 0,
                Trend = trend
            };
        }

        private static string PeriodKey(DateTime date, string groupBy) => groupBy.ToLowerInvariant() switch
        {
            "day" => date.ToString("yyyy-MM-dd"),
            "week" => $"W{System.Globalization.ISOWeek.GetWeekOfYear(date):00}-{date.Year}",
            "year" => date.Year.ToString(),
            _ => date.ToString("yyyy-MM")
        };
    }
}
