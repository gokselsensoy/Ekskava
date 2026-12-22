using Application.Abstractions.Messaging;

namespace Application.Features.Auth.Commands.ChangePassword
{
    public class ChangePasswordCommand : ICommand
    {
        public string CurrentPassword { get; set; } = default!;
        public string NewPassword { get; set; } = default!;
    }
}
