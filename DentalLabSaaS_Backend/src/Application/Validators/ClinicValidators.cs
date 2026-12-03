using Application.Features.Clinics.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class CreateClinicValidator : AbstractValidator<CreateClinicCommand>
    {
        public CreateClinicValidator()
        {
            RuleFor(x => x.Data.ClinicName)
                .NotEmpty().WithMessage("Clinic name is required.")
                .MinimumLength(2).WithMessage("Clinic name must be at least 2 characters.")
                .MaximumLength(150).WithMessage("Clinic name must not exceed 150 characters.");
            RuleFor(x => x.Data.ContactPerson).MaximumLength(150);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Email).EmailAddress().WithMessage("Email must be a valid email address.").MaximumLength(150);
            RuleFor(x => x.Data.Address).MaximumLength(250);
            RuleFor(x => x.Data.TaxNumber).MaximumLength(50);
            RuleFor(x => x.Data.CreditLimit).GreaterThanOrEqualTo(0).WithMessage("Credit limit cannot be negative.");
        }
    }

    public class UpdateClinicValidator : AbstractValidator<UpdateClinicCommand>
    {
        public UpdateClinicValidator()
        {
            RuleFor(x => x.Data.ClinicID).GreaterThan(0);
            RuleFor(x => x.Data.ClinicName)
                .NotEmpty().WithMessage("Clinic name is required.")
                .MinimumLength(2).WithMessage("Clinic name must be at least 2 characters.")
                .MaximumLength(150).WithMessage("Clinic name must not exceed 150 characters.");
            RuleFor(x => x.Data.ContactPerson).MaximumLength(150);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Email).EmailAddress().WithMessage("Email must be a valid email address.").MaximumLength(150);
            RuleFor(x => x.Data.Address).MaximumLength(250);
            RuleFor(x => x.Data.TaxNumber).MaximumLength(50);
            RuleFor(x => x.Data.CreditLimit).GreaterThanOrEqualTo(0).WithMessage("Credit limit cannot be negative.");
        }
    }
}
