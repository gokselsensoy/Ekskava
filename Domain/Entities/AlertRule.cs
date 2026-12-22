using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>
    /// Sahibin koyduğu kural: "3000 TL üzeri yakıt girilirse beni uyar", "10 saat üstü çalışma girilirse uyar" gibi.
    /// </summary>
    public class AlertRule : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public string Name { get; private set; } = default!;
        public AlertMetric Metric { get; private set; }
        public ComparisonOperator Operator { get; private set; }
        public decimal Threshold { get; private set; }
        public AlertSeverity Severity { get; private set; }
        /// <summary>Sadece belirli makine tipine uygula (örn. sadece kamyonlar). Boşsa hepsine.</summary>
        public MachineType? MachineType { get; private set; }

        private AlertRule() { }

        public static AlertRule Create(Guid companyId, string name, AlertMetric metric, ComparisonOperator op, decimal threshold, AlertSeverity severity, MachineType? machineType)
        {
            var rule = new AlertRule { Id = Guid.NewGuid(), CompanyId = companyId };
            rule.Update(name, metric, op, threshold, severity, machineType);
            return rule;
        }

        public void Update(string name, AlertMetric metric, ComparisonOperator op, decimal threshold, AlertSeverity severity, MachineType? machineType)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new BusinessRuleException("Kural adı boş olamaz.");
            if (threshold < 0) throw new BusinessRuleException("Eşik değeri negatif olamaz.");
            Name = name.Trim();
            Metric = metric;
            Operator = op;
            Threshold = threshold;
            Severity = severity;
            MachineType = machineType;
        }

        public void SetActive(bool active) => IsActive = active;

        public bool AppliesTo(MachineType? machineType) => MachineType is null || MachineType == machineType;

        public bool IsViolatedBy(decimal value) => Operator switch
        {
            ComparisonOperator.GreaterThan => value > Threshold,
            ComparisonOperator.LessThan => value < Threshold,
            _ => false
        };

        public static RecordType RecordTypeOf(AlertMetric metric) => metric switch
        {
            AlertMetric.WorkLogHours or AlertMetric.WorkLogMeterDifference or AlertMetric.WorkLogTripCount => RecordType.WorkLog,
            AlertMetric.FuelLiters or AlertMetric.FuelAmount or AlertMetric.FuelUnitPrice => RecordType.FuelEntry,
            _ => RecordType.Expense
        };
    }
}
