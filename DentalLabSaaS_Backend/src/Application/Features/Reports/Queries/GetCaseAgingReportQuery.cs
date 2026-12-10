using Application.Common.Security;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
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
    public record GetCaseAgingReportQuery(
        int LabID,
        DateTime? From = null,
        DateTime? To = null,
        int? ClinicID = null,
        int? TechnicianID = null,
        string? Status = null,
        bool OverdueOnly = false) : IRequest<CaseAgingReportDto>;

    public class GetCaseAgingReportQueryHandler : IRequestHandler<GetCaseAgingReportQuery, CaseAgingReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;
        private readonly ICaseVisibilityService _caseVisibility;

        public GetCaseAgingReportQueryHandler(
            IUnitOfWork unitOfWork,
            IDateTimeService dateTime,
            ICaseVisibilityService caseVisibility)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
            _caseVisibility = caseVisibility;
        }

        public async Task<CaseAgingReportDto> Handle(GetCaseAgingReportQuery request, CancellationToken cancellationToken)
        {
            var today = _dateTime.Now.Date;

            var cases = _caseVisibility.Apply(
                _unitOfWork.Repository<Case>().Query()
                    .Where(c => c.LabID == request.LabID && !c.IsDeleted));

            if (request.From.HasValue)
                cases = cases.Where(c => c.ReceivedDate >= request.From.Value.Date);
            if (request.To.HasValue)
            {
                var toExclusive = request.To.Value.Date.AddDays(1);
                cases = cases.Where(c => c.ReceivedDate < toExclusive);
            }
            if (request.ClinicID.HasValue)
                cases = cases.Where(c => c.ClinicID == request.ClinicID.Value);
            if (request.TechnicianID.HasValue)
                cases = cases.Where(c => c.CaseSteps.Any(s => s.TechnicianID == request.TechnicianID.Value));

            CaseStatus? statusFilter = null;
            if (!string.IsNullOrWhiteSpace(request.Status) &&
                Enum.TryParse<CaseStatus>(request.Status, true, out var parsed))
            {
                statusFilter = parsed;
            }

            var openQuery = cases.Where(c => c.Status != CaseStatus.Delivered && c.Status != CaseStatus.Cancelled);
            if (statusFilter.HasValue)
                openQuery = openQuery.Where(c => c.Status == statusFilter.Value);

            var openRows = await openQuery
                .Select(c => new CaseAgingRowDto
                {
                    CaseID = c.CaseID,
                    CaseNumber = c.CaseNumber,
                    ClinicName = c.Clinic != null ? c.Clinic.ClinicName : string.Empty,
                    DentistName = c.Dentist != null
                        ? (c.Dentist.FirstName + " " + c.Dentist.LastName).Trim()
                        : string.Empty,
                    Status = c.Status.ToString(),
                    Priority = c.Priority.ToString(),
                    ReceivedDate = c.ReceivedDate,
                    DueDate = c.DueDate,
                    DeliveredDate = c.DeliveredDate,
                    CurrentStage = c.CaseSteps
                        .Where(s => s.Status != StepStatus.Done && s.Status != StepStatus.Skipped)
                        .OrderBy(s => s.SortOrder)
                        .Select(s => s.StageType.StageName)
                        .FirstOrDefault() ?? string.Empty,
                    CurrentTechnician = c.CaseSteps
                        .Where(s => s.Status != StepStatus.Done && s.Status != StepStatus.Skipped &&
                                    s.TechnicianID.HasValue)
                        .OrderBy(s => s.SortOrder)
                        .Select(s => s.Technician != null
                            ? (s.Technician.FirstName + " " + s.Technician.LastName).Trim()
                            : string.Empty)
                        .FirstOrDefault() ?? string.Empty
                })
                .ToListAsync(cancellationToken);

            foreach (var row in openRows)
            {
                row.DaysInPipeline = Math.Max(0, (today - row.ReceivedDate.Date).Days);
                row.DaysOverdue = Math.Max(0, (today - row.DueDate.Date).Days);
            }

            if (request.OverdueOnly)
                openRows = openRows.Where(r => r.DaysOverdue > 0).ToList();

            openRows = openRows
                .OrderByDescending(r => r.DaysOverdue)
                .ThenBy(r => r.DueDate)
                .ThenBy(r => r.CaseNumber)
                .ToList();

            var delivered = await cases
                .Where(c => c.Status == CaseStatus.Delivered && c.DeliveredDate.HasValue)
                .Select(c => new { c.DueDate, DeliveredDate = c.DeliveredDate!.Value })
                .ToListAsync(cancellationToken);

            var onTime = delivered.Count(d => d.DeliveredDate.Date <= d.DueDate.Date);

            var bucketKeys = new[] { "0to3", "4to7", "8to14", "15to30", "over30" };
            var buckets = bucketKeys.Select(key => new AgingBucketDto
            {
                Key = key,
                Count = openRows.Count(r => BucketKey(r.DaysInPipeline) == key)
            }).ToList();

            return new CaseAgingReportDto
            {
                Kpis = new CaseAgingKpisDto
                {
                    TotalCases = openRows.Count + delivered.Count,
                    Wip = openRows.Count,
                    Overdue = openRows.Count(r => r.DaysOverdue > 0),
                    DueToday = openRows.Count(r => r.DueDate.Date == today),
                    Delivered = delivered.Count,
                    AvgAgeDays = openRows.Count > 0 ? Math.Round(openRows.Average(r => r.DaysInPipeline), 1) : 0,
                    AvgOverdueDays = openRows.Count(r => r.DaysOverdue > 0) > 0
                        ? Math.Round(openRows.Where(r => r.DaysOverdue > 0).Average(r => r.DaysOverdue), 1)
                        : 0,
                    OnTimeRate = delivered.Count > 0
                        ? Math.Round((double)onTime / delivered.Count * 100, 1)
                        : 0
                },
                Buckets = buckets,
                Rows = openRows
            };
        }

        private static string BucketKey(int days) => days switch
        {
            <= 3 => "0to3",
            <= 7 => "4to7",
            <= 14 => "8to14",
            <= 30 => "15to30",
            _ => "over30"
        };
    }
}
