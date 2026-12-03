using System;
using Application.Features.Invoices.Commands;
using Domain.Enums;
using FluentValidation;

namespace Application.Validators
{
    public class RecordPaymentValidator : AbstractValidator<RecordPaymentCommand>
    {
        public RecordPaymentValidator()
        {
            RuleFor(x => x.Data.InvoiceID).GreaterThan(0).WithMessage("An invoice is required.");
            RuleFor(x => x.Data.Amount).GreaterThan(0).WithMessage("Payment amount must be greater than zero.");
            RuleFor(x => x.Data.Method)
                .Must(value => Enum.IsDefined(typeof(PaymentMethod), value))
                .WithMessage("Invalid payment method.");
            RuleFor(x => x.Data.Reference).MaximumLength(100);
            RuleFor(x => x.Data.Notes).MaximumLength(500);
        }
    }
}
