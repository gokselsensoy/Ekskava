using Application.Abstractions.Messaging;
using Application.Features.Auth.DTOs;

namespace Application.Features.Auth.Commands.Login
{
    public class LoginCommand : ICommand<AuthResponse>
    {
        public string PhoneNumber { get; set; } = default!;
        public string Password { get; set; } = default!;
    }
}
