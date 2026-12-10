using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reports.Queries
{
    public record GetArAgingReportQuery(int LabID, DateTime? AsOf = null) : IRequest<ArAgingReportDto>;

    public class GetArAgingReportQueryHandler : IRequestHandler<GetArAgingReportQuery, ArAgingReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;
        private readonly ICurrentUserService _currentUser;

        public GetArAgingReportQueryHandler(
            IUnitOfWork unitOfWork,
            IDateTimeService dateTime,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
            _currentUser = currentUser;
        }

        public async Task<ArAgingReportDto> Handle(GetArAgingReportQuery request, CancellationToken cancellationToken)
        {
            var asOf = (request.AsOf ?? _dateTime.Now).Date;

            var query = _unitOfWork.Repository<Invoice>().Query()
                .Where(i => i.LabID == request.LabID && !i.IsDeleted &&
                            i.Status != InvoiceStatus.Cancelled && i.Status != InvoiceStatus.Draft);

            var linkedType = _currentUser.LinkedEntityType;
            var linkedId = _currentUser.LinkedEntityId;
            if (linkedId.HasValue && string.Equals(linkedType, "Clinic", StringComparison.OrdinalIgnoreCase))
                query = query.Where(i => i.ClinicID == linkedId.Value);
            else if (linkedId.HasValue)
                // Dentist / technician portal users have no invoice-level scope; show nothing.
                query = query.Where(_ => false);

            var invoices = await query
                .Select(i => new
                {
                    i.ClinicID,
                    ClinicName = i.Clinic != null ? i.Clinic.ClinicName : string.Empty,
                    i.DueDate,
                    i.Balance,
                    i.Status
                })
                .ToListAsync(cancellationToken);

            var rows = invoices
                .Where(i => i.Balance > 0)
                .GroupBy(i => new { i.ClinicID, i.ClinicName })
                .Select(g => new ArAgingRowDto
                {
                    ClinicID = g.Key.ClinicID,
                    ClinicName = g.Key.ClinicName,
                    Current = g.Where(i => i.DueDate.Date >= asOf).Sum(i => i.Balance),
                    Days1To30 = g.Where(i => Age(i.DueDate, asOf) is >= 1 and <= 30).Sum(i => i.Balance),
                    Days31To60 = g.Where(i => Age(i.DueDate, asOf) is >= 31 and <= 60).Sum(i => i.Balance),
                    Days61To90 = g.Where(i => Age(i.DueDate, asOf) is >= 61 and <= 90).Sum(i => i.Balance),
                    Over90 = g.Where(i => Age(i.DueDate, asOf) > 90).Sum(i => i.Balance),
                    TotalOutstanding = g.Sum(i => i.Balance),
                    OverdueAmount = g.Where(i => Age(i.DueDate, asOf) > 0).Sum(i => i.Balance),
                    OldestDueDate = g.Min(i => i.DueDate)
                })
                .OrderByDescending(r => r.TotalOutstanding)
                .ToList();

            var totalOutstanding = rows.Sum(r => r.TotalOutstanding);
            var overdue = rows.Sum(r => r.OverdueAmount);
            var over90 = rows.Sum(r => r.Over90);

            return new ArAgingReportDto
            {
                Kpis = new ArAgingKpisDto
                {
                    TotalOutstanding = totalOutstanding,
                    OverdueAmount = overdue,
                    Over90Amount = over90,
                    ClinicsWithBalance = rows.Count,
                    OverdueShare = totalOutstanding > 0
                        ? Math.Round((double)(overdue / totalOutstanding) * 100, 1)
                        : 0
                },
                Rows = rows
            };
        }

        private static int Age(DateTime dueDate, DateTime asOf) => (asOf - dueDate.Date).Days;
    }
}
