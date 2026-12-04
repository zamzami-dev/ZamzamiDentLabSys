using System;
using Application.Features.Inventory.Commands;
using Domain.Enums;
using FluentValidation;

namespace Application.Validators
{
    public class RecordInventoryMovementValidator : AbstractValidator<RecordInventoryMovementCommand>
    {
        public RecordInventoryMovementValidator()
        {
            RuleFor(x => x.Data.MaterialID).GreaterThan(0).WithMessage("A material is required.");
            RuleFor(x => x.Data.Qty)
                .GreaterThanOrEqualTo(0).WithMessage("Quantity cannot be negative.")
                .GreaterThan(0).When(x => x.Data.MovementType != MovementType.ADJUST)
                .WithMessage("Quantity must be greater than zero.");
            RuleFor(x => x.Data.UnitCost).GreaterThanOrEqualTo(0).WithMessage("Unit cost cannot be negative.");
            RuleFor(x => x.Data.MovementType)
                .Must(value => Enum.IsDefined(typeof(MovementType), value))
                .WithMessage("Invalid movement type.");
            RuleFor(x => x.Data.Reference).MaximumLength(100);
            RuleFor(x => x.Data.Notes).MaximumLength(500);
            RuleFor(x => x.Data.CaseID).GreaterThan(0).When(x => x.Data.CaseID.HasValue);
            RuleFor(x => x.Data.PurchaseID).GreaterThan(0).When(x => x.Data.PurchaseID.HasValue);
        }
    }
}
