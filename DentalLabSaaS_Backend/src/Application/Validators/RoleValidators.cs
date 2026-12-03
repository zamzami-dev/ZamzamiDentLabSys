using Application.Features.Roles;
using FluentValidation;

namespace Application.Validators
{
    public class CreateRoleValidator : AbstractValidator<CreateRoleCommand>
    {
        public CreateRoleValidator()
        {
            RuleFor(x => x.Data.Name)
                .NotEmpty().WithMessage("Role name is required.")
                .MinimumLength(2).WithMessage("Role name must be at least 2 characters.")
                .MaximumLength(100).WithMessage("Role name must not exceed 100 characters.");
            RuleFor(x => x.Data.Permissions).NotNull().WithMessage("Permissions are required.");
        }
    }

    public class UpdateRoleValidator : AbstractValidator<UpdateRoleCommand>
    {
        public UpdateRoleValidator()
        {
            RuleFor(x => x.Data.RoleID).GreaterThan(0);
            RuleFor(x => x.Data.Name)
                .NotEmpty().WithMessage("Role name is required.")
                .MinimumLength(2).WithMessage("Role name must be at least 2 characters.")
                .MaximumLength(100).WithMessage("Role name must not exceed 100 characters.");
            RuleFor(x => x.Data.Permissions).NotNull().WithMessage("Permissions are required.");
        }
    }
}
