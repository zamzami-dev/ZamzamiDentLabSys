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
        }
    }
}
