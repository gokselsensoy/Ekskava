using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.Features.Users.Commands.CreateUser
{
    /// <summary>
    /// Kullanıcı hesabı açar. Role=Driver ise DriverId zorunludur ve hesap o operatör kartına bağlanır.
    /// </summary>
    public class CreateUserCommand : ICommand<Guid>
    {
        public string FullName { get; set; } = default!;
        public string PhoneNumber { get; set; } = default!;
        public string? Email { get; set; }
        public string Password { get; set; } = default!;
        public UserRole Role { get; set; }
        public Guid? DriverId { get; set; }
    }
}
