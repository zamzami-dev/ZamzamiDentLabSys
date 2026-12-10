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
    public record GetWorkloadReportQuery(int LabID, DateTime? AsOf = null) : IRequest<WorkloadReportDto>;

    public class GetWorkloadReportQueryHandler : IRequestHandler<GetWorkloadReportQuery, WorkloadReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;
        private readonly ICurrentUserService _currentUser;

        public GetWorkloadReportQueryHandler(
            IUnitOfWork unitOfWork,
            IDateTimeService dateTime,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
            _currentUser = currentUser;
        }

        public async Task<WorkloadReportDto> Handle(GetWorkloadReportQuery request, CancellationToken cancellationToken)
        {
            var today = (request.AsOf ?? _dateTime.Now).Date;

            var technicians = await _unitOfWork.Repository<Technician>().Query()
                .Where(t => t.LabID == request.LabID && !t.IsDeleted && t.IsActive)
                .Select(t => new { t.TechnicianID, t.FirstName, t.LastName, t.Specialization, t.DailyCapacity })
                .ToListAsync(cancellationToken);

            var linkedType = _currentUser.LinkedEntityType;
            var linkedId = _currentUser.LinkedEntityId;
            if (linkedId.HasValue && string.Equals(linkedType, "Technician", StringComparison.OrdinalIgnoreCase))
                technicians = technicians.Where(t => t.TechnicianID == linkedId.Value).ToList();

            var openSteps = await _unitOfWork.Repository<CaseStep>().Query()
                .Where(s => s.TechnicianID.HasValue &&
                            s.Status != StepStatus.Done && s.Status != StepStatus.Skipped &&
                            s.Case != null && s.Case.LabID == request.LabID && !s.Case.IsDeleted &&
                            s.Case.Status != CaseStatus.Delivered && s.Case.Status != CaseStatus.Cancelled)
                .Select(s => new OpenStepInfo
                {
                    TechnicianID = s.TechnicianID!.Value,
                    StartedAt = s.StartedAt,
                    CreatedAt = s.CreatedAt,
                    DueDate = s.Case!.DueDate
                })
                .ToListAsync(cancellationToken);

            var stepsByTechnician = openSteps
                .GroupBy(s => s.TechnicianID)
                .ToDictionary(g => g.Key, g => g.ToList());

            var rows = technicians.Select(t =>
            {
                var steps = stepsByTechnician.TryGetValue(t.TechnicianID, out var list)
                    ? list
                    : new List<OpenStepInfo>();

                var openDays = steps
                    .Select(s => Math.Max(0, (today - (s.StartedAt ?? s.CreatedAt).Date).Days))
                    .ToList();

                var capacity = t.DailyCapacity > 0 ? t.DailyCapacity : 8;

                return new WorkloadRowDto
                {
                    TechnicianID = t.TechnicianID,
                    TechnicianName = $"{t.FirstName} {t.LastName}".Trim(),
                    Specialization = t.Specialization ?? string.Empty,
                    DailyCapacity = capacity,
                    OpenSteps = steps.Count,
                    OverdueSteps = steps.Count(s => s.DueDate.Date < today),
                    DueToday = steps.Count(s => s.DueDate.Date == today),
                    AvgOpenDays = openDays.Count > 0 ? Math.Round(openDays.Average(), 1) : 0,
                    OldestOpenDays = openDays.Count > 0 ? openDays.Max() : 0,
                    Utilization = Math.Round((double)steps.Count / capacity * 100, 1)
                };
            })
            .OrderByDescending(r => r.OpenSteps)
            .ThenBy(r => r.TechnicianName)
            .ToList();

            return new WorkloadReportDto
            {
                TotalOpenSteps = rows.Sum(r => r.OpenSteps),
                TotalOverdueSteps = rows.Sum(r => r.OverdueSteps),
                Rows = rows
            };
        }
    }

    public class OpenStepInfo
    {
        public int TechnicianID { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime DueDate { get; set; }
    }
}
