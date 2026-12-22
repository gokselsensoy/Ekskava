using Application.Abstractions.QueryRepositories;
using Domain.Entities;
using Domain.Enums;
using Domain.SeedWork;
using Microsoft.Extensions.Logging;

namespace Application.Features.Alerts.Jobs
{
    /// <summary>
    /// Hangfire ile her sabah çalışır (tüm şirketler için):
    /// bakımı yaklaşan makineler, süresi dolmak üzere olan muayene/sigorta ve operatör belgeleri.
    /// </summary>
    public class DailyChecksJob
    {
        private readonly IDailyCheckQueryRepository _checkRepository;
        private readonly IAlertQueryRepository _alertQueryRepository;
        private readonly IRepository<Alert> _alertRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<DailyChecksJob> _logger;

        public DailyChecksJob(IDailyCheckQueryRepository checkRepository, IAlertQueryRepository alertQueryRepository,
            IRepository<Alert> alertRepository, IUnitOfWork unitOfWork, ILogger<DailyChecksJob> logger)
        {
            _checkRepository = checkRepository;
            _alertQueryRepository = alertQueryRepository;
            _alertRepository = alertRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task RunAsync()
        {
            var ct = CancellationToken.None;
            var today = Shared.Time.AppClock.Today;
            var created = 0;

            foreach (var m in await _checkRepository.GetServiceDueMachinesAsync(ct))
            {
                if (await _alertQueryRepository.HasOpenSystemAlertAsync(AlertSource.ServiceDue, null, m.MachineId, ct)) continue;
                var remaining = m.NextServiceAt - m.CurrentMeterReading;
                var text = remaining <= 0 ? $"bakım zamanı {Math.Abs(remaining):0.#} geçti" : $"bakıma {remaining:0.#} kaldı";
                _alertRepository.Add(Alert.Raise(m.CompanyId, AlertSource.ServiceDue, remaining <= 0 ? AlertSeverity.Critical : AlertSeverity.Warning,
                    "Bakım zamanı", $"{m.Name}: sayaç {m.CurrentMeterReading:0.#}, {text}.", machineId: m.MachineId));
                created++;
            }

            foreach (var d in await _checkRepository.GetExpiringDocumentsAsync(today, today.AddDays(30), ct))
            {
                if (await _alertQueryRepository.HasOpenSystemAlertAsync(AlertSource.DocumentExpiry, d.DriverId, d.MachineId, ct)) continue;
                var days = d.ExpiryDate.DayNumber - today.DayNumber;
                var when = days < 0 ? $"{-days} gün önce doldu" : days == 0 ? "bugün doluyor" : $"{days} gün sonra doluyor";
                _alertRepository.Add(Alert.Raise(d.CompanyId, AlertSource.DocumentExpiry, days <= 7 ? AlertSeverity.Critical : AlertSeverity.Warning,
                    $"{d.DocumentName} süresi", $"{d.OwnerName}: {d.DocumentName} {when} ({d.ExpiryDate:dd.MM.yyyy}).",
                    driverId: d.DriverId, machineId: d.MachineId));
                created++;
            }

            await _unitOfWork.SaveChangesAsync(ct);
            _logger.LogInformation("Günlük kontroller tamamlandı. Oluşturulan uyarı: {Count}", created);
        }
    }
}
