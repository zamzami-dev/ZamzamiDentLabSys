using Application.Features.Products.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class AddProductMaterialValidator : AbstractValidator<AddProductMaterialCommand>
    {
        public AddProductMaterialValidator()
        {
            RuleFor(x => x.ProductID).GreaterThan(0);
            RuleFor(x => x.Data.MaterialID).GreaterThan(0).WithMessage("A material is required.");
            RuleFor(x => x.Data.QtyPerUnit).GreaterThan(0).WithMessage("Quantity per unit must be greater than zero.");
            RuleFor(x => x.Data.Notes).MaximumLength(300);
        }
    }

    public class UpdateProductMaterialValidator : AbstractValidator<UpdateProductMaterialCommand>
    {
        public UpdateProductMaterialValidator()
        {
            RuleFor(x => x.ProductID).GreaterThan(0);
            RuleFor(x => x.LineID).GreaterThan(0);
            RuleFor(x => x.Data.MaterialID).GreaterThan(0).WithMessage("A material is required.");
            RuleFor(x => x.Data.QtyPerUnit).GreaterThan(0).WithMessage("Quantity per unit must be greater than zero.");
            RuleFor(x => x.Data.Notes).MaximumLength(300);
        }
    }
}
