using Application.Common.Exceptions;
using Application.Common.Invoicing;
using Application.DTOs;
using Application.Features.Cash;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using FluentValidation.Results;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Invoices.Commands
{
    public record RecordPaymentCommand(CreatePaymentCommand Data) : IRequest<int>;

    public class RecordPaymentCommandHandler : IRequestHandler<RecordPaymentCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;
        private readonly INotificationService _notification;

        public RecordPaymentCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime, INotificationService notification)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
            _notification = notification;
        }

        public async Task<int> Handle(RecordPaymentCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var invoice = await _unitOfWork.Invoices.GetByIdAsync(data.InvoiceID);
            if (invoice == null || invoice.IsDeleted || invoice.LabID != labId)
                throw new NotFoundException(nameof(Invoice), data.InvoiceID);

            if (data.Amount <= 0)
                throw new ValidationException(new[]
                {
                    new ValidationFailure("Amount", "Payment amount must be greater than zero.")
                });
            if (data.Amount > invoice.Balance)
                throw new ValidationException(new[]
                {
                    new ValidationFailure("Amount", $"Payment exceeds the outstanding balance ({invoice.Balance}).")
                });

            var cashAccount = await CashLedger.ResolvePaymentAccountAsync(
                _unitOfWork, invoice.LabID, data.Method, data.CashAccountID);
            var clinic = await _unitOfWork.Repository<Clinic>().GetByIdAsync(invoice.ClinicID);

            var payment = new Payment
            {
                LabID = invoice.LabID,
                InvoiceID = data.InvoiceID,
                Amount = data.Amount,
                Method = data.Method,
                Reference = data.Reference,
                Notes = data.Notes,
                ReceivedByUserID = _currentUser.UserId,
                PaymentDate = _dateTime.Now,
                CashAccountID = cashAccount.CashAccountID
            };

            await _unitOfWork.Repository<Payment>().AddAsync(payment);

            // Update invoice
            invoice.AmountPaid += data.Amount;
            invoice.UpdatedAt = _dateTime.Now;

            // Update status
            if (invoice.Balance <= 0)
                invoice.Status = InvoiceStatus.Paid;
            else if (invoice.AmountPaid > 0)
                invoice.Status = InvoiceStatus.PartiallyPaid;

            await _unitOfWork.SaveChangesAsync();

            // Mirror the receipt into the single cash ledger.
            await _unitOfWork.Repository<CashTransaction>().AddAsync(new CashTransaction
            {
                LabID = invoice.LabID,
                CashAccountID = cashAccount.CashAccountID,
                TransactionDate = payment.PaymentDate,
                Direction = CashDirection.In,
                Amount = payment.Amount,
                Category = CashTransactionCategory.InvoicePayment,
                PartyType = PartyType.Clinic,
                PartyID = invoice.ClinicID,
                PartyName = clinic?.ClinicName,
                Reference = data.Reference,
                Description = $"Invoice payment {invoice.InvoiceNumber}",
                SourceType = "Payment",
                SourceID = payment.PaymentID,
                CreatedByUserID = _currentUser.UserId
            });
            await _unitOfWork.SaveChangesAsync();

            await ClinicBalanceCalculator.RecalculateAsync(_unitOfWork, invoice.ClinicID);
            await _unitOfWork.SaveChangesAsync();

            // Send notification
            await _notification.SendNotificationAsync(
                invoice.LabID,
                null,
                NotificationType.PaymentReceived,
                "تم استلام دفعة",
                $"تم استلام دفعة بقيمة {data.Amount} للفاتورة {invoice.InvoiceNumber}",
                "Invoice",
                invoice.InvoiceID,
                templateKey: "paymentReceived",
                templateData: System.Text.Json.JsonSerializer.Serialize(new
                {
                    amount = data.Amount,
                    invoiceNumber = invoice.InvoiceNumber
                }));

            return payment.PaymentID;
        }
    }
}