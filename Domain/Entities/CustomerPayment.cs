using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>
    /// Müşteriden alınan para (tahsilat). Peşinat da bir tahsilattır: iş yapılmadan önce alınır,
    /// yapılan işin tutarından düşülür; iş peşinatı geçmediyse fark müşterinin alacağı olarak kalır.
    /// </summary>
    public class CustomerPayment : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public Guid CustomerId { get; private set; }
        /// <summary>Boşsa ödeme müşterinin tüm işlerine sayılır.</summary>
        public Guid? SiteId { get; private set; }
        public DateOnly Date { get; private set; }
        public CustomerPaymentType Type { get; private set; }
        public decimal Amount { get; private set; }
        public PaymentMethod Method { get; private set; }
        public string? Description { get; private set; }

        private CustomerPayment() { }

        public static CustomerPayment Create(Guid companyId, Guid customerId, Guid? siteId, DateOnly date, CustomerPaymentType type, decimal amount, PaymentMethod method, string? description)
        {
            var p = new CustomerPayment { Id = Guid.NewGuid(), CompanyId = companyId };
            p.Update(customerId, siteId, date, type, amount, method, description);
            return p;
        }

        public void Update(Guid customerId, Guid? siteId, DateOnly date, CustomerPaymentType type, decimal amount, PaymentMethod method, string? description)
        {
            if (customerId == Guid.Empty) throw new BusinessRuleException("Müşteri seçilmelidir.");
            if (amount <= 0) throw new BusinessRuleException("Tutar 0'dan büyük olmalıdır.");
            if (method is not (PaymentMethod.Cash or PaymentMethod.BankTransfer or PaymentMethod.CompanyCard))
                throw new BusinessRuleException("Ödeme yöntemi geçersiz.");
            CustomerId = customerId;
            SiteId = siteId;
            Date = date;
            Type = type;
            Amount = Math.Round(amount, 2);
            Method = method;
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        }
    }
}
