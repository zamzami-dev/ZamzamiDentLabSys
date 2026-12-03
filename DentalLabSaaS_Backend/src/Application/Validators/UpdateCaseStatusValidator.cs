using System;
using Application.Features.Cases.Commands;
using Domain.Enums;
using FluentValidation;

namespace Application.Validators
{
    public class UpdateCaseStatusValidator : AbstractValidator<UpdateCaseStatusCommand>
    {
        public UpdateCaseStatusValidator()
        {
            RuleFor(x => x.CaseID).GreaterThan(0);
            RuleFor(x => x.Status)
                .Must(value => Enum.IsDefined(typeof(CaseStatus), value))
                .WithMessage("Invalid case status.");
            RuleFor(x => x.Remarks).MaximumLength(500);
        }
    }
}
