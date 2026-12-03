using Application.Features.WorkStages;
using FluentValidation;

namespace Application.Validators
{
    public class CreateWorkStageValidator : AbstractValidator<CreateWorkStageCommand>
    {
        public CreateWorkStageValidator()
        {
            RuleFor(x => x.Data.StageName)
                .NotEmpty().WithMessage("Stage name is required.")
                .MinimumLength(2).WithMessage("Stage name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.DefaultDuration)
                .GreaterThanOrEqualTo((short)0)
                .When(x => x.Data.DefaultDuration.HasValue)
                .WithMessage("Default duration cannot be negative.");
            RuleFor(x => x.Data.SortOrder)
                .InclusiveBetween((byte)1, (byte)255)
                .WithMessage("Sort order must be between 1 and 255.");
        }
    }

    public class UpdateWorkStageValidator : AbstractValidator<UpdateWorkStageCommand>
    {
        public UpdateWorkStageValidator()
        {
            RuleFor(x => x.Data.StageTypeID).GreaterThan(0);
            RuleFor(x => x.Data.StageName)
                .NotEmpty().WithMessage("Stage name is required.")
                .MinimumLength(2).WithMessage("Stage name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.DefaultDuration)
                .GreaterThanOrEqualTo((short)0)
                .When(x => x.Data.DefaultDuration.HasValue)
                .WithMessage("Default duration cannot be negative.");
            RuleFor(x => x.Data.SortOrder)
                .InclusiveBetween((byte)1, (byte)255)
                .WithMessage("Sort order must be between 1 and 255.");
        }
    }
}
