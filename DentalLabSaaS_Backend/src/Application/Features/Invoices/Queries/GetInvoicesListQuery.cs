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

            // Clinic portal users only see their own invoices. A portal account with no
            // linked clinic fails closed instead of falling back to the whole lab.
            if (Application.Common.Security.PortalScope.IsClinicPortal(_currentUser))
            {
                var clinicId = Application.Common.Security.PortalScope.ClinicId(_currentUser);
                invoices = clinicId.HasValue
                    ? invoices.Where(i => i.ClinicID == clinicId.Value)
                    : invoices.Where(_ => false);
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
