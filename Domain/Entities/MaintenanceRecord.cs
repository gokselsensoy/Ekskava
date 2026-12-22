using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>Makine bakım / arıza kaydı.</summary>
    public class MaintenanceRecord : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public Guid MachineId { get; private set; }
        public DateOnly Date { get; private set; }
        public MaintenanceType Type { get; private set; }
        public decimal? MeterReading { get; private set; }
        public decimal Cost { get; private set; }
        public string? PerformedBy { get; private set; }
        public string? Description { get; private set; }
        /// <summary>Periyodik bakım sayacını sıfırlar mı?</summary>
        public bool ResetsServiceCounter { get; private set; }

        private MaintenanceRecord() { }

        public static MaintenanceRecord Create(Guid companyId, Guid machineId, DateOnly date, MaintenanceType type, decimal? meterReading, decimal cost, string? performedBy, string? description, bool resetsServiceCounter)
        {
            if (machineId == Guid.Empty) throw new BusinessRuleException("Makine seçilmelidir.");
            if (cost < 0) throw new BusinessRuleException("Maliyet negatif olamaz.");
            if (resetsServiceCounter && meterReading is null) throw new BusinessRuleException("Bakım sayacını sıfırlamak için sayaç değeri girilmelidir.");
            return new MaintenanceRecord
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                MachineId = machineId,
                Date = date,
                Type = type,
                MeterReading = meterReading,
                Cost = Math.Round(cost, 2),
                PerformedBy = performedBy,
                Description = description,
                ResetsServiceCounter = resetsServiceCounter
            };
        }
    }
}
