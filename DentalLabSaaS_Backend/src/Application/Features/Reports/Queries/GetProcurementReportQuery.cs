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
    /// Purchase orders and supplier performance: open and overdue orders,
    /// average lead time and outstanding payable per supplier.
    /// </summary>
    public record GetProcurementReportQuery(int LabID, DateTime From, DateTime To)
        : IRequest<ProcurementReportDto>;

    public class GetProcurementReportQueryHandler
        : IRequestHandler<GetProcurementReportQuery, ProcurementReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public GetProcurementReportQueryHandler(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<ProcurementReportDto> Handle(
            GetProcurementReportQuery request,
            CancellationToken cancellationToken)
        {
            var asOf = _dateTime.Now.Date;
            var to = request.To.Date.AddDays(1);

            var purchases = await _unitOfWork.Repository<Purchase>().Query()
                .Where(p => p.LabID == request.LabID && !p.IsDeleted &&
                            p.Status != PurchaseStatus.Cancelled &&
                            p.PurchaseDate >= request.From.Date && p.PurchaseDate < to)
                .Select(p => new
                {
                    p.PurchaseID,
                    p.PurchaseNumber,
                    p.SupplierID,
                    SupplierName = p.Supplier != null ? p.Supplier.SupplierName : string.Empty,
                    p.PurchaseDate,
                    p.DueDate,
                    Total = p.SubTotal + p.TaxAmount,
                    p.AmountPaid,
                    p.Status,
                    p.PaymentStatus,
                    p.ReceivedAt
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var rows = purchases
                .Select(p =>
                {
                    var balance = p.Total - p.AmountPaid;
                    var leadTime = p.ReceivedAt.HasValue
                        ? (int?)(p.ReceivedAt.Value.Date - p.PurchaseDate.Date).Days
                        : null;
                    var isOverdue = balance > 0 && p.DueDate.HasValue && p.DueDate.Value.Date < asOf;
                    return new ProcurementPurchaseRowDto
                    {
                        PurchaseID = p.PurchaseID,
                        PurchaseNumber = p.PurchaseNumber,
                        SupplierName = p.SupplierName,
                        PurchaseDate = p.PurchaseDate,
                        DueDate = p.DueDate,
                        TotalAmount = Math.Round(p.Total, 2),
                        AmountPaid = Math.Round(p.AmountPaid, 2),
                        Balance = Math.Round(balance, 2),
                        Status = p.Status.ToString(),
                        PaymentStatus = p.PaymentStatus.ToString(),
                        ReceivedAt = p.ReceivedAt,
                        LeadTimeDays = leadTime,
                        IsOverdue = isOverdue
                    };
                })
                .OrderByDescending(r => r.PurchaseDate)
                .ToList();

            var suppliers = purchases
                .GroupBy(p => new { p.SupplierID, p.SupplierName })
                .Select(g =>
                {
                    var leadTimes = g.Where(p => p.ReceivedAt.HasValue)
                        .Select(p => (p.ReceivedAt!.Value.Date - p.PurchaseDate.Date).Days)
                        .ToList();
                    return new ProcurementSupplierRowDto
                    {
                        SupplierID = g.Key.SupplierID,
                        SupplierName = g.Key.SupplierName,
                        PurchaseCount = g.Count(),
                        TotalAmount = Math.Round(g.Sum(p => p.Total), 2),
                        PaidAmount = Math.Round(g.Sum(p => p.AmountPaid), 2),
                        Outstanding = Math.Round(g.Sum(p => p.Total - p.AmountPaid), 2),
                        OpenCount = g.Count(p => p.Status == PurchaseStatus.Draft),
                        OverdueCount = g.Count(p => p.Total - p.AmountPaid > 0 &&
                                                    p.DueDate.HasValue &&
                                                    p.DueDate.Value.Date < asOf),
                        AvgLeadTimeDays = leadTimes.Count > 0 ? Math.Round(leadTimes.Average(), 1) : 0
                    };
                })
                .OrderByDescending(s => s.TotalAmount)
                .ToList();

            var trend = purchases
                .GroupBy(p => new { p.PurchaseDate.Year, p.PurchaseDate.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new ProcurementTrendDto
                {
                    Period = $"{g.Key.Year}-{g.Key.Month:00}",
                    TotalAmount = Math.Round(g.Sum(p => p.Total), 2),
                    Count = g.Count()
                })
                .ToList();

            var leadTimeValues = purchases
                .Where(p => p.ReceivedAt.HasValue)
                .Select(p => (p.ReceivedAt!.Value.Date - p.PurchaseDate.Date).Days)
                .ToList();

            return new ProcurementReportDto
            {
                Kpis = new ProcurementKpisDto
                {
                    PurchaseCount = purchases.Count,
                    TotalAmount = Math.Round(purchases.Sum(p => p.Total), 2),
                    PaidAmount = Math.Round(purchases.Sum(p => p.AmountPaid), 2),
                    Outstanding = Math.Round(purchases.Sum(p => p.Total - p.AmountPaid), 2),
                    OpenCount = purchases.Count(p => p.Status == PurchaseStatus.Draft),
                    OverdueCount = rows.Count(r => r.IsOverdue),
                    AvgLeadTimeDays = leadTimeValues.Count > 0
                        ? Math.Round(leadTimeValues.Average(), 1)
                        : 0
                },
                Suppliers = suppliers,
                Trend = trend,
                Rows = rows
            };
        }
    }
}
