using Application.Features.Products.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class CreateProductValidator : AbstractValidator<CreateProductCommand>
    {
        public CreateProductValidator()
        {
            RuleFor(x => x.Data.ProductCode)
                .NotEmpty().WithMessage("Product code is required.")
                .MaximumLength(50);
            RuleFor(x => x.Data.ProductName)
                .NotEmpty().WithMessage("Product name is required.")
                .MinimumLength(2).WithMessage("Product name must be at least 2 characters.")
                .MaximumLength(150);
            RuleFor(x => x.Data.Material).MaximumLength(100);
            RuleFor(x => x.Data.BasePrice).GreaterThanOrEqualTo(0).WithMessage("Base price cannot be negative.");
            RuleFor(x => x.Data.TurnaroundDays).InclusiveBetween((byte)0, (byte)255);
            RuleFor(x => x.Data.CategoryID).GreaterThan(0).When(x => x.Data.CategoryID.HasValue);
            RuleFor(x => x.Data.UnitID).GreaterThan(0).When(x => x.Data.UnitID.HasValue);
        }
    }

    public class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
    {
        public UpdateProductValidator()
        {
            RuleFor(x => x.Data.ProductID).GreaterThan(0);
            RuleFor(x => x.Data.ProductCode)
                .NotEmpty().WithMessage("Product code is required.")
                .MaximumLength(50);
            RuleFor(x => x.Data.ProductName)
                .NotEmpty().WithMessage("Product name is required.")
                .MinimumLength(2).WithMessage("Product name must be at least 2 characters.")
                .MaximumLength(150);
            RuleFor(x => x.Data.Material).MaximumLength(100);
            RuleFor(x => x.Data.BasePrice).GreaterThanOrEqualTo(0).WithMessage("Base price cannot be negative.");
            RuleFor(x => x.Data.TurnaroundDays).InclusiveBetween((byte)0, (byte)255);
            RuleFor(x => x.Data.CategoryID).GreaterThan(0).When(x => x.Data.CategoryID.HasValue);
            RuleFor(x => x.Data.UnitID).GreaterThan(0).When(x => x.Data.UnitID.HasValue);
        }
    }
}
