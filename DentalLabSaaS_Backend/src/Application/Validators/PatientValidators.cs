using System;
using Application.Features.Patients;
using FluentValidation;

namespace Application.Validators
{
    public class CreatePatientValidator : AbstractValidator<CreatePatientCommand>
    {
        public CreatePatientValidator()
        {
            RuleFor(x => x.Data.FirstName)
                .NotEmpty().WithMessage("First name is required.")
                .MinimumLength(2).WithMessage("First name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.LastName)
                .NotEmpty().WithMessage("Last name is required.")
                .MinimumLength(2).WithMessage("Last name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Notes).MaximumLength(1000);
            RuleFor(x => x.Data.DateOfBirth)
                .LessThanOrEqualTo(DateTime.Today)
                .When(x => x.Data.DateOfBirth.HasValue)
                .WithMessage("Date of birth cannot be in the future.");
            RuleFor(x => x.Data.ClinicID).GreaterThan(0).When(x => x.Data.ClinicID.HasValue);
        }
    }

    public class UpdatePatientValidator : AbstractValidator<UpdatePatientCommand>
    {
        public UpdatePatientValidator()
        {
            RuleFor(x => x.Data.PatientID).GreaterThan(0);
            RuleFor(x => x.Data.FirstName)
                .NotEmpty().WithMessage("First name is required.")
                .MinimumLength(2).WithMessage("First name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.LastName)
                .NotEmpty().WithMessage("Last name is required.")
                .MinimumLength(2).WithMessage("Last name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Notes).MaximumLength(1000);
            RuleFor(x => x.Data.DateOfBirth)
                .LessThanOrEqualTo(DateTime.Today)
                .When(x => x.Data.DateOfBirth.HasValue)
                .WithMessage("Date of birth cannot be in the future.");
            RuleFor(x => x.Data.ClinicID).GreaterThan(0).When(x => x.Data.ClinicID.HasValue);
        }
    }
}
