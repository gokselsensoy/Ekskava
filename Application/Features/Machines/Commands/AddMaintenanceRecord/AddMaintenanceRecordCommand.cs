using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.Features.Machines.Commands.AddMaintenanceRecord
{
    public class AddMaintenanceRecordCommand : ICommand<Guid>
    {
        public Guid MachineId { get; set; }
        public DateOnly Date { get; set; }
        public MaintenanceType Type { get; set; }
        public decimal? MeterReading { get; set; }
        public decimal Cost { get; set; }
        public string? PerformedBy { get; set; }
        public string? Description { get; set; }
        /// <summary>Periyodik bakım yapıldı: bir sonraki bakım bu sayaçtan itibaren hesaplanır.</summary>
        public bool ResetsServiceCounter { get; set; }
    }
}
