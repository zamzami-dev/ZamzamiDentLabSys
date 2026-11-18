using Application.Features.Cases.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class CreateCaseValidator : AbstractValidator<CreateCaseCommand>
    {
        public CreateCaseValidator()
        {
            RuleFor(x => x.Data.ClinicID).GreaterThan(0).WithMessage("يجب اختيار العيادة");
            RuleFor(x => x.Data.DentistID).GreaterThan(0).WithMessage("يجب اختيار الطبيب");
            RuleFor(x => x.Data.DueDate).GreaterThan(DateTime.Now).WithMessage("تاريخ التسليم يجب أن يكون في المستقبل");
            RuleFor(x => x.Data.Items).NotEmpty().WithMessage("يجب إضافة بند واحد على الأقل");
            RuleForEach(x => x.Data.Items).ChildRules(item =>
            {
                item.RuleFor(x => x.ProductID).GreaterThan(0).WithMessage("يجب اختيار المنتج");
                item.RuleFor(x => x.ToothNumbers).NotEmpty().WithMessage("يجب تحديد رقم/أرقام الأسنان");
                item.RuleFor(x => x.Quantity).GreaterThan((byte)0).WithMessage("الكمية يجب أن تكون أكبر من صفر");
            });
        }
    }
}