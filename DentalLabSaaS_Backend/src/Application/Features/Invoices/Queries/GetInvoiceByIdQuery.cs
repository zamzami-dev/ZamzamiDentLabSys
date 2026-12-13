using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Invoices.Queries
{
    public record GetInvoiceByIdQuery(int InvoiceID) : IRequest<InvoiceDto>;

    public class GetInvoiceByIdQueryHandler : IRequestHandler<GetInvoiceByIdQuery, InvoiceDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetInvoiceByIdQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<InvoiceDto> Handle(GetInvoiceByIdQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var invoice = await _unitOfWork.Invoices.GetWithDetailsAsync(request.InvoiceID);
            if (invoice == null || invoice.IsDeleted || invoice.LabID != labId)
                throw new NotFoundException(nameof(Invoice), request.InvoiceID);

            // Clinic portal users may only open invoices that belong to their clinic.
            if (Application.Common.Security.PortalScope.IsClinicPortal(_currentUser))
            {
                var clinicId = Application.Common.Security.PortalScope.ClinicId(_currentUser);
                if (!clinicId.HasValue || invoice.ClinicID != clinicId.Value)
                    throw new ForbiddenAccessException();
            }

            return new InvoiceDto
            {
                InvoiceID = invoice.InvoiceID,
                InvoiceNumber = invoice.InvoiceNumber,
                ClinicID = invoice.ClinicID,
                ClinicName = invoice.Clinic?.ClinicName ?? "",
                ClinicContactPerson = invoice.Clinic?.ContactPerson,
                ClinicPhone = invoice.Clinic?.Phone,
                ClinicEmail = invoice.Clinic?.Email,
                ClinicAddress = invoice.Clinic?.Address,
                ClinicTaxNumber = invoice.Clinic?.TaxNumber,
                Notes = invoice.Notes,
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