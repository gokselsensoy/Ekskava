using Application.Abstractions.Messaging;

namespace Application.Features.Users.Commands.ResetUserPassword
{
    /// <summary>Operatör şifresini unuttuğunda yöneticinin yeni geçici şifre vermesi.</summary>
    public class ResetUserPasswordCommand : ICommand
    {
        public Guid Id { get; set; }
        public string NewPassword { get; set; } = default!;
    }
}
