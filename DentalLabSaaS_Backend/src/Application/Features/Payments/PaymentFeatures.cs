using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Payments
{
    public record GetPaymentsListQuery(int LabID, int? InvoiceID = null, string? SearchTerm = null)
        : IRequest<List<PaymentListDto>>;

    public class GetPaymentsListQueryHandler : IRequestHandler<GetPaymentsListQuery, List<PaymentListDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetPaymentsListQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<PaymentListDto>> Handle(GetPaymentsListQuery request, CancellationToken cancellationToken)
        {
            var payments = (await _unitOfWork.Repository<Payment>()
                .FindAsync(p => p.LabID == request.LabID)).ToList();

            var invoices = await _unitOfWork.Invoices.GetByLabAsync(request.LabID);
            var invoiceMap = invoices.ToDictionary(i => i.InvoiceID);

            if (request.InvoiceID.HasValue)
                payments = payments.Where(p => p.InvoiceID == request.InvoiceID.Value).ToList();

            var result = payments.Select(p =>
            {
                invoiceMap.TryGetValue(p.InvoiceID ?? 0, out var invoice);
                return new PaymentListDto
                {
                    PaymentID = p.PaymentID,
                    InvoiceID = p.InvoiceID,
                    InvoiceNumber = invoice?.InvoiceNumber ?? string.Empty,
                    ClinicName = invoice?.Clinic?.ClinicName ?? string.Empty,
                    PaymentDate = p.PaymentDate,
                    Amount = p.Amount,
                    Method = p.Method.ToString(),
                    Reference = p.Reference,
                    Notes = p.Notes
                };
            });

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLowerInvariant();
                result = result.Where(p =>
                    p.InvoiceNumber.ToLowerInvariant().Contains(term) ||
                    p.ClinicName.ToLowerInvariant().Contains(term) ||
                    (p.Reference?.ToLowerInvariant().Contains(term) ?? false));
            }

            return result.OrderByDescending(p => p.PaymentDate).ToList();
        }
    }
}
