using Application.Abstractions.Messaging;
using Application.Features.Machines.DTOs;

namespace Application.Features.Machines.Commands.CreateMachine
{
    public class CreateMachineCommand : MachineInput, ICommand<Guid>
    {
    }
}
