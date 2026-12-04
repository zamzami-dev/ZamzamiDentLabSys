using Application.Features.Suppliers.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class CreateSupplierValidator : AbstractValidator<CreateSupplierCommand>
    {
        public CreateSupplierValidator()
        {
            RuleFor(x => x.Data.SupplierName)
                .NotEmpty().WithMessage("Supplier name is required.")
                .MinimumLength(2).WithMessage("Supplier name must be at least 2 characters.")
                .MaximumLength(150);
            RuleFor(x => x.Data.ContactPerson).MaximumLength(150);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Data.Email));
            RuleFor(x => x.Data.Address).MaximumLength(300);
        }
    }

    public class UpdateSupplierValidator : AbstractValidator<UpdateSupplierCommand>
    {
        public UpdateSupplierValidator()
        {
            RuleFor(x => x.Data.SupplierID).GreaterThan(0);
            RuleFor(x => x.Data.SupplierName)
                .NotEmpty().WithMessage("Supplier name is required.")
                .MinimumLength(2).WithMessage("Supplier name must be at least 2 characters.")
                .MaximumLength(150);
            RuleFor(x => x.Data.ContactPerson).MaximumLength(150);
            RuleFor(x => x.Data.Phone).MaximumLength(30);
            RuleFor(x => x.Data.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Data.Email));
            RuleFor(x => x.Data.Address).MaximumLength(300);
        }
    }
}
