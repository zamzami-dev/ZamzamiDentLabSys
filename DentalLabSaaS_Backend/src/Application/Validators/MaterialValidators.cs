using Application.Features.Inventory;
using Application.Features.Inventory.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class CreateMaterialValidator : AbstractValidator<CreateMaterialCommand>
    {
        public CreateMaterialValidator()
        {
            RuleFor(x => x.Data.MaterialName)
                .NotEmpty().WithMessage("Material name is required.")
                .MinimumLength(2).WithMessage("Material name must be at least 2 characters.")
                .MaximumLength(150);
            RuleFor(x => x.Data.Unit)
                .NotEmpty().When(x => !x.Data.UnitID.HasValue).WithMessage("Unit is required.")
                .MaximumLength(50);
            RuleFor(x => x.Data.UnitID).GreaterThan(0).When(x => x.Data.UnitID.HasValue);
            RuleFor(x => x.Data.MinStockLevel).GreaterThanOrEqualTo(0).WithMessage("Minimum stock level cannot be negative.");
            RuleFor(x => x.Data.ReorderQty).GreaterThanOrEqualTo(0).WithMessage("Reorder quantity cannot be negative.");
            RuleFor(x => x.Data.UnitCost).GreaterThanOrEqualTo(0).WithMessage("Unit cost cannot be negative.");
            RuleFor(x => x.Data.SupplierID).GreaterThan(0).When(x => x.Data.SupplierID.HasValue);
        }
    }

    public class UpdateMaterialValidator : AbstractValidator<UpdateMaterialCommand>
    {
        public UpdateMaterialValidator()
        {
            RuleFor(x => x.Data.MaterialID).GreaterThan(0);
            RuleFor(x => x.Data.MaterialName)
                .NotEmpty().WithMessage("Material name is required.")
                .MinimumLength(2).WithMessage("Material name must be at least 2 characters.")
                .MaximumLength(150);
            RuleFor(x => x.Data.Unit)
                .NotEmpty().When(x => !x.Data.UnitID.HasValue).WithMessage("Unit is required.")
                .MaximumLength(50);
            RuleFor(x => x.Data.UnitID).GreaterThan(0).When(x => x.Data.UnitID.HasValue);
            RuleFor(x => x.Data.MinStockLevel).GreaterThanOrEqualTo(0).WithMessage("Minimum stock level cannot be negative.");
            RuleFor(x => x.Data.ReorderQty).GreaterThanOrEqualTo(0).WithMessage("Reorder quantity cannot be negative.");
            RuleFor(x => x.Data.UnitCost).GreaterThanOrEqualTo(0).WithMessage("Unit cost cannot be negative.");
            RuleFor(x => x.Data.SupplierID).GreaterThan(0).When(x => x.Data.SupplierID.HasValue);
        }
    }
}
