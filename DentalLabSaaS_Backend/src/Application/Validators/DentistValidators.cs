using Application.Features.Dentists;
using FluentValidation;

namespace Application.Validators
{
    public class CreateDentistValidator : AbstractValidator<CreateDentistCommand>
    {
        public CreateDentistValidator()
        {
            RuleFor(x => x.Data.FirstName)
                .NotEmpty().WithMessage("First name is required.")
                .MinimumLength(2).WithMessage("First name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.LastName)
                .NotEmpty().WithMessage("Last name is required.")
                .MinimumLength(2).WithMessage("Last name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Specialty).MaximumLength(100);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Email).EmailAddress().WithMessage("Email must be a valid email address.").MaximumLength(150);
            RuleFor(x => x.Data.LicenseNumber).MaximumLength(50);
            RuleFor(x => x.Data.ClinicID).GreaterThan(0).When(x => x.Data.ClinicID.HasValue);
        }
    }

    public class UpdateDentistValidator : AbstractValidator<UpdateDentistCommand>
    {
        public UpdateDentistValidator()
        {
            RuleFor(x => x.Data.DentistID).GreaterThan(0);
            RuleFor(x => x.Data.FirstName)
                .NotEmpty().WithMessage("First name is required.")
                .MinimumLength(2).WithMessage("First name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.LastName)
                .NotEmpty().WithMessage("Last name is required.")
                .MinimumLength(2).WithMessage("Last name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Specialty).MaximumLength(100);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Email).EmailAddress().WithMessage("Email must be a valid email address.").MaximumLength(150);
            RuleFor(x => x.Data.LicenseNumber).MaximumLength(50);
            RuleFor(x => x.Data.ClinicID).GreaterThan(0).When(x => x.Data.ClinicID.HasValue);
        }
    }
}
