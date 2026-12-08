using Application.DTOs;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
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
        private readonly ICurrentUserService _currentUser;

        public GetInvoicesListQueryHandler(IInvoiceRepository invoiceRepository, ICurrentUserService currentUser)
        {
            _invoiceRepository = invoiceRepository;
            _currentUser = currentUser;
        }

        public async Task<List<InvoiceListDto>> Handle(GetInvoicesListQuery request, CancellationToken cancellationToken)
        {
            var invoices = (await _invoiceRepository.GetByLabAsync(request.LabID, request.Status))
                .Where(i => !i.IsDeleted);

            // Clinic portal users only see their own invoices.
            if (string.Equals(_currentUser.LinkedEntityType, "Clinic", StringComparison.OrdinalIgnoreCase) &&
                _currentUser.LinkedEntityId.HasValue)
            {
                invoices = invoices.Where(i => i.ClinicID == _currentUser.LinkedEntityId.Value);
            }

            return invoices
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
