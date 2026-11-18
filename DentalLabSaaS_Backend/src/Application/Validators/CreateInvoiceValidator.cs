using Application.Features.Invoices.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class CreateInvoiceValidator : AbstractValidator<CreateInvoiceCommand>
    {
        public CreateInvoiceValidator()
        {
            RuleFor(x => x.Data.ClinicID).GreaterThan(0).WithMessage("يجب اختيار العيادة");
            RuleFor(x => x.Data.DueDate).GreaterThan(DateTime.Now).WithMessage("تاريخ الاستحقاق يجب أن يكون في المستقبل");
            RuleFor(x => x.Data.Lines).NotEmpty().WithMessage("يجب إضافة بند واحد على الأقل");
            RuleForEach(x => x.Data.Lines).ChildRules(line =>
            {
                line.RuleFor(x => x.Description).NotEmpty().WithMessage("الوصف مطلوب");
                line.RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("الكمية يجب أن تكون أكبر من صفر");
                line.RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0).WithMessage("السعر يجب أن يكون صفر أو أكبر");
            });
        }
    }
}