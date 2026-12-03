using Application.Features.Auth.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class ChangePasswordValidator : AbstractValidator<ChangePasswordCommandRequest>
    {
        public ChangePasswordValidator()
        {
            RuleFor(x => x.Data.UserID).GreaterThan(0);
            RuleFor(x => x.Data.CurrentPassword)
                .NotEmpty().WithMessage("Current password is required.");
            RuleFor(x => x.Data.NewPassword)
                .NotEmpty().WithMessage("New password is required.")
                .MinimumLength(6).WithMessage("New password must be at least 6 characters.")
                .MaximumLength(100).WithMessage("New password must not exceed 100 characters.")
                .NotEqual(x => x.Data.CurrentPassword)
                .WithMessage("New password must be different from the current password.");
        }
    }
}
