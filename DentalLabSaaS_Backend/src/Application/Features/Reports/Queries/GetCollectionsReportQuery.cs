using Application.DTOs;
using Domain.Entities;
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
    /// Customer receipts by period, payment method and clinic.
    /// </summary>
    public record GetCollectionsReportQuery(int LabID, DateTime From, DateTime To)
        : IRequest<CollectionsReportDto>;

    public class GetCollectionsReportQueryHandler
        : IRequestHandler<GetCollectionsReportQuery, CollectionsReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetCollectionsReportQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<CollectionsReportDto> Handle(
            GetCollectionsReportQuery request,
            CancellationToken cancellationToken)
        {
            var to = request.To.Date.AddDays(1);
            var query = _unitOfWork.Repository<Payment>().Query()
                .Where(p => p.LabID == request.LabID &&
                            p.PaymentDate >= request.From.Date && p.PaymentDate < to);

            var linkedId = _currentUser.LinkedEntityId;
            if (linkedId.HasValue && string.Equals(_currentUser.LinkedEntityType, "Clinic", StringComparison.OrdinalIgnoreCase))
                query = query.Where(p => p.Invoice != null && p.Invoice.ClinicID == linkedId.Value);
            else if (linkedId.HasValue)
                query = query.Where(_ => false);

            var payments = await query
                .Select(p => new
                {
                    p.PaymentID,
                    p.PaymentDate,
                    p.Amount,
                    p.Method,
                    p.Reference,
                    InvoiceNumber = p.Invoice != null ? p.Invoice.InvoiceNumber : string.Empty,
                    ClinicID = p.Invoice != null ? p.Invoice.ClinicID : 0,
                    ClinicName = p.Invoice != null && p.Invoice.Clinic != null
                        ? p.Invoice.Clinic.ClinicName
                        : string.Empty
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var rows = payments
                .OrderByDescending(p => p.PaymentDate)
                .Select(p => new CollectionRowDto
                {
                    PaymentID = p.PaymentID,
                    PaymentDate = p.PaymentDate,
                    ClinicName = p.ClinicName,
                    InvoiceNumber = p.InvoiceNumber,
                    Amount = Math.Round(p.Amount, 2),
                    Method = p.Method.ToString(),
                    Reference = p.Reference
                })
                .ToList();

            var total = payments.Sum(p => p.Amount);

            var methods = payments
                .GroupBy(p => p.Method)
                .Select(g => new CollectionsMethodRowDto
                {
                    Method = g.Key.ToString(),
                    Count = g.Count(),
                    Amount = Math.Round(g.Sum(p => p.Amount), 2),
                    Share = total > 0 ? Math.Round((double)(g.Sum(p => p.Amount) / total) * 100, 1) : 0
                })
                .OrderByDescending(m => m.Amount)
                .ToList();

            var clinics = payments
                .Where(p => p.ClinicID > 0)
                .GroupBy(p => new { p.ClinicID, p.ClinicName })
                .Select(g => new CollectionsClinicRowDto
                {
                    ClinicID = g.Key.ClinicID,
                    ClinicName = g.Key.ClinicName,
                    Count = g.Count(),
                    Amount = Math.Round(g.Sum(p => p.Amount), 2)
                })
                .OrderByDescending(c => c.Amount)
                .ToList();

            var trend = payments
                .GroupBy(p => new { p.PaymentDate.Year, p.PaymentDate.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new CollectionsTrendDto
                {
                    Period = $"{g.Key.Year}-{g.Key.Month:00}",
                    Count = g.Count(),
                    Amount = Math.Round(g.Sum(p => p.Amount), 2)
                })
                .ToList();

            return new CollectionsReportDto
            {
                From = request.From.Date,
                To = request.To.Date,
                Kpis = new CollectionsKpisDto
                {
                    TotalCollected = Math.Round(total, 2),
                    PaymentCount = payments.Count,
                    AvgPayment = payments.Count > 0 ? Math.Round(total / payments.Count, 2) : 0,
                    ClinicsPaid = clinics.Count,
                    MethodsUsed = methods.Count
                },
                Methods = methods,
                Clinics = clinics,
                Trend = trend,
                Rows = rows
            };
        }
    }
}
