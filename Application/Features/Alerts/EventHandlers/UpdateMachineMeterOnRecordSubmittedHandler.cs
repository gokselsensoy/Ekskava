using Domain.Entities;
using Domain.Enums;
using Domain.Events;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Alerts.EventHandlers
{
    /// <summary>
    /// Puantaj/yakıt girişindeki sayaç değeriyle makinenin güncel sayacını ilerletir.
    /// Sayaç makinenin bilinen değerinden geriye düşerse şüpheli durum uyarısı üretir.
    /// </summary>
    public class UpdateMachineMeterOnRecordSubmittedHandler : INotificationHandler<RecordSubmittedDomainEvent>
    {
        private readonly IRepository<WorkLog> _workLogRepository;
        private readonly IRepository<FuelEntry> _fuelRepository;
        private readonly IRepository<Machine> _machineRepository;
        private readonly IRepository<Alert> _alertRepository;

        public UpdateMachineMeterOnRecordSubmittedHandler(IRepository<WorkLog> workLogRepository, IRepository<FuelEntry> fuelRepository,
            IRepository<Machine> machineRepository, IRepository<Alert> alertRepository)
        {
            _workLogRepository = workLogRepository;
            _fuelRepository = fuelRepository;
            _machineRepository = machineRepository;
            _alertRepository = alertRepository;
        }

        public async Task Handle(RecordSubmittedDomainEvent e, CancellationToken ct)
        {
            Guid? machineId = null;
            decimal? reading = null;
            DateOnly date = default;

            if (e.RecordType == RecordType.WorkLog && await _workLogRepository.GetByIdAsync(e.RecordId, ct) is { } log)
                (machineId, reading, date) = (log.MachineId, log.MeterEnd, log.WorkDate);
            else if (e.RecordType == RecordType.FuelEntry && await _fuelRepository.GetByIdAsync(e.RecordId, ct) is { } fuel)
                (machineId, reading, date) = (fuel.MachineId, fuel.MeterReading, fuel.Date);

            if (machineId is null || reading is null) return;
            var machine = await _machineRepository.GetByIdAsync(machineId.Value, ct);
            if (machine is null) return;

            var current = machine.CurrentMeterReading;
            // Geçmiş tarihli girişler sayacı geri götürebilir; sadece son 2 güne ait girişlerde kontrol et.
            var isRecent = date >= DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2));
            if (!machine.TryAdvanceMeter(reading.Value) && isRecent && current - reading.Value > 1)
            {
                _alertRepository.Add(Alert.Raise(e.CompanyId, AlertSource.MeterRollback, AlertSeverity.Warning,
                    "Sayaç geri gitmiş",
                    $"{machine.Name}: girilen sayaç {reading:0.#}, makinenin bilinen son sayacı {current:0.#}. Yanlış giriş veya sayaç değişimi olabilir.",
                    recordType: e.RecordType, recordId: e.RecordId, driverId: e.DriverId, machineId: machine.Id));
            }
        }
    }
}
