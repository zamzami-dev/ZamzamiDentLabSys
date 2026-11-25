using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Invoices.Queries
{
    public record GetInvoiceByIdQuery(int InvoiceID) : IRequest<InvoiceDto>;

    public class GetInvoiceByIdQueryHandler : IRequestHandler<GetInvoiceByIdQuery, InvoiceDto>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetInvoiceByIdQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<InvoiceDto> Handle(GetInvoiceByIdQuery request, CancellationToken cancellationToken)
        {
            var invoice = await _unitOfWork.Invoices.GetWithDetailsAsync(request.InvoiceID);
            if (invoice == null || invoice.IsDeleted)
                throw new NotFoundException(nameof(Invoice), request.InvoiceID);

            return new InvoiceDto
            {
                InvoiceID = invoice.InvoiceID,
                InvoiceNumber = invoice.InvoiceNumber,
                ClinicName = invoice.Clinic?.ClinicName ?? "",
                InvoiceDate = invoice.InvoiceDate,
                DueDate = invoice.DueDate,
                SubTotal = invoice.SubTotal,
                DiscountAmount = invoice.DiscountAmount,
                TaxAmount = invoice.TaxAmount,
                TotalAmount = invoice.TotalAmount,
                AmountPaid = invoice.AmountPaid,
                Balance = invoice.Balance,
                Status = invoice.Status.ToString(),
                Lines = invoice.InvoiceLines?.Select(l => new InvoiceLineDto
                {
                    LineID = l.LineID,
                    Description = l.Description,
                    Quantity = l.Quantity,
                    UnitPrice = l.UnitPrice,
                    DiscountPct = l.DiscountPct,
                    LineTotal = l.LineTotal
                }).ToList() ?? new()
            };
        }
    }
}