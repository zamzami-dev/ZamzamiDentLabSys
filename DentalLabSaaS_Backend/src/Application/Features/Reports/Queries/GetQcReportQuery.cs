using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reports.Queries
{
    public record GetQcReportQuery(
        int LabID,
        DateTime From,
        DateTime To,
        int? TechnicianID = null,
        string GroupBy = "month") : IRequest<QcReportDto>;

    public class GetQcReportQueryHandler : IRequestHandler<GetQcReportQuery, QcReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetQcReportQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<QcReportDto> Handle(GetQcReportQuery request, CancellationToken cancellationToken)
        {
            var from = request.From.Date;
            var toExclusive = request.To.Date.AddDays(1);

            var query = _unitOfWork.Repository<CaseStep>().Query()
                .Where(s => s.Case != null && s.Case.LabID == request.LabID && !s.Case.IsDeleted &&
                            s.Status == Domain.Enums.StepStatus.Done &&
                            s.QCPassed.HasValue &&
                            s.CompletedAt.HasValue &&
                            s.CompletedAt >= from && s.CompletedAt < toExclusive);

            var linkedType = _currentUser.LinkedEntityType;
            var linkedId = _currentUser.LinkedEntityId;
            if (linkedId.HasValue)
            {
                if (string.Equals(linkedType, "Technician", StringComparison.OrdinalIgnoreCase))
                    query = query.Where(s => s.TechnicianID == linkedId.Value);
                else if (string.Equals(linkedType, "Clinic", StringComparison.OrdinalIgnoreCase))
                    query = query.Where(s => s.Case!.ClinicID == linkedId.Value);
                else if (string.Equals(linkedType, "Dentist", StringComparison.OrdinalIgnoreCase))
                    query = query.Where(s => s.Case!.DentistID == linkedId.Value);
            }

            if (request.TechnicianID.HasValue)
                query = query.Where(s => s.TechnicianID == request.TechnicianID.Value);

            var steps = await query
                .Select(s => new
                {
                    s.StepID,
                    s.TechnicianID,
                    TechnicianName = s.Technician != null
                        ? (s.Technician.FirstName + " " + s.Technician.LastName).Trim()
                        : string.Empty,
                    s.QCPassed,
                    s.StartedAt,
                    CompletedAt = s.CompletedAt!.Value
                })
                .ToListAsync(cancellationToken);

            double DurationHours(DateTime? startedAt, DateTime completedAt) =>
                startedAt.HasValue && completedAt > startedAt.Value
                    ? (completedAt - startedAt.Value).TotalHours
                    : 0;

            var rows = steps
                .GroupBy(s => new { s.TechnicianID, s.TechnicianName })
                .Select(g =>
                {
                    var inspected = g.Count();
                    var passed = g.Count(s => s.QCPassed == true);
                    var failed = g.Count(s => s.QCPassed == false);
                    var durations = g.Select(s => DurationHours(s.StartedAt, s.CompletedAt)).Where(d => d > 0).ToList();
                    var lastFailure = g.Where(s => s.QCPassed == false).Select(s => (DateTime?)s.CompletedAt).Max();

                    return new QcTechnicianRowDto
                    {
                        TechnicianID = g.Key.TechnicianID,
                        TechnicianName = string.IsNullOrWhiteSpace(g.Key.TechnicianName)
                            ? "-"
                            : g.Key.TechnicianName,
                        Inspected = inspected,
                        Passed = passed,
                        Failed = failed,
                        PassRate = inspected > 0 ? Math.Round((double)passed / inspected * 100, 1) : 0,
                        AvgDurationHours = durations.Count > 0 ? Math.Round(durations.Average(), 1) : 0,
                        LastFailureAt = lastFailure
                    };
                })
                .OrderByDescending(r => r.Inspected)
                .ToList();

            var trend = steps
                .GroupBy(s => PeriodKey(s.CompletedAt, request.GroupBy))
                .Select(g =>
                {
                    var inspected = g.Count();
                    var passed = g.Count(s => s.QCPassed == true);
                    return new QcTrendDto
                    {
                        Period = g.Key,
                        Inspected = inspected,
                        Passed = passed,
                        Failed = g.Count(s => s.QCPassed == false),
                        PassRate = inspected > 0 ? Math.Round((double)passed / inspected * 100, 1) : 0
                    };
                })
                .OrderBy(t => t.Period)
                .ToList();

            var totalInspected = steps.Count;
            var totalPassed = steps.Count(s => s.QCPassed == true);
            var allDurations = steps
                .Select(s => DurationHours(s.StartedAt, s.CompletedAt))
                .Where(d => d > 0)
                .ToList();

            return new QcReportDto
            {
                Kpis = new QcKpisDto
                {
                    Inspected = totalInspected,
                    Passed = totalPassed,
                    Failed = steps.Count(s => s.QCPassed == false),
                    PassRate = totalInspected > 0
                        ? Math.Round((double)totalPassed / totalInspected * 100, 1)
                        : 0,
                    AvgDurationHours = allDurations.Count > 0 ? Math.Round(allDurations.Average(), 1) : 0
                },
                Rows = rows,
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
