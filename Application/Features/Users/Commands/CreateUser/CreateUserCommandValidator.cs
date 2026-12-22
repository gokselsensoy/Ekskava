using Domain.Enums;
using FluentValidation;

namespace Application.Features.Users.Commands.CreateUser
{
    public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
    {
        public CreateUserCommandValidator()
        {
            RuleFor(x => x.Role).IsInEnum();
            RuleFor(x => x.Email).NotEmpty().WithMessage("E-posta gereklidir.");
            When(x => x.Role == UserRole.Driver, () =>
            {
                RuleFor(x => x.DriverId).NotEmpty().WithMessage("Operatör seçilmelidir.");
            }).Otherwise(() =>
            {
                RuleFor(x => x.FullName).NotEmpty().MaximumLength(150).WithMessage("Ad soyad gereklidir.");
                RuleFor(x => x.Password).NotEmpty().MinimumLength(6).WithMessage("Şifre en az 6 karakter olmalıdır.");
            });
        }
    }
}
