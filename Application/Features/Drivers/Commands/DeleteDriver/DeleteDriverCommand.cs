using Application.Abstractions.Messaging;

namespace Application.Features.Drivers.Commands.DeleteDriver
{
    public class DeleteDriverCommand : ICommand
    {
        public Guid Id { get; set; }
    }
}
