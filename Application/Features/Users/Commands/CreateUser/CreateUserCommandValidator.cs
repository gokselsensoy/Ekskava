using Domain.Enums;
using FluentValidation;

namespace Application.Features.Users.Commands.CreateUser
{
    public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
    {
        public CreateUserCommandValidator()
        {
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(150).WithMessage("Ad soyad gereklidir.");
            RuleFor(x => x.PhoneNumber).NotEmpty().WithMessage("Telefon gereklidir.");
            RuleFor(x => x.Password).NotEmpty().MinimumLength(6).WithMessage("Şifre en az 6 karakter olmalıdır.");
            RuleFor(x => x.Role).IsInEnum();
            RuleFor(x => x.DriverId).NotEmpty().When(x => x.Role == UserRole.Driver).WithMessage("Operatör seçilmelidir.");
        }
    }
}
