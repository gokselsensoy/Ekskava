using FluentValidation;

namespace Application.Features.Auth.Commands.Login
{
    public class LoginCommandValidator : AbstractValidator<LoginCommand>
    {
        public LoginCommandValidator()
        {
            RuleFor(x => x.Login).NotEmpty().WithMessage("E-posta veya kullanıcı adı gereklidir.");
            RuleFor(x => x.Password).NotEmpty().WithMessage("Şifre gereklidir.");
        }
    }
}
