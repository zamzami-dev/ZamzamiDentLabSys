using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reports.Queries
{
    public record GetDashboardReportQuery(int LabID) : IRequest<DashboardReportDto>;

    public class GetDashboardReportQueryHandler : IRequestHandler<GetDashboardReportQuery, DashboardReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public GetDashboardReportQueryHandler(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<DashboardReportDto> Handle(GetDashboardReportQuery request, CancellationToken cancellationToken)
        {
            var today = _dateTime.Now.Date;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            var cases = (await _unitOfWork.Cases.GetByLabAsync(request.LabID))
                .Where(c => !c.IsDeleted).ToList();

            var invoices = (await _unitOfWork.Invoices.GetByLabAsync(request.LabID))
                .Where(i => !i.IsDeleted).ToList();

            var materials = (await _unitOfWork.Materials.GetByLabAsync(request.LabID))
                .Where(m => !m.IsDeleted).ToList();

            var alerts = (await _unitOfWork.Repository<StockAlert>()
                .FindAsync(a => a.LabID == request.LabID && !a.IsResolved)).ToList();

            return new DashboardReportDto
            {
                TotalCases = cases.Count,
                NewCasesToday = cases.Count(c => c.ReceivedDate.Date == today),
                CompletedCasesToday = cases.Count(c => c.DeliveredDate?.Date == today),
                PendingCases = cases.Count(c => c.Status == CaseStatus.Received),
                InProgressCases = cases.Count(c => c.Status == CaseStatus.InProgress || c.Status == CaseStatus.QC),
                ReadyCases = cases.Count(c => c.Status == CaseStatus.Ready),
                OverdueCases = cases.Count(c => c.DueDate < today && c.Status != CaseStatus.Delivered && c.Status != CaseStatus.Cancelled),
                TodayRevenue = cases.Where(c => c.DeliveredDate?.Date == today).Sum(c => c.TotalPrice),
                MonthRevenue = cases.Where(c => c.DeliveredDate >= monthStart).Sum(c => c.TotalPrice),
                OutstandingBalance = invoices.Sum(i => i.Balance),
                TotalInventoryValue = materials.Sum(m => m.QtyOnHand * m.UnitCost),
                LowStockCount = materials.Count(m => m.QtyOnHand < m.MinStockLevel),
                RecentCases = cases.OrderByDescending(c => c.CreatedAt).Take(5)
                    .Select(c => new CaseListDto
                    {
                        CaseID = c.CaseID,
                        CaseNumber = c.CaseNumber,
                        ClinicName = c.Clinic?.ClinicName ?? "",
                        Status = c.Status.ToString(),
                        Priority = c.Priority.ToString(),
                        DueDate = c.DueDate,
                        ItemCount = c.CaseItems?.Count ?? 0,
                        TotalPrice = c.TotalPrice
                    }).ToList(),
                OverdueInvoices = invoices.Where(i => i.Status == InvoiceStatus.Overdue).Take(5)
                    .Select(i => new InvoiceListDto
                    {
                        InvoiceID = i.InvoiceID,
                        InvoiceNumber = i.InvoiceNumber,
                        ClinicName = i.Clinic?.ClinicName ?? "",
                        InvoiceDate = i.InvoiceDate,
                        DueDate = i.DueDate,
                        TotalAmount = i.TotalAmount,
                        Balance = i.Balance,
                        Status = i.Status.ToString()
                    }).ToList(),
                StockAlerts = alerts.Take(5).Select(a => new StockAlertDto
                {
                    AlertID = a.AlertID,
                    MaterialName = a.Material?.MaterialName ?? "",
                    AlertType = a.AlertType.ToString(),
                    CurrentQty = a.Material?.QtyOnHand ?? 0,
                    MinLevel = a.Material?.MinStockLevel ?? 0,
                    IsResolved = a.IsResolved,
                    CreatedAt = a.CreatedAt
                }).ToList()
            };
        }
    }
}