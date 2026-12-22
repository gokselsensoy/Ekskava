using FluentValidation;

namespace Application.Features.Auth.Commands.RegisterCompany
{
    public class RegisterCompanyCommandValidator : AbstractValidator<RegisterCompanyCommand>
    {
        public RegisterCompanyCommandValidator()
        {
            RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(200).WithMessage("Şirket adı gereklidir.");
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(150).WithMessage("Ad soyad gereklidir.");
            RuleFor(x => x.Email).NotEmpty().WithMessage("E-posta gereklidir.");
            RuleFor(x => x.Password).NotEmpty().MinimumLength(6).WithMessage("Şifre en az 6 karakter olmalıdır.");
        }
    }
}
