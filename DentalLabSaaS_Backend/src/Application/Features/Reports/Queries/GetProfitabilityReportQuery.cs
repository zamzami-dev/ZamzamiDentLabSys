using Application.Common.Security;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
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
    /// Case / product / clinic profitability. Material cost comes from inventory
    /// movements linked to cases and labor cost from stage-log snapshots.
    /// </summary>
    public record GetProfitabilityReportQuery(int LabID, DateTime From, DateTime To, string GroupBy = "case")
        : IRequest<ProfitabilityReportDto>;

    public class GetProfitabilityReportQueryHandler
        : IRequestHandler<GetProfitabilityReportQuery, ProfitabilityReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICaseVisibilityService _visibility;

        public GetProfitabilityReportQueryHandler(IUnitOfWork unitOfWork, ICaseVisibilityService visibility)
        {
            _unitOfWork = unitOfWork;
            _visibility = visibility;
        }

        public async Task<ProfitabilityReportDto> Handle(
            GetProfitabilityReportQuery request,
            CancellationToken cancellationToken)
        {
            var to = request.To.Date.AddDays(1);
            var query = _unitOfWork.Repository<Case>().Query()
                .Where(c => c.LabID == request.LabID && !c.IsDeleted &&
                            c.Status != CaseStatus.Cancelled &&
                            c.ReceivedDate >= request.From.Date && c.ReceivedDate < to);

            query = _visibility.Apply(query);

            var cases = await query
                .Select(c => new CaseRow
                {
                    CaseID = c.CaseID,
                    CaseNumber = c.CaseNumber,
                    Status = c.Status,
                    ReceivedDate = c.ReceivedDate,
                    DueDate = c.DueDate,
                    TotalPrice = c.TotalPrice,
                    ClinicName = c.Clinic != null ? c.Clinic.ClinicName : string.Empty,
                    DentistName = c.Dentist != null
                        ? (c.Dentist.FirstName + " " + c.Dentist.LastName).Trim()
                        : string.Empty,
                    Items = c.CaseItems.Select(i => new ItemRow
                    {
                        ProductID = i.ProductID,
                        ProductName = i.Product != null ? i.Product.ProductName : string.Empty,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice
                    }).ToList()
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var caseIds = cases.Select(c => c.CaseID).ToList();

            var materialCosts = caseIds.Count == 0
                ? new Dictionary<int, decimal>()
                : (await _unitOfWork.Repository<InventoryMovement>().Query()
                    .Where(m => m.LabID == request.LabID && m.CaseID != null &&
                                caseIds.Contains(m.CaseID.Value) &&
                                (m.MovementType == MovementType.OUT || m.MovementType == MovementType.SCRAP))
                    .Select(m => new { CaseID = m.CaseID!.Value, Cost = m.UnitCost * m.Qty })
                    .ToListAsync(cancellationToken))
                    .GroupBy(m => m.CaseID)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Cost));

            var laborCosts = caseIds.Count == 0
                ? new Dictionary<int, decimal>()
                : (await _unitOfWork.Repository<CaseStageLog>().Query()
                    .Where(l => l.LabID == request.LabID && caseIds.Contains(l.CaseID))
                    .Select(l => new
                    {
                        l.CaseID,
                        Cost = l.FinalAmount > 0 ? l.FinalAmount : l.CalculatedAmount
                    })
                    .ToListAsync(cancellationToken))
                    .GroupBy(l => l.CaseID)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Cost));

            var perCase = new List<CaseProfitRow>();
            foreach (var c in cases)
            {
                var itemsRevenue = c.Items.Sum(i => i.Quantity * i.UnitPrice);
                perCase.Add(new CaseProfitRow
                {
                    Case = c,
                    Revenue = c.TotalPrice > 0 ? c.TotalPrice : itemsRevenue,
                    MaterialCost = materialCosts.TryGetValue(c.CaseID, out var m) ? m : 0m,
                    LaborCost = laborCosts.TryGetValue(c.CaseID, out var l) ? l : 0m
                });
            }

            var rows = perCase
                .OrderByDescending(r => r.Profit)
                .Select(r => new CaseProfitReportDto
                {
                    CaseID = r.Case.CaseID,
                    CaseNumber = r.Case.CaseNumber,
                    ClinicName = r.Case.ClinicName,
                    DentistName = r.Case.DentistName,
                    Status = r.Case.Status.ToString(),
                    ReceivedDate = r.Case.ReceivedDate,
                    DueDate = r.Case.DueDate,
                    TotalPrice = Math.Round(r.Revenue, 2),
                    MaterialCost = Math.Round(r.MaterialCost, 2),
                    LaborCost = Math.Round(r.LaborCost, 2),
                    TotalCost = Math.Round(r.TotalCost, 2),
                    ProfitMargin = (decimal)r.Margin
                })
                .ToList();

            var revenueTotal = perCase.Sum(r => r.Revenue);
            var materialTotal = perCase.Sum(r => r.MaterialCost);
            var laborTotal = perCase.Sum(r => r.LaborCost);
            var costTotal = materialTotal + laborTotal;

            return new ProfitabilityReportDto
            {
                Kpis = new ProfitabilityKpisDto
                {
                    CaseCount = perCase.Count,
                    Revenue = Math.Round(revenueTotal, 2),
                    MaterialCost = Math.Round(materialTotal, 2),
                    LaborCost = Math.Round(laborTotal, 2),
                    TotalCost = Math.Round(costTotal, 2),
                    Profit = Math.Round(revenueTotal - costTotal, 2),
                    Margin = Margin(revenueTotal, revenueTotal - costTotal)
                },
                Groups = BuildGroups(perCase, request.GroupBy),
                Rows = rows
            };
        }

        private static List<ProfitabilityGroupRowDto> BuildGroups(List<CaseProfitRow> rows, string? groupBy)
        {
            switch ((groupBy ?? "case").ToLowerInvariant())
            {
                case "clinic":
                    return rows
                        .GroupBy(r => string.IsNullOrWhiteSpace(r.Case.ClinicName) ? "—" : r.Case.ClinicName)
                        .Select(ToGroup)
                        .OrderByDescending(g => g.Profit)
                        .ToList();

                case "product":
                    var allocations = new List<CaseProfitRow>();
                    foreach (var r in rows)
                    {
                        var itemsRevenue = r.Case.Items.Sum(i => i.Quantity * i.UnitPrice);
                        var basis = itemsRevenue > 0 ? itemsRevenue : r.Revenue;
                        foreach (var item in r.Case.Items)
                        {
                            var itemRevenue = item.Quantity * item.UnitPrice;
                            var share = basis > 0 ? (double)(itemRevenue / basis) : 0d;
                            allocations.Add(new CaseProfitRow
                            {
                                Case = r.Case,
                                Key = string.IsNullOrWhiteSpace(item.ProductName) ? "—" : item.ProductName,
                                Revenue = itemRevenue,
                                MaterialCost = r.MaterialCost * (decimal)share,
                                LaborCost = r.LaborCost * (decimal)share
                            });
                        }
                    }
                    return allocations
                        .GroupBy(a => a.Key!)
                        .Select(ToGroup)
                        .OrderByDescending(g => g.Revenue)
                        .ToList();

                default:
                    return rows
                        .GroupBy(r => r.Case.CaseNumber)
                        .Select(ToGroup)
                        .OrderByDescending(g => g.Profit)
                        .ToList();
            }
        }

        private static ProfitabilityGroupRowDto ToGroup(IGrouping<string, CaseProfitRow> group)
        {
            var revenue = group.Sum(r => r.Revenue);
            var material = group.Sum(r => r.MaterialCost);
            var labor = group.Sum(r => r.LaborCost);
            var cost = material + labor;
            return new ProfitabilityGroupRowDto
            {
                GroupKey = group.Key,
                CaseCount = group.Select(r => r.Case.CaseID).Distinct().Count(),
                Revenue = Math.Round(revenue, 2),
                MaterialCost = Math.Round(material, 2),
                LaborCost = Math.Round(labor, 2),
                TotalCost = Math.Round(cost, 2),
                Profit = Math.Round(revenue - cost, 2),
                Margin = Margin(revenue, revenue - cost)
            };
        }

        private static double Margin(decimal revenue, decimal profit) =>
            revenue > 0 ? Math.Round((double)(profit / revenue) * 100, 1) : 0;

        private sealed class CaseRow
        {
            public int CaseID { get; set; }
            public string CaseNumber { get; set; } = string.Empty;
            public CaseStatus Status { get; set; }
            public DateTime ReceivedDate { get; set; }
            public DateTime DueDate { get; set; }
            public decimal TotalPrice { get; set; }
            public string ClinicName { get; set; } = string.Empty;
            public string DentistName { get; set; } = string.Empty;
            public List<ItemRow> Items { get; set; } = new();
        }

        private sealed class ItemRow
        {
            public int ProductID { get; set; }
            public string ProductName { get; set; } = string.Empty;
            public byte Quantity { get; set; }
            public decimal UnitPrice { get; set; }
        }

        private sealed class CaseProfitRow
        {
            public CaseRow Case { get; set; } = null!;
            public string? Key { get; set; }
            public decimal Revenue { get; set; }
            public decimal MaterialCost { get; set; }
            public decimal LaborCost { get; set; }
            public decimal TotalCost => MaterialCost + LaborCost;
            public decimal Profit => Revenue - TotalCost;
            public double Margin => Revenue > 0
                ? Math.Round((double)((Revenue - TotalCost) / Revenue) * 100, 1)
                : 0;
        }
    }
}
