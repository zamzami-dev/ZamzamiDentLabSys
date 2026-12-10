using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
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
    /// Warranty exposure: covered vs chargeable rework, cost absorbed under
    /// warranty and per-product policy performance over the selected period.
    /// </summary>
    public record GetWarrantyImpactReportQuery(int LabID, DateTime From, DateTime To)
        : IRequest<WarrantyImpactReportDto>;

    public class GetWarrantyImpactReportQueryHandler
        : IRequestHandler<GetWarrantyImpactReportQuery, WarrantyImpactReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetWarrantyImpactReportQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<WarrantyImpactReportDto> Handle(
            GetWarrantyImpactReportQuery request,
            CancellationToken cancellationToken)
        {
            var from = request.From.Date;
            var to = request.To.Date.AddDays(1);

            var policies = await _unitOfWork.Repository<WarrantyPolicy>().Query()
                .Where(p => p.LabID == request.LabID)
                .Select(p => new
                {
                    p.PolicyID,
                    p.ProductID,
                    ProductName = p.Product != null ? p.Product.ProductName : string.Empty,
                    p.WarrantyMonths,
                    p.CoverageDetails
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var reworks = await _unitOfWork.Repository<ReworkRequest>().Query()
                .Where(r => r.LabID == request.LabID &&
                            r.RequestDate >= from && r.RequestDate < to)
                .Select(r => new
                {
                    r.ReworkID,
                    r.OriginalCaseID,
                    r.RequestDate,
                    r.Reason,
                    r.FaultSide,
                    r.IsCoveredByWarranty,
                    r.ReworkCost,
                    r.Status,
                    CaseNumber = r.OriginalCase != null ? r.OriginalCase.CaseNumber : string.Empty,
                    ClinicName = r.OriginalCase != null && r.OriginalCase.Clinic != null
                        ? r.OriginalCase.Clinic.ClinicName
                        : string.Empty
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var caseIds = reworks.Select(r => r.OriginalCaseID).Distinct().ToList();
            var productsByCase = caseIds.Count == 0
                ? new Dictionary<int, (int ProductID, string ProductName)>()
                : (await _unitOfWork.Repository<CaseItem>().Query()
                    .Where(i => i.CaseID.HasValue && caseIds.Contains(i.CaseID.Value))
                    .Select(i => new
                    {
                        CaseID = i.CaseID!.Value,
                        i.ProductID,
                        ProductName = i.Product != null ? i.Product.ProductName : string.Empty
                    })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                    .GroupBy(i => i.CaseID)
                    .ToDictionary(g => g.Key, g => (g.First().ProductID, g.First().ProductName));

            var policyByProduct = policies
                .Where(p => p.ProductID.HasValue)
                .GroupBy(p => p.ProductID!.Value)
                .ToDictionary(g => g.Key, g => g.First());
            var defaultPolicy = policies.FirstOrDefault(p => !p.ProductID.HasValue);

            var rows = reworks
                .Select(r =>
                {
                    productsByCase.TryGetValue(r.OriginalCaseID, out var product);
                    var productId = product.ProductID == 0 ? (int?)null : product.ProductID;
                    var policy = productId.HasValue && policyByProduct.TryGetValue(productId.Value, out var matched)
                        ? matched
                        : defaultPolicy;
                    return new WarrantyReworkRowDto
                    {
                        ReworkID = r.ReworkID,
                        CaseNumber = r.CaseNumber,
                        ClinicName = r.ClinicName,
                        ProductName = product.ProductName,
                        RequestDate = r.RequestDate,
                        Reason = r.Reason.ToString(),
                        FaultSide = r.FaultSide?.ToString(),
                        IsCoveredByWarranty = r.IsCoveredByWarranty,
                        ReworkCost = Math.Round(r.ReworkCost, 2),
                        Status = r.Status.ToString(),
                        WarrantyMonths = policy?.WarrantyMonths
                    };
                })
                .OrderByDescending(r => r.RequestDate)
                .ToList();

            var policyRows = policies
                .Select(p =>
                {
                    var related = reworks
                        .Where(r => productsByCase.TryGetValue(r.OriginalCaseID, out var product) &&
                                    (p.ProductID.HasValue
                                        ? product.ProductID == p.ProductID.Value
                                        : !policyByProduct.ContainsKey(product.ProductID)))
                        .ToList();
                    return new WarrantyPolicyRowDto
                    {
                        PolicyID = p.PolicyID,
                        ProductID = p.ProductID,
                        ProductName = string.IsNullOrWhiteSpace(p.ProductName) ? "—" : p.ProductName,
                        WarrantyMonths = p.WarrantyMonths,
                        CoverageDetails = p.CoverageDetails,
                        ReworkCount = related.Count,
                        CoveredCount = related.Count(r => r.IsCoveredByWarranty),
                        CoveredCost = Math.Round(related.Where(r => r.IsCoveredByWarranty)
                            .Sum(r => r.ReworkCost), 2),
                        UncoveredCost = Math.Round(related.Where(r => !r.IsCoveredByWarranty)
                            .Sum(r => r.ReworkCost), 2)
                    };
                })
                .OrderByDescending(p => p.ReworkCount)
                .ThenByDescending(p => p.CoveredCost)
                .ToList();

            var covered = reworks.Where(r => r.IsCoveredByWarranty).ToList();
            var uncovered = reworks.Where(r => !r.IsCoveredByWarranty).ToList();

            var trend = reworks
                .GroupBy(r => r.RequestDate.ToString("yyyy-MM"))
                .OrderBy(g => g.Key)
                .Select(g => new WarrantyImpactTrendDto
                {
                    Period = g.Key,
                    Covered = g.Count(r => r.IsCoveredByWarranty),
                    Uncovered = g.Count(r => !r.IsCoveredByWarranty),
                    CoveredCost = Math.Round(g.Where(r => r.IsCoveredByWarranty)
                        .Sum(r => r.ReworkCost), 2)
                })
                .ToList();

            return new WarrantyImpactReportDto
            {
                From = from,
                To = to.AddDays(-1),
                Kpis = new WarrantyImpactKpisDto
                {
                    Policies = policies.Count,
                    CoveredReworks = covered.Count,
                    UncoveredReworks = uncovered.Count,
                    CoverageRate = reworks.Count > 0
                        ? Math.Round((double)covered.Count / reworks.Count * 100, 1)
                        : 0,
                    CoveredCost = Math.Round(covered.Sum(r => r.ReworkCost), 2),
                    UncoveredCost = Math.Round(uncovered.Sum(r => r.ReworkCost), 2),
                    TotalReworkCost = Math.Round(reworks.Sum(r => r.ReworkCost), 2),
                    AffectedCases = reworks.Select(r => r.OriginalCaseID).Distinct().Count()
                },
                Policies = policyRows,
                Trend = trend,
                Rows = rows
            };
        }
    }
}
