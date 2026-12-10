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
    /// Employee cash/material custody: open balances, settlement progress and
    /// aging of unsettled custodies.
    /// </summary>
    public record GetCustodyReportQuery(int LabID, DateTime? AsOf = null)
        : IRequest<CustodyReportDto>;

    public class GetCustodyReportQueryHandler
        : IRequestHandler<GetCustodyReportQuery, CustodyReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public GetCustodyReportQueryHandler(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<CustodyReportDto> Handle(
            GetCustodyReportQuery request,
            CancellationToken cancellationToken)
        {
            var asOf = (request.AsOf ?? _dateTime.Now).Date;

            var custodies = await _unitOfWork.Repository<Custody>().Query()
                .Where(c => c.LabID == request.LabID && !c.IsDeleted &&
                            c.Status != CustodyStatus.Cancelled &&
                            c.CustodyDate <= asOf.AddDays(1))
                .Select(c => new
                {
                    c.CustodyID,
                    c.CustodyNumber,
                    c.EmployeeID,
                    c.Type,
                    c.Amount,
                    c.CustodyDate,
                    c.Status,
                    Settled = c.Settlements.Where(s => !s.IsDeleted)
                        .Sum(s => (decimal?)(s.AmountSpent + s.AmountReturned)) ?? 0,
                    LastSettlementDate = c.Settlements.Where(s => !s.IsDeleted)
                        .Max(s => (DateTime?)s.SettlementDate)
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var technicians = await _unitOfWork.Repository<Technician>().Query()
                .Where(t => t.LabID == request.LabID && !t.IsDeleted)
                .Select(t => new { t.TechnicianID, Name = (t.FirstName + " " + t.LastName).Trim() })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var users = await _unitOfWork.Repository<User>().Query()
                .Where(u => u.LabID == request.LabID && !u.IsDeleted)
                .Select(u => new { u.Id, u.FullName })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var techNames = technicians.ToDictionary(t => t.TechnicianID, t => t.Name);
            var userNames = users.ToDictionary(u => u.Id, u => u.FullName);

            string Holder(int? employeeId)
            {
                if (!employeeId.HasValue) return "—";
                if (techNames.TryGetValue(employeeId.Value, out var t)) return t;
                if (userNames.TryGetValue(employeeId.Value, out var u)) return u;
                return $"#{employeeId.Value}";
            }

            var rows = custodies
                .Select(c =>
                {
                    var outstanding = c.Amount - c.Settled;
                    return new CustodyRowDto
                    {
                        CustodyID = c.CustodyID,
                        CustodyNumber = c.CustodyNumber,
                        HolderName = Holder(c.EmployeeID),
                        Type = c.Type.ToString(),
                        Amount = Math.Round(c.Amount, 2),
                        SettledAmount = Math.Round(c.Settled, 2),
                        Outstanding = Math.Round(outstanding, 2),
                        CustodyDate = c.CustodyDate,
                        Status = c.Status.ToString(),
                        DaysOpen = Math.Max(0, (asOf - c.CustodyDate.Date).Days),
                        LastSettlementDate = c.LastSettlementDate
                    };
                })
                .OrderByDescending(r => r.Outstanding)
                .ThenByDescending(r => r.DaysOpen)
                .ToList();

            var openRows = rows.Where(r =>
                r.Status == CustodyStatus.Open.ToString() ||
                r.Status == CustodyStatus.PartiallySettled.ToString()).ToList();

            return new CustodyReportDto
            {
                AsOf = asOf,
                Kpis = new CustodyKpisDto
                {
                    TotalCustodies = rows.Count,
                    OpenCustodies = openRows.Count,
                    OverdueSettlements = openRows.Count(r => r.DaysOpen > 30),
                    TotalAmount = Math.Round(rows.Sum(r => r.Amount), 2),
                    SettledAmount = Math.Round(rows.Sum(r => r.SettledAmount), 2),
                    Outstanding = Math.Round(openRows.Sum(r => r.Outstanding), 2),
                    OverSettled = Math.Round(rows.Where(r => r.Outstanding < 0).Sum(r => -r.Outstanding), 2)
                },
                Rows = rows
            };
        }
    }
}
