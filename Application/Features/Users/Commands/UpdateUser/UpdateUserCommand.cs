using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.Features.Users.Commands.UpdateUser
{
    public class UpdateUserCommand : ICommand
    {
        public Guid Id { get; set; }
        /// <summary>Yalnızca patron / yönetici hesaplarında kullanılır; operatörün adı operatör kartından gelir.</summary>
        public string? FullName { get; set; }
        public string Email { get; set; } = default!;
        public string? Username { get; set; }
        public UserRole Role { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
