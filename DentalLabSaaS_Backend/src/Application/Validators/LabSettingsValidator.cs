using Application.Features.Labs;
using FluentValidation;

namespace Application.Validators
{
    public class UpdateLabSettingsValidator : AbstractValidator<UpdateCurrentLabCommand>
    {
        public UpdateLabSettingsValidator()
        {
            RuleFor(x => x.Data.LabName)
                .NotEmpty().WithMessage("Lab name is required.")
                .MinimumLength(2).WithMessage("Lab name must be at least 2 characters.")
                .MaximumLength(150);
            RuleFor(x => x.Data.OwnerName)
                .NotEmpty().WithMessage("Owner name is required.")
                .MinimumLength(2).WithMessage("Owner name must be at least 2 characters.")
                .MaximumLength(150);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Email).EmailAddress().WithMessage("Email must be a valid email address.").MaximumLength(150);
            RuleFor(x => x.Data.Address).MaximumLength(250);
            RuleFor(x => x.Data.City).MaximumLength(100);
            RuleFor(x => x.Data.Country).MaximumLength(100);
            RuleFor(x => x.Data.PrintHeaderText).MaximumLength(500);
            RuleFor(x => x.Data.PrintFooterText).MaximumLength(500);
            RuleFor(x => x.Data.PrintPaperSize)
                .Must(v => v is "A4" or "A5" or "Letter")
                .WithMessage("Print paper size must be A4, A5, or Letter.");
            RuleFor(x => x.Data.PrintOrientation)
                .Must(v => v is "Portrait" or "Landscape")
                .WithMessage("Print orientation must be Portrait or Landscape.");
            RuleFor(x => x.Data.Currency)
                .Length(3).WithMessage("Currency must be a 3-letter ISO 4217 code.")
                .Must(code => code == null || CurrencyCodes.Contains(code.Trim().ToUpperInvariant()))
                .WithMessage("Unsupported currency code.");
        }

        private static readonly string[] CurrencyCodes =
        {
            "SAR", "USD", "EUR", "AED", "KWD", "QAR", "BHD", "OMR", "EGP", "JOD", "YER"
        };
    }
}
