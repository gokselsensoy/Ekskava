using Domain.Enums;
using Domain.SeedWork;
using Domain.ValueObjects;

namespace Domain.Entities
{
    /// <summary>
    /// Bir kayıtta yapılan düzeltmenin değiştirilemez geçmişi: kim, ne zaman, neden, hangi alanı neyden neye.
    /// </summary>
    public class RecordRevision : Entity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public RecordType RecordType { get; private set; }
        public Guid RecordId { get; private set; }
        public Guid? ChangedBy { get; private set; }
        public DateTime ChangedAt { get; private set; }
        public string Reason { get; private set; } = default!;
        public List<FieldChange> Changes { get; private set; } = new();

        private RecordRevision() { }

        public static RecordRevision Create(Guid companyId, RecordType recordType, Guid recordId, Guid? changedBy, string reason, IEnumerable<FieldChange> changes)
            => new()
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                RecordType = recordType,
                RecordId = recordId,
                ChangedBy = changedBy,
                ChangedAt = DateTime.UtcNow,
                Reason = reason,
                Changes = changes.ToList()
            };
    }
}
