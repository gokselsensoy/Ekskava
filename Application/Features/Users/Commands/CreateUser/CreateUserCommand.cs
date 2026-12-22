using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.Features.Users.Commands.CreateUser
{
    /// <summary>
    /// Role=Driver: hesabı olmayan bir operatör kartına hesap açar ya da mevcut hesabı bağlar (kullanıcı adı ile giriş).
    /// Diğer roller: e-posta ile giriş yapan yönetici / patron hesabı açar.
    /// </summary>
    public class CreateUserCommand : ICommand<Guid>
    {
        public string? FullName { get; set; }
        public string Email { get; set; } = default!;
        public string? Username { get; set; }
        /// <summary>Mevcut operatör hesabı bağlanırken boş bırakılır.</summary>
        public string? Password { get; set; }
        public UserRole Role { get; set; }
        public Guid? DriverId { get; set; }
    }
}
