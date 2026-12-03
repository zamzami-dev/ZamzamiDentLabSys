using System;
using Application.Features.Technicians;
using FluentValidation;

namespace Application.Validators
{
    public class CreateTechnicianValidator : AbstractValidator<CreateTechnicianCommand>
    {
        public CreateTechnicianValidator()
        {
            RuleFor(x => x.Data.FirstName)
                .NotEmpty().WithMessage("First name is required.")
                .MinimumLength(2).WithMessage("First name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.LastName)
                .NotEmpty().WithMessage("Last name is required.")
                .MinimumLength(2).WithMessage("Last name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Specialization).MaximumLength(100);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Email).EmailAddress().WithMessage("Email must be a valid email address.").MaximumLength(150);
            RuleFor(x => x.Data.HourlyRate).GreaterThanOrEqualTo(0).WithMessage("Hourly rate cannot be negative.");
            RuleFor(x => x.Data.HiredAt)
                .LessThanOrEqualTo(DateTime.Today)
                .When(x => x.Data.HiredAt.HasValue)
                .WithMessage("Hire date cannot be in the future.");
        }
    }

    public class UpdateTechnicianValidator : AbstractValidator<UpdateTechnicianCommand>
    {
        public UpdateTechnicianValidator()
        {
            RuleFor(x => x.Data.TechnicianID).GreaterThan(0);
            RuleFor(x => x.Data.FirstName)
                .NotEmpty().WithMessage("First name is required.")
                .MinimumLength(2).WithMessage("First name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.LastName)
                .NotEmpty().WithMessage("Last name is required.")
                .MinimumLength(2).WithMessage("Last name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Specialization).MaximumLength(100);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Email).EmailAddress().WithMessage("Email must be a valid email address.").MaximumLength(150);
            RuleFor(x => x.Data.HourlyRate).GreaterThanOrEqualTo(0).WithMessage("Hourly rate cannot be negative.");
            RuleFor(x => x.Data.HiredAt)
                .LessThanOrEqualTo(DateTime.Today)
                .When(x => x.Data.HiredAt.HasValue)
                .WithMessage("Hire date cannot be in the future.");
        }
    }
}
