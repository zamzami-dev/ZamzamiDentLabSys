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
    /// Material movement and consumption over a period, with current stock and
    /// low-stock flags. Out and scrap movements are treated as consumption.
    /// </summary>
    public record GetInventoryUsageReportQuery(int LabID, DateTime From, DateTime To)
        : IRequest<InventoryUsageReportDto>;

    public class GetInventoryUsageReportQueryHandler
        : IRequestHandler<GetInventoryUsageReportQuery, InventoryUsageReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetInventoryUsageReportQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<InventoryUsageReportDto> Handle(
            GetInventoryUsageReportQuery request,
            CancellationToken cancellationToken)
        {
            var to = request.To.Date.AddDays(1);
            var movements = await _unitOfWork.Repository<InventoryMovement>().Query()
                .Where(m => m.LabID == request.LabID &&
                            m.MovementDate >= request.From.Date && m.MovementDate < to)
                .Select(m => new
                {
                    m.MaterialID,
                    MaterialName = m.Material != null ? m.Material.MaterialName : string.Empty,
                    Unit = m.Material != null ? m.Material.Unit : string.Empty,
                    CurrentQty = m.Material != null ? m.Material.QtyOnHand : 0m,
                    MinStockLevel = m.Material != null ? m.Material.MinStockLevel : 0m,
                    m.MovementType,
                    m.Qty,
                    m.UnitCost,
                    m.MovementDate
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var rows = movements
                .GroupBy(m => new { m.MaterialID, m.MaterialName, m.Unit, m.CurrentQty, m.MinStockLevel })
                .Select(g => new InventoryUsageRowDto
                {
                    MaterialID = g.Key.MaterialID,
                    MaterialName = g.Key.MaterialName,
                    Unit = g.Key.Unit,
                    InQty = Round(g.Where(m => m.MovementType == MovementType.IN).Sum(m => m.Qty)),
                    OutQty = Round(g.Where(m => m.MovementType == MovementType.OUT).Sum(m => m.Qty)),
                    ReturnQty = Round(g.Where(m => m.MovementType == MovementType.RETURN).Sum(m => m.Qty)),
                    ScrapQty = Round(g.Where(m => m.MovementType == MovementType.SCRAP).Sum(m => m.Qty)),
                    AdjustQty = Round(g.Where(m => m.MovementType == MovementType.ADJUST).Sum(m => m.Qty)),
                    ConsumptionCost = Math.Round(g
                        .Where(m => m.MovementType == MovementType.OUT || m.MovementType == MovementType.SCRAP)
                        .Sum(m => m.UnitCost * m.Qty), 2),
                    CurrentQty = Round(g.Key.CurrentQty),
                    MinStockLevel = Round(g.Key.MinStockLevel),
                    IsLow = g.Key.MinStockLevel > 0 && g.Key.CurrentQty <= g.Key.MinStockLevel
                })
                .OrderByDescending(r => r.ConsumptionCost)
                .ToList();

            var stock = await _unitOfWork.Repository<Material>().Query()
                .Where(m => m.LabID == request.LabID && !m.IsDeleted && m.IsActive)
                .Select(m => new { m.QtyOnHand, m.UnitCost, m.MinStockLevel })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var trend = movements
                .GroupBy(m => new { m.MovementDate.Year, m.MovementDate.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new InventoryUsageTrendDto
                {
                    Period = $"{g.Key.Year}-{g.Key.Month:00}",
                    ConsumptionCost = Math.Round(g
                        .Where(m => m.MovementType == MovementType.OUT || m.MovementType == MovementType.SCRAP)
                        .Sum(m => m.UnitCost * m.Qty), 2),
                    OutQty = Round(g
                        .Where(m => m.MovementType == MovementType.OUT || m.MovementType == MovementType.SCRAP)
                        .Sum(m => m.Qty))
                })
                .ToList();

            return new InventoryUsageReportDto
            {
                Kpis = new InventoryUsageKpisDto
                {
                    TotalConsumedCost = Math.Round(rows.Sum(r => r.ConsumptionCost), 2),
                    TotalInQty = Round(rows.Sum(r => r.InQty)),
                    TotalOutQty = Round(rows.Sum(r => r.OutQty + r.ScrapQty)),
                    MaterialsTracked = rows.Count,
                    LowStockCount = stock.Count(m => m.MinStockLevel > 0 && m.QtyOnHand <= m.MinStockLevel),
                    StockValue = Math.Round(stock.Sum(m => m.QtyOnHand * m.UnitCost), 2)
                },
                Rows = rows,
                Trend = trend
            };
        }

        private static decimal Round(decimal value) => Math.Round(value, 3);
    }
}
