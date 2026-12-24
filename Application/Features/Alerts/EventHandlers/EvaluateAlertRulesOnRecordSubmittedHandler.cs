using Application.Abstractions.QueryRepositories;
using Application.Shared;
using Domain.Entities;
using Domain.Enums;
using Domain.Events;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace Application.Features.Alerts.EventHandlers
{
    /// <summary>
    /// Operatör bir kayıt girdiğinde/güncellediğinde sahibin kurallarını çalıştırır ve ihlal varsa uyarı üretir.
    /// Uyarılar aynı SaveChanges/transaction içinde kaydedilir.
    /// </summary>
    public class EvaluateAlertRulesOnRecordSubmittedHandler : INotificationHandler<RecordSubmittedDomainEvent>
    {
        private readonly IAlertRuleRepository _ruleRepository;
        private readonly IRepository<Alert> _alertRepository;
        private readonly IRepository<WorkLog> _workLogRepository;
        private readonly IRepository<FuelEntry> _fuelRepository;
        private readonly IRepository<Expense> _expenseRepository;
        private readonly IRepository<Machine> _machineRepository;
        private readonly IRepository<Driver> _driverRepository;
        private readonly IAlertQueryRepository _alertQueryRepository;
        private readonly ILogger<EvaluateAlertRulesOnRecordSubmittedHandler> _logger;

        public EvaluateAlertRulesOnRecordSubmittedHandler(IAlertRuleRepository ruleRepository, IRepository<Alert> alertRepository,
            IRepository<WorkLog> workLogRepository, IRepository<FuelEntry> fuelRepository, IRepository<Expense> expenseRepository,
            IRepository<Machine> machineRepository, IRepository<Driver> driverRepository, IAlertQueryRepository alertQueryRepository,
            ILogger<EvaluateAlertRulesOnRecordSubmittedHandler> logger)
        {
            _ruleRepository = ruleRepository;
            _alertRepository = alertRepository;
            _workLogRepository = workLogRepository;
            _fuelRepository = fuelRepository;
            _expenseRepository = expenseRepository;
            _machineRepository = machineRepository;
            _driverRepository = driverRepository;
            _alertQueryRepository = alertQueryRepository;
            _logger = logger;
        }

        public async Task Handle(RecordSubmittedDomainEvent e, CancellationToken ct)
        {
            var rules = await _ruleRepository.GetActiveRulesAsync(e.RecordType, ct);

            Guid? machineId = null;
            string recordLabel;
            var metricValues = new Dictionary<AlertMetric, decimal>();

            switch (e.RecordType)
            {
                case RecordType.WorkLog:
                {
                    var log = await _workLogRepository.GetByIdAsync(e.RecordId, ct);
                    if (log is null) return;
                    machineId = log.MachineId;
                    recordLabel = $"{log.WorkDate:dd.MM.yyyy} puantajı";
                    if (log.WorkedHours > 0) metricValues[AlertMetric.WorkLogHours] = log.WorkedHours;
                    // Kamyonun sayacı km'dir; saatle karşılaştırılmaz.
                    if (log.BillingUnit == BillingUnit.Hour && log.MeterDifference is { } diff) metricValues[AlertMetric.WorkLogMeterDifference] = Math.Abs(log.WorkedHours - diff);
                    if (log.TripCount is { } trips) metricValues[AlertMetric.WorkLogTripCount] = trips;

                    if (log.Pay.PayType == PayType.Undefined)
                        await RaiseMissingRateAlertAsync(log, ct);
                    break;
                }
                case RecordType.FuelEntry:
                {
                    var fuel = await _fuelRepository.GetByIdAsync(e.RecordId, ct);
                    if (fuel is null) return;
                    machineId = fuel.MachineId;
                    recordLabel = $"{fuel.Date:dd.MM.yyyy} yakıt girişi";
                    metricValues[AlertMetric.FuelLiters] = fuel.Liters;
                    metricValues[AlertMetric.FuelAmount] = fuel.TotalAmount;
                    metricValues[AlertMetric.FuelUnitPrice] = fuel.UnitPrice;
                    break;
                }
                default:
                {
                    var expense = await _expenseRepository.GetByIdAsync(e.RecordId, ct);
                    if (expense is null) return;
                    machineId = expense.MachineId;
                    recordLabel = $"{expense.Date:dd.MM.yyyy} masrafı";
                    metricValues[AlertMetric.ExpenseAmount] = expense.Amount;
                    break;
                }
            }

            if (rules.Count == 0) return;

            var machine = machineId is { } mid ? await _machineRepository.GetByIdAsync(mid, ct) : null;
            var driver = e.DriverId is { } did ? await _driverRepository.GetByIdAsync(did, ct) : null;
            var who = driver?.FullName ?? "Yönetici";
            var tr = CultureInfo.GetCultureInfo("tr-TR");

            foreach (var rule in rules.Where(r => r.AppliesTo(machine?.Type)))
            {
                if (!metricValues.TryGetValue(rule.Metric, out var value) || !rule.IsViolatedBy(value)) continue;

                // Operatör aynı kaydı güncellerse aynı kural için ikinci uyarı açılmasın.
                if (e.IsUpdate && await _alertQueryRepository.HasOpenAlertAsync(rule.Id, e.RecordId, ct)) continue;

                var op = rule.Operator == ComparisonOperator.GreaterThan ? "üzerinde" : "altında";
                var unit = Labels.Unit(rule.Metric);
                var message = $"{who} - {recordLabel}{(machine is null ? "" : $" ({machine.Name})")}: " +
                              $"{Labels.Of(rule.Metric)} {value.ToString("N2", tr)} {unit}, eşik {rule.Threshold.ToString("N2", tr)} {unit} {op}.";

                _alertRepository.Add(Alert.Raise(e.CompanyId, AlertSource.Rule, rule.Severity, rule.Name, message,
                    rule.Id, e.RecordType, e.RecordId, e.DriverId, machineId));
                _logger.LogInformation("Kural ihlali: {Rule} Kayıt: {RecordId}", rule.Name, e.RecordId);
            }
        }

        private async Task RaiseMissingRateAlertAsync(WorkLog log, CancellationToken ct)
        {
            if (await _alertQueryRepository.HasOpenSystemAlertAsync(AlertSource.MissingRate, log.DriverId, null, ct)) return;
            var driver = await _driverRepository.GetByIdAsync(log.DriverId, ct);
            _alertRepository.Add(Alert.Raise(log.CompanyId, AlertSource.MissingRate, AlertSeverity.Warning,
                "Ücreti tanımsız operatör",
                $"{driver?.FullName} için {log.WorkDate:dd.MM.yyyy} tarihinde geçerli bir ücret tanımı yok. Puantaj maliyeti 0 hesaplandı. " +
                "Ücret eklerken 'mevcut kayıtlara uygula' seçeneğini işaretleyebilirsiniz.",
                driverId: log.DriverId, recordType: RecordType.WorkLog, recordId: log.Id));
        }
    }
}
