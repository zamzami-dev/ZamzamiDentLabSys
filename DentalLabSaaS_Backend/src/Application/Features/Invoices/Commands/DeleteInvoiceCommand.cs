using Application.Common.Exceptions;
using Application.Common.Invoicing;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Invoices.Commands
{
    public record DeleteInvoiceCommand(int InvoiceID) : IRequest<bool>;

    public class DeleteInvoiceCommandHandler : IRequestHandler<DeleteInvoiceCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public DeleteInvoiceCommandHandler(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(DeleteInvoiceCommand request, CancellationToken cancellationToken)
        {
            var invoice = await _unitOfWork.Invoices.GetByIdAsync(request.InvoiceID);
            if (invoice == null || invoice.IsDeleted)
                throw new NotFoundException(nameof(Invoice), request.InvoiceID);

            if (invoice.AmountPaid > 0)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "InvoiceID",
                        "Cannot delete an invoice that already has payments.")
                });

            invoice.IsDeleted = true;
            invoice.DeletedAt = _dateTime.Now;
            await _unitOfWork.SaveChangesAsync();

            await ClinicBalanceCalculator.RecalculateAsync(_unitOfWork, invoice.ClinicID);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
