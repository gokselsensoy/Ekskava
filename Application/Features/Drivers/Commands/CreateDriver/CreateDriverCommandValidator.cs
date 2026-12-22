using FluentValidation;

namespace Application.Features.Drivers.Commands.CreateDriver
{
    public class CreateDriverCommandValidator : AbstractValidator<CreateDriverCommand>
    {
        public CreateDriverCommandValidator()
        {
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(150).WithMessage("Ad soyad gereklidir.");
            RuleFor(x => x.EmploymentType).IsInEnum();
            RuleFor(x => x.PhoneNumber).NotEmpty().When(x => x.CreateAccount).WithMessage("Hesap açmak için telefon gereklidir.");
            RuleFor(x => x.AccountPassword).NotEmpty().MinimumLength(6).When(x => x.CreateAccount).WithMessage("Şifre en az 6 karakter olmalıdır.");
            When(x => x.InitialRate != null, () =>
            {
                RuleFor(x => x.InitialRate!.Amount).GreaterThan(0).WithMessage("Ücret 0'dan büyük olmalıdır.");
                RuleFor(x => x.InitialRate!.PayType).IsInEnum().NotEqual(Domain.Enums.PayType.Undefined).WithMessage("Ücret tipi seçilmelidir.");
            });
        }
    }
}
