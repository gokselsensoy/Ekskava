using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>
    /// Operatörün ücret tarifesi. Bir operatörün herhangi bir günde tek bir geçerli tarifesi vardır;
    /// tarife değiştirildiğinde eskisi silinmez, yeni tarifenin başlangıç gününe kadar geçerli kalır (ücret geçmişi).
    /// </summary>
    public class DriverRate : AuditableEntity
    {
        public Guid DriverId { get; private set; }
        public DateOnly EffectiveFrom { get; private set; }
        public PayType PayType { get; private set; }
        /// <summary>Saatlik ücret, yevmiye veya aylık maaş (PayType'a göre).</summary>
        public decimal Amount { get; private set; }
        /// <summary>Fazla mesai ödenir mi? Kapalıysa her çalışılan saat aynı ücretle hesaplanır (fazla mesai yok).</summary>
        public bool OvertimeEnabled { get; private set; } = true;
        /// <summary>Günlük normal çalışma süresi; bunu aşan saatler fazla mesaidir. Boşsa şirket ayarı kullanılır.</summary>
        public decimal? StandardDailyHours { get; private set; }
        /// <summary>Boş ise fazla mesai = normal saatlik ücret x şirket çarpanı.</summary>
        public decimal? OvertimeHourlyRate { get; private set; }
        public string? Note { get; private set; }

        private DriverRate() { }

        internal DriverRate(Guid driverId, DateOnly effectiveFrom)
        {
            Id = Guid.NewGuid();
            DriverId = driverId;
            EffectiveFrom = effectiveFrom;
        }

        internal void Set(PayType payType, decimal amount, bool overtimeEnabled, decimal? standardDailyHours, decimal? overtimeHourlyRate, string? note)
        {
            if (payType == PayType.Undefined) throw new BusinessRuleException("Ücret tipi seçilmelidir.");
            if (amount <= 0) throw new BusinessRuleException("Ücret 0'dan büyük olmalıdır.");
            if (overtimeHourlyRate is < 0) throw new BusinessRuleException("Fazla mesai ücreti negatif olamaz.");
            if (standardDailyHours is <= 0 or > 24) throw new BusinessRuleException("Günlük normal çalışma süresi 0-24 saat arasında olmalıdır.");
            PayType = payType;
            Amount = amount;
            OvertimeEnabled = overtimeEnabled;
            StandardDailyHours = overtimeEnabled ? standardDailyHours : null;
            OvertimeHourlyRate = overtimeEnabled ? overtimeHourlyRate : null;
            Note = note;
        }
    }
}
