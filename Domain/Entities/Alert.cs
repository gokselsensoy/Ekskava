using Domain.Enums;
using Domain.Events;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>Kural ihlali veya sistem uyarısı. Sahibi inceleyip kapatır.</summary>
    public class Alert : AuditableEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public AlertSource Source { get; private set; }
        public Guid? AlertRuleId { get; private set; }
        public AlertSeverity Severity { get; private set; }
        public string Title { get; private set; } = default!;
        public string Message { get; private set; } = default!;
        public RecordType? RecordType { get; private set; }
        public Guid? RecordId { get; private set; }
        public Guid? DriverId { get; private set; }
        public Guid? MachineId { get; private set; }
        public AlertStatus Status { get; private set; }
        public Guid? ResolvedBy { get; private set; }
        public DateTime? ResolvedAt { get; private set; }
        public string? ResolutionNote { get; private set; }

        private Alert() { }

        public static Alert Raise(Guid companyId, AlertSource source, AlertSeverity severity, string title, string message,
            Guid? alertRuleId = null, RecordType? recordType = null, Guid? recordId = null, Guid? driverId = null, Guid? machineId = null)
        {
            var alert = new Alert
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                Source = source,
                Severity = severity,
                Title = title,
                Message = message,
                AlertRuleId = alertRuleId,
                RecordType = recordType,
                RecordId = recordId,
                DriverId = driverId,
                MachineId = machineId,
                Status = AlertStatus.Open
            };
            alert.AddDomainEvent(new AlertRaisedDomainEvent(alert.Id, companyId, severity, title, message));
            return alert;
        }

        public void Close(AlertStatus status, Guid userId, string? note)
        {
            if (status == AlertStatus.Open) throw new BusinessRuleException("Geçersiz durum.");
            if (Status != AlertStatus.Open) throw new BusinessRuleException("Uyarı zaten kapatılmış.");
            Status = status;
            ResolvedBy = userId;
            ResolvedAt = DateTime.UtcNow;
            ResolutionNote = note;
        }

        public void Reopen()
        {
            Status = AlertStatus.Open;
            ResolvedBy = null;
            ResolvedAt = null;
            ResolutionNote = null;
        }
    }
}
