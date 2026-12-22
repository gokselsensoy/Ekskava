using Domain.Enums;
using Domain.SeedWork;
using Domain.ValueObjects;

namespace Domain.Events
{
    /// <summary>Operatör (veya yönetici) yeni bir kayıt girdi / güncelledi. Uyarı kuralları bu event ile çalışır.</summary>
    public record RecordSubmittedDomainEvent(RecordType RecordType, Guid RecordId, Guid CompanyId, Guid? DriverId, bool IsUpdate) : IDomainEvent;

    /// <summary>Sahibi/yönetici bir kaydı düzeltti. Değişiklik geçmişi bu event ile yazılır.</summary>
    public record RecordCorrectedDomainEvent(RecordType RecordType, Guid RecordId, Guid CompanyId, Guid? DriverId, IReadOnlyList<FieldChange> Changes, string Reason) : IDomainEvent;

    public record RecordApprovedDomainEvent(RecordType RecordType, Guid RecordId, Guid CompanyId, Guid? DriverId) : IDomainEvent;

    public record AlertRaisedDomainEvent(Guid AlertId, Guid CompanyId, AlertSeverity Severity, string Title, string Message) : IDomainEvent;
}
