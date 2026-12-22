using Application.Abstractions.Messaging;
using Application.Features.Machines.DTOs;

namespace Application.Features.Machines.Commands.UpdateMachine
{
    public class UpdateMachineCommand : MachineInput, ICommand
    {
        public Guid Id { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
