using Application.Features.Cash.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class CreateCashAccountValidator : AbstractValidator<CreateCashAccountCommand>
    {
        public CreateCashAccountValidator()
        {
            RuleFor(x => x.Data.Name)
                .NotEmpty().WithMessage("Account name is required.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Type).IsInEnum();
            RuleFor(x => x.Data.OpeningBalance).GreaterThanOrEqualTo(0);
        }
    }

    public class UpdateCashAccountValidator : AbstractValidator<UpdateCashAccountCommand>
    {
        public UpdateCashAccountValidator()
        {
            RuleFor(x => x.Data.CashAccountID).GreaterThan(0);
            RuleFor(x => x.Data.Name)
                .NotEmpty().WithMessage("Account name is required.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Type).IsInEnum();
            RuleFor(x => x.Data.OpeningBalance).GreaterThanOrEqualTo(0);
        }
    }

    public class CreateTransferValidator : AbstractValidator<CreateTransferCommand>
    {
        public CreateTransferValidator()
        {
            RuleFor(x => x.Data.FromCashAccountID).GreaterThan(0);
            RuleFor(x => x.Data.ToCashAccountID).GreaterThan(0);
            RuleFor(x => x.Data.ToCashAccountID)
                .NotEqual(x => x.Data.FromCashAccountID)
                .WithMessage("Source and destination accounts must be different.");
            RuleFor(x => x.Data.Amount).GreaterThan(0);
            RuleFor(x => x.Data.Reference).MaximumLength(100);
            RuleFor(x => x.Data.Description).MaximumLength(500);
        }
    }
}
