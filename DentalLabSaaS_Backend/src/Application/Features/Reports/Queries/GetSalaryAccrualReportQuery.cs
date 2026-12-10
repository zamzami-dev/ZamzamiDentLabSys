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
    /// Monthly wage accrual from production stage logs versus salary payments,
    /// with a per-technician variance and a full-year trend.
    /// </summary>
    public record GetSalaryAccrualReportQuery(int LabID, int? Year = null, int? Month = null)
        : IRequest<SalaryAccrualReportDto>;

    public class GetSalaryAccrualReportQueryHandler
        : IRequestHandler<GetSalaryAccrualReportQuery, SalaryAccrualReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public GetSalaryAccrualReportQueryHandler(
            IUnitOfWork unitOfWork,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<SalaryAccrualReportDto> Handle(
            GetSalaryAccrualReportQuery request,
            CancellationToken cancellationToken)
        {
            var now = _dateTime.Now;
            var year = request.Year ?? now.Year;
            var month = Math.Clamp(request.Month ?? now.Month, 1, 12);

            var logs = await _unitOfWork.Repository<CaseStageLog>().Query()
                .Where(l => l.LabID == request.LabID &&
                            (l.AccruedAt ?? l.CreatedAt).Year == year)
                .Select(l => new
                {
                    l.TechnicianID,
                    l.AccrualStatus,
                    Amount = l.FinalAmount > 0 ? l.FinalAmount : l.CalculatedAmount,
                    Period = l.AccruedAt ?? l.CreatedAt
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var payments = await _unitOfWork.Repository<SalaryPayment>().Query()
                .Where(p => p.LabID == request.LabID && !p.IsDeleted &&
                            p.EmployeeType == EmployeeType.Technician &&
                            p.PeriodYear == year &&
                            p.Status != SalaryPaymentStatus.Cancelled)
                .Select(p => new
                {
                    p.EmployeeID,
                    p.PeriodMonth,
                    p.NetAmount
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var technicians = await _unitOfWork.Repository<Technician>().Query()
                .Where(t => t.LabID == request.LabID && !t.IsDeleted)
                .Select(t => new
                {
                    t.TechnicianID,
                    Name = (t.FirstName + " " + t.LastName).Trim()
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var monthLogs = logs
                .Where(l => l.Period.Month == month && l.AccrualStatus != WageAccrualStatus.Reversed)
                .ToList();
            var monthPayments = payments.Where(p => p.PeriodMonth == month).ToList();

            var activeIds = monthLogs.Select(l => l.TechnicianID)
                .Concat(monthPayments.Select(p => p.EmployeeID))
                .ToHashSet();

            var rows = technicians
                .Select(t =>
                {
                    var techLogs = monthLogs.Where(l => l.TechnicianID == t.TechnicianID).ToList();
                    var paid = monthPayments.Where(p => p.EmployeeID == t.TechnicianID).Sum(p => p.NetAmount);
                    var pending = techLogs.Where(l => l.AccrualStatus == WageAccrualStatus.Pending)
                        .Sum(l => l.Amount);
                    var accrued = techLogs.Where(l => l.AccrualStatus == WageAccrualStatus.Accrued)
                        .Sum(l => l.Amount);
                    var total = pending + accrued;
                    return new SalaryAccrualRowDto
                    {
                        TechnicianID = t.TechnicianID,
                        Name = string.IsNullOrWhiteSpace(t.Name) ? $"#{t.TechnicianID}" : t.Name,
                        LogCount = techLogs.Count,
                        PendingLogCount = techLogs.Count(l => l.AccrualStatus == WageAccrualStatus.Pending),
                        PendingAmount = Math.Round(pending, 2),
                        AccruedAmount = Math.Round(accrued, 2),
                        TotalAmount = Math.Round(total, 2),
                        PaidAmount = Math.Round(paid, 2),
                        Variance = Math.Round(total - paid, 2)
                    };
                })
                .Where(r => activeIds.Contains(r.TechnicianID) || r.PaidAmount > 0)
                .OrderByDescending(r => r.TotalAmount)
                .ThenBy(r => r.Name)
                .ToList();

            var trend = Enumerable.Range(1, 12)
                .Select(m =>
                {
                    var monthAccrued = logs
                        .Where(l => l.Period.Month == m && l.AccrualStatus != WageAccrualStatus.Reversed)
                        .Sum(l => l.Amount);
                    return new SalaryAccrualTrendDto
                    {
                        Period = $"{year}-{m:00}",
                        AccruedAmount = Math.Round(monthAccrued, 2),
                        PaidAmount = Math.Round(payments.Where(p => p.PeriodMonth == m).Sum(p => p.NetAmount), 2),
                        LogCount = logs.Count(l => l.Period.Month == m &&
                                                   l.AccrualStatus != WageAccrualStatus.Reversed)
                    };
                })
                .ToList();

            var totalAmount = monthLogs.Sum(l => l.Amount);
            var paidAmount = monthPayments.Sum(p => p.NetAmount);

            return new SalaryAccrualReportDto
            {
                Year = year,
                Month = month,
                Kpis = new SalaryAccrualKpisDto
                {
                    LogCount = monthLogs.Count,
                    PendingLogCount = monthLogs.Count(l => l.AccrualStatus == WageAccrualStatus.Pending),
                    AccruedLogCount = monthLogs.Count(l => l.AccrualStatus == WageAccrualStatus.Accrued),
                    PendingAmount = Math.Round(monthLogs
                        .Where(l => l.AccrualStatus == WageAccrualStatus.Pending)
                        .Sum(l => l.Amount), 2),
                    AccruedAmount = Math.Round(monthLogs
                        .Where(l => l.AccrualStatus == WageAccrualStatus.Accrued)
                        .Sum(l => l.Amount), 2),
                    TotalAmount = Math.Round(totalAmount, 2),
                    PaidAmount = Math.Round(paidAmount, 2),
                    Outstanding = Math.Round(Math.Max(0, totalAmount - paidAmount), 2),
                    TechnicianCount = activeIds.Count
                },
                Technicians = rows,
                Trend = trend
            };
        }
    }
}
