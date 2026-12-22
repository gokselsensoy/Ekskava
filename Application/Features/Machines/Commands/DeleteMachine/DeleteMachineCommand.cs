using Application.Abstractions.Messaging;

namespace Application.Features.Machines.Commands.DeleteMachine
{
    public class DeleteMachineCommand : ICommand
    {
        public Guid Id { get; set; }
    }
}
