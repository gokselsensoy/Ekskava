using FluentValidation;

namespace Application.Features.Drivers.Commands.CreateDriver
{
    public class CreateDriverCommandValidator : AbstractValidator<CreateDriverCommand>
    {
        public CreateDriverCommandValidator()
        {
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(150).WithMessage("Ad soyad gereklidir.");
            RuleFor(x => x.EmploymentType).IsInEnum();
            RuleFor(x => x.Account!.Email).NotEmpty().When(x => x.Account != null).WithMessage("Hesap için e-posta gereklidir.");
            When(x => x.InitialRate != null, () =>
            {
                RuleFor(x => x.InitialRate!.Amount).GreaterThan(0).WithMessage("Ücret 0'dan büyük olmalıdır.");
                RuleFor(x => x.InitialRate!.PayType).IsInEnum().NotEqual(Domain.Enums.PayType.Undefined).WithMessage("Ücret tipi seçilmelidir.");
            });
        }
    }
}
