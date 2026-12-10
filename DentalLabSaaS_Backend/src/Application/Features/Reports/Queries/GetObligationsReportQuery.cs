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
    /// Cash flow obligations: unpaid purchases, pending salaries, open custodies
    /// and outstanding customer invoices, aged into 30/60/90 buckets.
    /// </summary>
    public record GetObligationsReportQuery(int LabID, DateTime? AsOf = null)
        : IRequest<ObligationsReportDto>;

    public class GetObligationsReportQueryHandler
        : IRequestHandler<GetObligationsReportQuery, ObligationsReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public GetObligationsReportQueryHandler(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<ObligationsReportDto> Handle(
            GetObligationsReportQuery request,
            CancellationToken cancellationToken)
        {
            var asOf = (request.AsOf ?? _dateTime.Now).Date;
            var rows = new List<ObligationRowDto>();

            var purchases = await _unitOfWork.Repository<Purchase>().Query()
                .Where(p => p.LabID == request.LabID && !p.IsDeleted &&
                            p.Status != PurchaseStatus.Cancelled &&
                            p.PaymentStatus != PaymentStatus.Paid)
                .Select(p => new
                {
                    p.PurchaseNumber,
                    p.SupplierID,
                    SupplierName = p.Supplier != null ? p.Supplier.SupplierName : string.Empty,
                    p.DueDate,
                    Total = p.SubTotal + p.TaxAmount,
                    p.AmountPaid,
                    p.PaymentStatus
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            foreach (var p in purchases)
            {
                var balance = p.Total - p.AmountPaid;
                if (balance <= 0) continue;
                AddRow(rows, "Purchase", "Payable", p.PurchaseNumber, p.SupplierName,
                    p.DueDate, balance, p.PaymentStatus.ToString(), asOf);
            }

            var salaries = await _unitOfWork.Repository<SalaryPayment>().Query()
                .Where(s => s.LabID == request.LabID && !s.IsDeleted &&
                            s.Status == SalaryPaymentStatus.Pending)
                .Select(s => new
                {
                    s.SalaryNumber,
                    s.EmployeeID,
                    s.EmployeeType,
                    s.PaymentDate,
                    s.NetAmount,
                    s.Status
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var people = await LoadPeopleAsync(request.LabID, cancellationToken);
            foreach (var s in salaries)
            {
                if (s.NetAmount <= 0) continue;
                AddRow(rows, "Salary", "Payable", s.SalaryNumber,
                    ResolveName(people, s.EmployeeType, s.EmployeeID),
                    s.PaymentDate, s.NetAmount, s.Status.ToString(), asOf);
            }

            var custodies = await _unitOfWork.Repository<Custody>().Query()
                .Where(c => c.LabID == request.LabID && !c.IsDeleted &&
                            (c.Status == CustodyStatus.Open || c.Status == CustodyStatus.PartiallySettled))
                .Select(c => new
                {
                    c.CustodyNumber,
                    c.EmployeeID,
                    c.Amount,
                    c.CustodyDate,
                    c.Status,
                    Settled = c.Settlements.Where(s => !s.IsDeleted)
                        .Sum(s => (decimal?)(s.AmountSpent + s.AmountReturned)) ?? 0
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            foreach (var c in custodies)
            {
                var outstanding = c.Amount - c.Settled;
                if (outstanding <= 0) continue;
                AddRow(rows, "Custody", "Payable", c.CustodyNumber,
                    ResolveCustodyHolder(people, c.EmployeeID),
                    c.CustodyDate.AddDays(30), outstanding, c.Status.ToString(), asOf);
            }

            var invoices = await _unitOfWork.Repository<Invoice>().Query()
                .Where(i => i.LabID == request.LabID && !i.IsDeleted &&
                            i.Status != InvoiceStatus.Cancelled && i.Status != InvoiceStatus.Draft)
                .Select(i => new
                {
                    i.InvoiceNumber,
                    ClinicName = i.Clinic != null ? i.Clinic.ClinicName : string.Empty,
                    i.DueDate,
                    Balance = i.SubTotal - i.DiscountAmount + i.TaxAmount - i.AmountPaid,
                    i.Status
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            foreach (var i in invoices)
            {
                if (i.Balance <= 0) continue;
                AddRow(rows, "Invoice", "Receivable", i.InvoiceNumber, i.ClinicName,
                    i.DueDate, i.Balance, i.Status.ToString(), asOf);
            }

            var categories = rows
                .GroupBy(r => new { r.Category, r.Direction })
                .Select(g => new ObligationCategoryDto
                {
                    Category = g.Key.Category,
                    Direction = g.Key.Direction,
                    Amount = Math.Round(g.Sum(r => r.Amount), 2),
                    Count = g.Count()
                })
                .OrderByDescending(c => c.Amount)
                .ToList();

            var buckets = new[] { "current", "1to30", "31to60", "61to90", "over90" }
                .Select(key => new ObligationBucketDto
                {
                    Key = key,
                    Payables = Math.Round(rows
                        .Where(r => r.Direction == "Payable" && r.Bucket == key)
                        .Sum(r => r.Amount), 2),
                    Receivables = Math.Round(rows
                        .Where(r => r.Direction == "Receivable" && r.Bucket == key)
                        .Sum(r => r.Amount), 2)
                })
                .ToList();

            var payables = rows.Where(r => r.Direction == "Payable").ToList();
            var receivables = rows.Where(r => r.Direction == "Receivable").ToList();

            return new ObligationsReportDto
            {
                AsOf = asOf,
                Kpis = new ObligationsKpisDto
                {
                    TotalPayables = Math.Round(payables.Sum(r => r.Amount), 2),
                    TotalReceivables = Math.Round(receivables.Sum(r => r.Amount), 2),
                    OverduePayables = Math.Round(payables.Where(r => r.DaysOverdue > 0).Sum(r => r.Amount), 2),
                    OverdueReceivables = Math.Round(receivables.Where(r => r.DaysOverdue > 0).Sum(r => r.Amount), 2),
                    DueNext30Days = Math.Round(rows
                        .Where(r => r.DueDate.HasValue &&
                                    r.DueDate.Value.Date >= asOf &&
                                    r.DueDate.Value.Date <= asOf.AddDays(30))
                        .Sum(r => r.Amount), 2)
                },
                Categories = categories,
                Buckets = buckets,
                Rows = rows.OrderByDescending(r => r.DaysOverdue).ThenByDescending(r => r.Amount).ToList()
            };
        }

        private static void AddRow(
            List<ObligationRowDto> rows,
            string category, string direction, string reference, string party,
            DateTime? dueDate, decimal amount, string status, DateTime asOf)
        {
            var daysOverdue = dueDate.HasValue ? (asOf - dueDate.Value.Date).Days : 0;
            rows.Add(new ObligationRowDto
            {
                Category = category,
                Direction = direction,
                Reference = reference,
                PartyName = party,
                DueDate = dueDate,
                DaysOverdue = Math.Max(0, daysOverdue),
                Bucket = BucketFor(daysOverdue),
                Amount = Math.Round(amount, 2),
                Status = status
            });
        }

        internal static string BucketFor(int daysOverdue) =>
            daysOverdue <= 0 ? "current"
            : daysOverdue <= 30 ? "1to30"
            : daysOverdue <= 60 ? "31to60"
            : daysOverdue <= 90 ? "61to90"
            : "over90";

        private async Task<PeopleLookup> LoadPeopleAsync(int labId, CancellationToken cancellationToken)
        {
            var technicians = await _unitOfWork.Repository<Technician>().Query()
                .Where(t => t.LabID == labId && !t.IsDeleted)
                .Select(t => new { t.TechnicianID, Name = (t.FirstName + " " + t.LastName).Trim() })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var users = await _unitOfWork.Repository<User>().Query()
                .Where(u => u.LabID == labId && !u.IsDeleted)
                .Select(u => new { u.Id, Name = u.FullName })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            return new PeopleLookup
            {
                Technicians = technicians.ToDictionary(t => t.TechnicianID, t => t.Name),
                Users = users.ToDictionary(u => u.Id, u => u.Name)
            };
        }

        private static string ResolveName(PeopleLookup people, EmployeeType type, int employeeId)
        {
            if (type == EmployeeType.Technician)
                return people.Technicians.TryGetValue(employeeId, out var tech) ? tech : $"#{employeeId}";
            return people.Users.TryGetValue(employeeId, out var user) ? user : $"#{employeeId}";
        }

        private static string ResolveCustodyHolder(PeopleLookup people, int? employeeId)
        {
            if (!employeeId.HasValue) return "—";
            if (people.Technicians.TryGetValue(employeeId.Value, out var tech)) return tech;
            if (people.Users.TryGetValue(employeeId.Value, out var user)) return user;
            return $"#{employeeId.Value}";
        }

        internal sealed class PeopleLookup
        {
            public Dictionary<int, string> Technicians { get; set; } = new();
            public Dictionary<int, string> Users { get; set; } = new();
        }
    }
}
