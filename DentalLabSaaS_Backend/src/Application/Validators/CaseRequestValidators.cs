using Application.Features.CaseRequests;
using FluentValidation;
using System;

namespace Application.Validators
{
    public class CreateCaseRequestValidator : AbstractValidator<CreateCaseRequestCommand>
    {
        public CreateCaseRequestValidator()
        {
            RuleFor(x => x.Data.DueDate)
                .GreaterThan(DateTime.Today)
                .WithMessage("Due date must be after today.");
            RuleFor(x => x.Data.Priority).IsInEnum();
            RuleFor(x => x.Data.ImpressionType).MaximumLength(40);
            RuleFor(x => x.Data.ClinicalNotes).MaximumLength(1000);
            RuleFor(x => x.Data.SpecialInstructions).MaximumLength(500);
            RuleFor(x => x.Data.Items)
                .NotEmpty()
                .WithMessage("At least one request item is required.");
            RuleForEach(x => x.Data.Items).SetValidator(new CaseRequestItemValidator());
        }
    }

    public class UpdateCaseRequestValidator : AbstractValidator<UpdateCaseRequestCommand>
    {
        public UpdateCaseRequestValidator()
        {
            RuleFor(x => x.CaseRequestID).GreaterThan(0);
            RuleFor(x => x.Data.DueDate)
                .GreaterThan(DateTime.Today)
                .WithMessage("Due date must be after today.");
            RuleFor(x => x.Data.Priority).IsInEnum();
            RuleFor(x => x.Data.ImpressionType).MaximumLength(40);
            RuleFor(x => x.Data.ClinicalNotes).MaximumLength(1000);
            RuleFor(x => x.Data.SpecialInstructions).MaximumLength(500);
            RuleFor(x => x.Data.Items)
                .NotEmpty()
                .WithMessage("At least one request item is required.");
            RuleForEach(x => x.Data.Items).SetValidator(new CaseRequestItemValidator());
        }
    }

    public class CaseRequestItemValidator : AbstractValidator<Application.DTOs.CreateCaseRequestItemData>
    {
        public CaseRequestItemValidator()
        {
            RuleFor(x => x.ProductID).GreaterThan(0).WithMessage("A product is required.");
            RuleFor(x => x.ToothNumbers)
                .NotEmpty().WithMessage("Tooth numbers are required.")
                .MaximumLength(100);
            RuleFor(x => x.ShadeNote).MaximumLength(100);
            RuleFor(x => x.Quantity).GreaterThan((byte)0).WithMessage("Quantity must be greater than zero.");
            RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0).When(x => x.UnitPrice.HasValue);
            RuleFor(x => x.Notes).MaximumLength(500);
        }
    }

    public class RejectCaseRequestValidator : AbstractValidator<RejectCaseRequestCommand>
    {
        public RejectCaseRequestValidator()
        {
            RuleFor(x => x.CaseRequestID).GreaterThan(0);
            RuleFor(x => x.Reason)
                .NotEmpty().WithMessage("Rejection reason is required.")
                .MaximumLength(1000);
        }
    }

    public class CancelCaseRequestValidator : AbstractValidator<CancelCaseRequestCommand>
    {
        public CancelCaseRequestValidator()
        {
            RuleFor(x => x.CaseRequestID).GreaterThan(0);
        }
    }

    public class AcceptCaseRequestValidator : AbstractValidator<AcceptCaseRequestCommand>
    {
        public AcceptCaseRequestValidator()
        {
            RuleFor(x => x.CaseRequestID).GreaterThan(0);
        }
    }
}
