using Application.DTOs;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Invoices.Queries
{
    public record GetInvoicesListQuery(int LabID, InvoiceStatus? Status = null) : IRequest<List<InvoiceListDto>>;

    public class GetInvoicesListQueryHandler : IRequestHandler<GetInvoicesListQuery, List<InvoiceListDto>>
    {
        private readonly IInvoiceRepository _invoiceRepository;

        public GetInvoicesListQueryHandler(IInvoiceRepository invoiceRepository)
        {
            _invoiceRepository = invoiceRepository;
        }

        public async Task<List<InvoiceListDto>> Handle(GetInvoicesListQuery request, CancellationToken cancellationToken)
        {
            var invoices = await _invoiceRepository.GetByLabAsync(request.LabID, request.Status);
            return invoices.Where(i => !i.IsDeleted)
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
                }).ToList();
        }
    }
}