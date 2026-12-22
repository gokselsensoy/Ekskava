using Application.Abstractions.Messaging;

namespace Application.Features.Machines.Commands.DeleteMaintenanceRecord
{
    public class DeleteMaintenanceRecordCommand : ICommand
    {
        public Guid Id { get; set; }
    }
}
