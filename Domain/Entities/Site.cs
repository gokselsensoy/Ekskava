using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>Şantiye / iş. Puantaj, yakıt ve masraflar şantiyeye bağlanarak iş bazında kârlılık çıkarılır.</summary>
    public class Site : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public Guid? CustomerId { get; private set; }
        public string Name { get; private set; } = default!;
        public string? Address { get; private set; }
        public SiteStatus Status { get; private set; }
        public DateOnly? StartDate { get; private set; }
        public DateOnly? EndDate { get; private set; }
        /// <summary>Döküm sahası (hafriyatın döküldüğü yer).</summary>
        public string? DumpSite { get; private set; }
        /// <summary>Kamyon başına anlaşılan sefer ücreti (götürü işler için).</summary>
        public decimal? PricePerTrip { get; private set; }
        public string? Notes { get; private set; }

        private Site() { }

        public static Site Create(Guid companyId, string name)
        {
            var site = new Site { Id = Guid.NewGuid(), CompanyId = companyId, Status = SiteStatus.Active };
            site.Update(name, null, null, null, null, null, null, null);
            return site;
        }

        public void Update(string name, Guid? customerId, string? address, DateOnly? startDate, DateOnly? endDate, string? dumpSite, decimal? pricePerTrip, string? notes)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new BusinessRuleException("Şantiye adı boş olamaz.");
            if (startDate.HasValue && endDate.HasValue && endDate < startDate) throw new BusinessRuleException("Bitiş tarihi başlangıçtan önce olamaz.");
            if (pricePerTrip is < 0) throw new BusinessRuleException("Sefer ücreti negatif olamaz.");
            Name = name.Trim();
            CustomerId = customerId;
            Address = address;
            StartDate = startDate;
            EndDate = endDate;
            DumpSite = dumpSite;
            PricePerTrip = pricePerTrip;
            Notes = notes;
        }

        public void ChangeStatus(SiteStatus status) => Status = status;
    }
}
