using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>Operatöre yapılan avans / maaş / prim ödemesi veya kesinti.</summary>
    public class DriverPayment : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public Guid DriverId { get; private set; }
        public DateOnly Date { get; private set; }
        public DriverPaymentType Type { get; private set; }
        public decimal Amount { get; private set; }
        public PaymentMethod Method { get; private set; }
        public string? Description { get; private set; }
        /// <summary>Bu hareketi kapatan (veya oluşturan) hesap kapatma.</summary>
        public Guid? SettlementId { get; private set; }
        /// <summary>true: hesap kapatmanın kendi ürettiği ödeme; false: elle girilmiş avans/ödeme.</summary>
        public bool IsSettlementEntry { get; private set; }

        private DriverPayment() { }

        public static DriverPayment Create(Guid companyId, Guid driverId, DateOnly date, DriverPaymentType type, decimal amount, PaymentMethod method, string? description)
        {
            var p = new DriverPayment { Id = Guid.NewGuid(), CompanyId = companyId };
            p.Update(driverId, date, type, amount, method, description);
            return p;
        }

        internal static DriverPayment CreateForSettlement(DriverSettlement s, DriverPaymentType type, decimal amount, string description)
        {
            var p = Create(s.CompanyId, s.DriverId, s.PaidDate, type, amount, s.Method, description);
            p.SettlementId = s.Id;
            p.IsSettlementEntry = true;
            return p;
        }

        public void MarkSettled(Guid settlementId)
        {
            EnsureNotSettled();
            SettlementId = settlementId;
        }

        public void ClearSettlement() => SettlementId = null;

        public void EnsureNotSettled()
        {
            if (SettlementId.HasValue)
                throw new BusinessRuleException("Bu ödeme bir hesap kapatmaya dahil. Değiştirmek için önce Hesap kapatma sayfasından o ödemeyi geri alın.");
        }

        public void Update(Guid driverId, DateOnly date, DriverPaymentType type, decimal amount, PaymentMethod method, string? description)
        {
            EnsureNotSettled();
            if (driverId == Guid.Empty) throw new BusinessRuleException("Operatör seçilmelidir.");
            if (amount <= 0) throw new BusinessRuleException("Tutar 0'dan büyük olmalıdır.");
            DriverId = driverId;
            Date = date;
            Type = type;
            Amount = Math.Round(amount, 2);
            Method = method;
            Description = description;
        }

        /// <summary>Operatörün alacağından düşen tutar (prim alacağı artırır).</summary>
        public decimal SignedAmountAgainstBalance => Type == DriverPaymentType.Bonus ? -Amount : Amount;
    }
}
