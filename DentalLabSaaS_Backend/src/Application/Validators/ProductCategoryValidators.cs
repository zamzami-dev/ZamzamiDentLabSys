using Application.Features.Products.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class CreateProductCategoryValidator : AbstractValidator<CreateProductCategoryCommand>
    {
        public CreateProductCategoryValidator()
        {
            RuleFor(x => x.Data.CategoryName)
                .NotEmpty().WithMessage("Category name is required.")
                .MinimumLength(2).WithMessage("Category name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Description).MaximumLength(300);
        }
    }

    public class UpdateProductCategoryValidator : AbstractValidator<UpdateProductCategoryCommand>
    {
        public UpdateProductCategoryValidator()
        {
            RuleFor(x => x.Data.CategoryID).GreaterThan(0);
            RuleFor(x => x.Data.CategoryName)
                .NotEmpty().WithMessage("Category name is required.")
                .MinimumLength(2).WithMessage("Category name must be at least 2 characters.")
                .MaximumLength(100);
            RuleFor(x => x.Data.Description).MaximumLength(300);
        }
    }
}
