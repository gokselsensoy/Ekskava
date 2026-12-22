using Domain.Enums;
using Domain.SeedWork;

namespace Domain.ValueObjects
{
    /// <summary>
    /// Kayıt anındaki ücret bilgisinin kopyası. Operatörün ücreti sonradan
    /// değişse bile eski kayıtların hesabı bu snapshot ile sabit kalır.
    /// </summary>
    public class PaySnapshot : ValueObject
    {
        public PayType PayType { get; private set; }
        public decimal Rate { get; private set; }
        public decimal? OvertimeHourlyRate { get; private set; }
        public decimal StandardDailyHours { get; private set; }
        public decimal OvertimeMultiplier { get; private set; }

        private PaySnapshot() { }

        public PaySnapshot(PayType payType, decimal rate, decimal? overtimeHourlyRate, decimal standardDailyHours, decimal overtimeMultiplier)
        {
            if (rate < 0) throw new Exceptions.BusinessRuleException("Ücret negatif olamaz.");
            if (standardDailyHours <= 0 || standardDailyHours > 24) throw new Exceptions.BusinessRuleException("Günlük normal çalışma saati 0-24 arasında olmalıdır.");
            PayType = payType;
            Rate = rate;
            OvertimeHourlyRate = overtimeHourlyRate;
            StandardDailyHours = standardDailyHours;
            OvertimeMultiplier = overtimeMultiplier <= 0 ? 1 : overtimeMultiplier;
        }

        public static PaySnapshot Undefined(decimal standardDailyHours, decimal overtimeMultiplier)
            => new(PayType.Undefined, 0, null, standardDailyHours, overtimeMultiplier);

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return PayType;
            yield return Rate;
            yield return OvertimeHourlyRate ?? -1m;
            yield return StandardDailyHours;
            yield return OvertimeMultiplier;
        }
    }
}
