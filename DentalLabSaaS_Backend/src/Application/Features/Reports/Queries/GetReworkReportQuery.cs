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
    public record GetReworkReportQuery(
        int LabID,
        DateTime From,
        DateTime To,
        int? ClinicID = null,
        int? TechnicianID = null,
        string? Reason = null,
        string GroupBy = "reason") : IRequest<ReworkReportDto>;

    public class GetReworkReportQueryHandler : IRequestHandler<GetReworkReportQuery, ReworkReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICaseVisibilityService _caseVisibility;
        private readonly ICurrentUserService _currentUser;

        public GetReworkReportQueryHandler(
            IUnitOfWork unitOfWork,
            ICaseVisibilityService caseVisibility,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _caseVisibility = caseVisibility;
            _currentUser = currentUser;
        }

        public async Task<ReworkReportDto> Handle(GetReworkReportQuery request, CancellationToken cancellationToken)
        {
            var from = request.From.Date;
            var toExclusive = request.To.Date.AddDays(1);

            var visibleCaseIds = _caseVisibility.Apply(
                _unitOfWork.Repository<Case>().Query()
                    .Where(c => c.LabID == request.LabID && !c.IsDeleted))
                .Select(c => c.CaseID);

            var query = _unitOfWork.Repository<ReworkRequest>().Query()
                .Where(r => r.LabID == request.LabID &&
                            r.RequestDate >= from && r.RequestDate < toExclusive &&
                            visibleCaseIds.Contains(r.OriginalCaseID));

            if (request.ClinicID.HasValue)
                query = query.Where(r => r.OriginalCase.ClinicID == request.ClinicID.Value);
            if (request.TechnicianID.HasValue)
                query = query.Where(r => r.OriginalCase.CaseSteps.Any(s => s.TechnicianID == request.TechnicianID.Value));

            ReworkReason? reasonFilter = null;
            if (!string.IsNullOrWhiteSpace(request.Reason) &&
                Enum.TryParse<ReworkReason>(request.Reason, true, out var parsedReason))
            {
                reasonFilter = parsedReason;
            }
            if (reasonFilter.HasValue)
                query = query.Where(r => r.Reason == reasonFilter.Value);

            var items = await query
                .Select(r => new
                {
                    r.ReworkID,
                    r.OriginalCaseID,
                    CaseNumber = r.OriginalCase.CaseNumber,
                    ClinicName = r.OriginalCase.Clinic != null ? r.OriginalCase.Clinic.ClinicName : string.Empty,
                    TechnicianName = r.OriginalCase.CaseSteps
                        .Where(s => s.TechnicianID.HasValue)
                        .Select(s => s.Technician != null
                            ? (s.Technician.FirstName + " " + s.Technician.LastName).Trim()
                            : string.Empty)
                        .FirstOrDefault() ?? string.Empty,
                    ProductName = r.OriginalCase.CaseItems
                        .Select(i => i.Product != null ? i.Product.ProductName : string.Empty)
                        .FirstOrDefault() ?? string.Empty,
                    r.Reason,
                    r.FaultSide,
                    r.RequestDate,
                    r.Status,
                    r.ReworkCost,
                    r.IsCoveredByWarranty
                })
                .ToListAsync(cancellationToken);

            var canSeeFinancials = await _currentUser.HasPermissionAsync("reports.financial");

            var rows = items
                .OrderByDescending(r => r.RequestDate)
                .Select(r => new ReworkRowDto
                {
                    ReworkID = r.ReworkID,
                    CaseID = r.OriginalCaseID,
                    CaseNumber = r.CaseNumber,
                    ClinicName = r.ClinicName,
                    TechnicianName = r.TechnicianName,
                    Reason = r.Reason.ToString(),
                    FaultSide = r.FaultSide?.ToString() ?? string.Empty,
                    RequestDate = r.RequestDate,
                    Status = r.Status.ToString(),
                    ReworkCost = canSeeFinancials ? r.ReworkCost : 0,
                    IsCoveredByWarranty = r.IsCoveredByWarranty
                })
                .ToList();

            var groupKey = request.GroupBy.ToLowerInvariant();
            var grouped = items
                .GroupBy(r => groupKey switch
                {
                    "clinic" => r.ClinicName,
                    "technician" => r.TechnicianName,
                    "product" => r.ProductName,
                    _ => r.Reason.ToString()
                })
                .Select(g => new ReworkGroupRowDto
                {
                    GroupKey = string.IsNullOrWhiteSpace(g.Key) ? "-" : g.Key,
                    Count = g.Count(),
                    Cost = canSeeFinancials ? g.Sum(r => r.ReworkCost) : 0,
                    Share = items.Count > 0 ? Math.Round((double)g.Count() / items.Count * 100, 1) : 0
                })
                .OrderByDescending(g => g.Count)
                .ToList();

            var scopedCases = _caseVisibility.Apply(
                _unitOfWork.Repository<Case>().Query()
                    .Where(c => c.LabID == request.LabID && !c.IsDeleted &&
                                c.ReceivedDate >= from && c.ReceivedDate < toExclusive));
            var caseCount = await scopedCases.CountAsync(cancellationToken);

            return new ReworkReportDto
            {
                Kpis = new ReworkKpisDto
                {
                    TotalReworks = items.Count,
                    ReworkRate = caseCount > 0 ? Math.Round((double)items.Count / caseCount * 100, 1) : 0,
                    TotalCost = canSeeFinancials ? items.Sum(r => r.ReworkCost) : 0,
                    WarrantyCoveredCost = canSeeFinancials
                        ? items.Where(r => r.IsCoveredByWarranty).Sum(r => r.ReworkCost)
                        : 0,
                    PendingReworks = items.Count(r => r.Status == ReworkStatus.Pending)
                },
                Groups = grouped,
                Rows = rows
            };
        }
    }
}
