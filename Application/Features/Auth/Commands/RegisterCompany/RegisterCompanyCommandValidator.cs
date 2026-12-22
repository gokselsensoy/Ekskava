using FluentValidation;

namespace Application.Features.Auth.Commands.RegisterCompany
{
    public class RegisterCompanyCommandValidator : AbstractValidator<RegisterCompanyCommand>
    {
        public RegisterCompanyCommandValidator()
        {
            RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(200).WithMessage("Şirket adı gereklidir.");
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(150).WithMessage("Ad soyad gereklidir.");
            RuleFor(x => x.PhoneNumber).NotEmpty().WithMessage("Telefon gereklidir.");
            RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email)).WithMessage("E-posta geçersiz.");
            RuleFor(x => x.Password).NotEmpty().MinimumLength(6).WithMessage("Şifre en az 6 karakter olmalıdır.");
        }
    }
}
