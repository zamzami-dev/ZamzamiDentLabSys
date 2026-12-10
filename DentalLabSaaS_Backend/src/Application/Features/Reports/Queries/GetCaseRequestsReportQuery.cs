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
    /// <summary>
    /// Clinic case requests: throughput, response time, acceptance and conversion
    /// into lab cases.
    /// </summary>
    public record GetCaseRequestsReportQuery(int LabID, DateTime From, DateTime To)
        : IRequest<CaseRequestsReportDto>;

    public class GetCaseRequestsReportQueryHandler
        : IRequestHandler<GetCaseRequestsReportQuery, CaseRequestsReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetCaseRequestsReportQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<CaseRequestsReportDto> Handle(
            GetCaseRequestsReportQuery request,
            CancellationToken cancellationToken)
        {
            var to = request.To.Date.AddDays(1);
            var query = _unitOfWork.Repository<CaseRequest>().Query()
                .Where(r => r.LabID == request.LabID && !r.IsDeleted &&
                            r.SubmittedAt >= request.From.Date && r.SubmittedAt < to);

            var linkedId = _currentUser.LinkedEntityId;
            var linkedType = _currentUser.LinkedEntityType;
            if (linkedId.HasValue && string.Equals(linkedType, "Clinic", StringComparison.OrdinalIgnoreCase))
                query = query.Where(r => r.ClinicID == linkedId.Value);
            else if (linkedId.HasValue && string.Equals(linkedType, "Dentist", StringComparison.OrdinalIgnoreCase))
                query = query.Where(r => r.DentistID == linkedId.Value);
            else if (linkedId.HasValue && string.Equals(linkedType, "Technician", StringComparison.OrdinalIgnoreCase))
                query = query.Where(r => r.Case != null &&
                                         r.Case.CaseSteps.Any(s => s.TechnicianID == linkedId.Value));
            else if (linkedId.HasValue)
                query = query.Where(_ => false);

            var requests = await query
                .Select(r => new
                {
                    r.CaseRequestID,
                    r.RequestNumber,
                    ClinicName = r.Clinic != null ? r.Clinic.ClinicName : string.Empty,
                    DentistName = r.Dentist != null
                        ? (r.Dentist.FirstName + " " + r.Dentist.LastName).Trim()
                        : string.Empty,
                    r.SubmittedAt,
                    r.DueDate,
                    r.Status,
                    r.ReviewedAt,
                    r.CaseID,
                    CaseNumber = r.Case != null ? r.Case.CaseNumber : null,
                    r.RejectionReason
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var rows = requests
                .OrderByDescending(r => r.SubmittedAt)
                .Select(r => new CaseRequestRowDto
                {
                    CaseRequestID = r.CaseRequestID,
                    RequestNumber = r.RequestNumber,
                    ClinicName = r.ClinicName,
                    DentistName = r.DentistName,
                    SubmittedAt = r.SubmittedAt,
                    DueDate = r.DueDate,
                    Status = r.Status.ToString(),
                    ReviewedAt = r.ReviewedAt,
                    ResponseHours = r.ReviewedAt.HasValue
                        ? Math.Round((r.ReviewedAt.Value - r.SubmittedAt).TotalHours, 1)
                        : null,
                    Converted = r.CaseID.HasValue,
                    CaseNumber = r.CaseNumber,
                    RejectionReason = r.RejectionReason
                })
                .ToList();

            var reviewed = requests.Where(r => r.ReviewedAt.HasValue).ToList();
            var accepted = requests.Count(r => r.Status == CaseRequestStatus.Accepted);
            var rejected = requests.Count(r => r.Status == CaseRequestStatus.Rejected);
            var converted = requests.Count(r => r.CaseID.HasValue);

            var trend = requests
                .GroupBy(r => new { r.SubmittedAt.Year, r.SubmittedAt.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new CaseRequestTrendDto
                {
                    Period = $"{g.Key.Year}-{g.Key.Month:00}",
                    Submitted = g.Count(),
                    Accepted = g.Count(r => r.Status == CaseRequestStatus.Accepted),
                    Rejected = g.Count(r => r.Status == CaseRequestStatus.Rejected)
                })
                .ToList();

            return new CaseRequestsReportDto
            {
                Kpis = new CaseRequestsKpisDto
                {
                    TotalRequests = requests.Count,
                    Pending = requests.Count(r => r.Status == CaseRequestStatus.Submitted),
                    Accepted = accepted,
                    Rejected = rejected,
                    Cancelled = requests.Count(r => r.Status == CaseRequestStatus.Cancelled),
                    Converted = converted,
                    ConversionRate = requests.Count > 0
                        ? Math.Round((double)converted / requests.Count * 100, 1)
                        : 0,
                    AvgResponseHours = reviewed.Count > 0
                        ? Math.Round(reviewed.Average(r => (r.ReviewedAt!.Value - r.SubmittedAt).TotalHours), 1)
                        : 0
                },
                Trend = trend,
                Rows = rows
            };
        }
    }
}
