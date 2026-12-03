using Application.Features.Users;
using FluentValidation;

namespace Application.Validators
{
    public class CreateUserValidator : AbstractValidator<CreateUserCommand>
    {
        public CreateUserValidator()
        {
            RuleFor(x => x.Data.Username)
                .NotEmpty().WithMessage("Username is required.")
                .MinimumLength(3).WithMessage("Username must be at least 3 characters.")
                .MaximumLength(50).WithMessage("Username must not exceed 50 characters.");
            RuleFor(x => x.Data.Password)
                .NotEmpty().WithMessage("Password is required.")
                .MinimumLength(6).WithMessage("Password must be at least 6 characters.")
                .MaximumLength(100).WithMessage("Password must not exceed 100 characters.");
            RuleFor(x => x.Data.FullName)
                .NotEmpty().WithMessage("Full name is required.")
                .MinimumLength(2).WithMessage("Full name must be at least 2 characters.")
                .MaximumLength(150);
            RuleFor(x => x.Data.Email).EmailAddress().WithMessage("Email must be a valid email address.").MaximumLength(150);
            RuleFor(x => x.Data.RoleId).GreaterThan(0).WithMessage("A role is required.");
        }
    }

    public class UpdateUserValidator : AbstractValidator<UpdateUserCommand>
    {
        public UpdateUserValidator()
        {
            RuleFor(x => x.Data.UserID).GreaterThan(0);
            RuleFor(x => x.Data.FullName)
                .NotEmpty().WithMessage("Full name is required.")
                .MinimumLength(2).WithMessage("Full name must be at least 2 characters.")
                .MaximumLength(150);
            RuleFor(x => x.Data.Email).EmailAddress().WithMessage("Email must be a valid email address.").MaximumLength(150);
            RuleFor(x => x.Data.RoleId).GreaterThan(0).WithMessage("A role is required.");
            RuleFor(x => x.Data.NewPassword)
                .MinimumLength(6).WithMessage("Password must be at least 6 characters.")
                .MaximumLength(100).WithMessage("Password must not exceed 100 characters.")
                .When(x => !string.IsNullOrWhiteSpace(x.Data.NewPassword));
        }
    }
}
