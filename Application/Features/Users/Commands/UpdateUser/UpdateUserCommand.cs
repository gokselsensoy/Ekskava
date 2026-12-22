using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.Features.Users.Commands.UpdateUser
{
    public class UpdateUserCommand : ICommand
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = default!;
        public string? Email { get; set; }
        public UserRole Role { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
