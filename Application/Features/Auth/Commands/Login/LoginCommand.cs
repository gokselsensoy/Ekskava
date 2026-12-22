using Application.Abstractions.Messaging;
using Application.Features.Auth.DTOs;

namespace Application.Features.Auth.Commands.Login
{
    public class LoginCommand : ICommand<AuthResponse>
    {
        /// <summary>Patron / yönetici: e-posta. Operatör: kullanıcı adı.</summary>
        public string Login { get; set; } = default!;
        public string Password { get; set; } = default!;
    }
}
