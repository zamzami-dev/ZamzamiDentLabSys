using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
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
        private readonly ICurrentUserService _currentUser;

        public GetDashboardReportQueryHandler(
            IUnitOfWork unitOfWork,
            IDateTimeService dateTime,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
            _currentUser = currentUser;
        }

        public async Task<DashboardReportDto> Handle(GetDashboardReportQuery request, CancellationToken cancellationToken)
        {
            var today = _dateTime.Now.Date;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            var linkedId = _currentUser.LinkedEntityId;
            var linkedType = _currentUser.LinkedEntityType;
            var isScoped = linkedId.HasValue;

            var cases = ApplyCaseScope(
                (await _unitOfWork.Cases.GetByLabAsync(request.LabID)).Where(c => !c.IsDeleted)).ToList();

            var canViewInvoices = await _currentUser.HasPermissionAsync("invoices.view");
            var canSeeFinancials = await _currentUser.HasPermissionAsync("reports.financial");
            var canSeeCasePrices = await _currentUser.HasPermissionAsync("pricing.view");

            var invoices = canViewInvoices
                ? (await _unitOfWork.Invoices.GetByLabAsync(request.LabID))
                    .Where(i => !i.IsDeleted)
                    .Where(i => !string.Equals(linkedType, "Clinic", StringComparison.OrdinalIgnoreCase) ||
                                i.ClinicID == linkedId)
                    .ToList()
                : new List<Invoice>();

            var materials = (await _unitOfWork.Materials.GetByLabAsync(request.LabID))
                .Where(m => !m.IsDeleted).ToList();

            var alerts = (await _unitOfWork.Repository<StockAlert>()
                .FindAsync(a => a.LabID == request.LabID && !a.IsResolved)).ToList();

            int clinicsCount;
            int dentistsCount;
            int patientsCount;

            if (isScoped)
            {
                // Linked users only get counts drawn from the cases they may see.
                clinicsCount = cases.Select(c => c.ClinicID).Distinct().Count();
                dentistsCount = cases.Select(c => c.DentistID)
                    .Where(id => id > 0).Distinct().Count();
                patientsCount = cases.Select(c => c.PatientID)
                    .Where(id => id > 0).Distinct().Count();
            }
            else
            {
                clinicsCount = await _unitOfWork.Repository<Clinic>()
                    .CountAsync(c => c.LabID == request.LabID && !c.IsDeleted);
                dentistsCount = await _unitOfWork.Repository<Dentist>()
                    .CountAsync(d => d.LabID == request.LabID && !d.IsDeleted);
                patientsCount = await _unitOfWork.Repository<Patient>()
                    .CountAsync(p => p.LabID == request.LabID);
            }

            return new DashboardReportDto
            {
                TotalCases = cases.Count,
                NewCasesToday = cases.Count(c => c.ReceivedDate.Date == today),
                CompletedCasesToday = cases.Count(c => c.DeliveredDate?.Date == today),
                PendingCases = cases.Count(c => c.Status == CaseStatus.Received),
                InProgressCases = cases.Count(c => c.Status == CaseStatus.InProgress || c.Status == CaseStatus.QC),
                ReadyCases = cases.Count(c => c.Status == CaseStatus.Ready),
                OverdueCases = cases.Count(c => c.DueDate < today && c.Status != CaseStatus.Delivered && c.Status != CaseStatus.Cancelled),
                // Financial aggregates are only exposed to financial-report holders.
                TodayRevenue = canSeeFinancials
                    ? cases.Where(c => c.DeliveredDate?.Date == today).Sum(c => c.TotalPrice)
                    : 0,
                MonthRevenue = canSeeFinancials
                    ? cases.Where(c => c.DeliveredDate >= monthStart).Sum(c => c.TotalPrice)
                    : 0,
                OutstandingBalance = canSeeFinancials ? invoices.Sum(i => i.Balance) : 0,
                TotalInventoryValue = canSeeFinancials ? materials.Sum(m => m.QtyOnHand * m.UnitCost) : 0,
                LowStockCount = materials.Count(m => m.QtyOnHand < m.MinStockLevel),
                TotalClinics = clinicsCount,
                TotalDentists = dentistsCount,
                TotalPatients = patientsCount,
                PendingInvoices = canSeeFinancials
                    ? invoices.Count(i => i.Balance > 0 && i.Status != InvoiceStatus.Cancelled)
                    : 0,
                CompletedCases = cases.Count(c => c.Status == CaseStatus.Delivered || c.Status == CaseStatus.Ready),
                StatusBreakdown = cases
                    .GroupBy(c => c.Status)
                    .Select(g => new StatusCountDto { Status = g.Key.ToString(), Count = g.Count() })
                    .OrderBy(s => s.Status)
                    .ToList(),
                RecentCases = cases.OrderByDescending(c => c.CreatedAt).Take(5)
                    .Select(c => new CaseListDto
                    {
                        CaseID = c.CaseID,
                        CaseNumber = c.CaseNumber,
                        ClinicName = c.Clinic?.ClinicName ?? "",
                        DentistName = c.Dentist != null ? $"{c.Dentist.FirstName} {c.Dentist.LastName}".Trim() : "",
                        PatientName = c.Patient != null
                            ? $"{c.Patient.FirstName} {c.Patient.LastName}".Trim()
                            : c.PatientNameFree,
                        ProductName = c.CaseItems.Select(i => i.Product.ProductName).FirstOrDefault(),
                        Status = c.Status.ToString(),
                        Priority = c.Priority.ToString(),
                        DueDate = c.DueDate,
                        ItemCount = c.CaseItems?.Count ?? 0,
                        TotalPrice = canSeeCasePrices ? c.TotalPrice : 0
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

        /// <summary>
        /// Row-level scope: technicians only see cases they have a step on, and clinic/dentist
        /// portal users only see their own cases.
        /// </summary>
        private IEnumerable<Case> ApplyCaseScope(IEnumerable<Case> cases)
        {
            var linkedType = _currentUser.LinkedEntityType;
            var linkedId = _currentUser.LinkedEntityId;
            if (!linkedId.HasValue) return cases;

            if (string.Equals(linkedType, "Technician", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.CaseSteps.Any(s => s.TechnicianID == linkedId.Value));

            if (string.Equals(linkedType, "Clinic", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.ClinicID == linkedId.Value);

            if (string.Equals(linkedType, "Dentist", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.DentistID == linkedId.Value);

            return cases;
        }
    }
}
