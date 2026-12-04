using Application.Features.Units.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class CreateUnitValidator : AbstractValidator<CreateUnitCommand>
    {
        public CreateUnitValidator()
        {
            RuleFor(x => x.Data.Name)
                .NotEmpty().WithMessage("Unit name is required.")
                .MinimumLength(1).WithMessage("Unit name must be at least 1 character.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Symbol).MaximumLength(20);
        }
    }

    public class UpdateUnitValidator : AbstractValidator<UpdateUnitCommand>
    {
        public UpdateUnitValidator()
        {
            RuleFor(x => x.Data.UnitID).GreaterThan(0);
            RuleFor(x => x.Data.Name)
                .NotEmpty().WithMessage("Unit name is required.")
                .MinimumLength(1).WithMessage("Unit name must be at least 1 character.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Symbol).MaximumLength(20);
        }
    }
}
