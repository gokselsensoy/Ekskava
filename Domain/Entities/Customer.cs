using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>İşveren / müşteri (müteahhit, belediye, şahıs vb.).</summary>
    public class Customer : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public string Name { get; private set; } = default!;
        public string? ContactName { get; private set; }
        public string? Phone { get; private set; }
        public string? TaxNumber { get; private set; }
        public string? Notes { get; private set; }

        private Customer() { }

        public static Customer Create(Guid companyId, string name, string? contactName, string? phone, string? taxNumber, string? notes)
        {
            var c = new Customer { Id = Guid.NewGuid(), CompanyId = companyId };
            c.Update(name, contactName, phone, taxNumber, notes);
            return c;
        }

        public void Update(string name, string? contactName, string? phone, string? taxNumber, string? notes)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new BusinessRuleException("Müşteri adı boş olamaz.");
            Name = name.Trim();
            ContactName = contactName;
            Phone = phone;
            TaxNumber = taxNumber;
            Notes = notes;
        }
    }
}
