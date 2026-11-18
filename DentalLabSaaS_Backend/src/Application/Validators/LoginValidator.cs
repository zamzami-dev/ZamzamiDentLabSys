using Application.Features.Auth.Commands;
using FluentValidation;

namespace Application.Validators
{
    public class LoginValidator : AbstractValidator<LoginCommand>
    {
        public LoginValidator()
        {
            RuleFor(x => x.Request.Username).NotEmpty().WithMessage("اسم المستخدم مطلوب");
            RuleFor(x => x.Request.Password).NotEmpty().MinimumLength(6).WithMessage("كلمة المرور مطلوبة ويجب أن تكون 6 أحرف على الأقل");
        }
    }
}