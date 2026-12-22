using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>
    /// Hafriyat şirketi (tenant). Her sahibin kendi şirketi ve verisi vardır.
    /// </summary>
    public class Company : FullAuditedEntity, IAggregateRoot
    {
        public string Name { get; private set; } = default!;
        public string? TaxNumber { get; private set; }
        public string? Phone { get; private set; }
        public string? Address { get; private set; }

        /// <summary>Bu saatin üstü fazla mesai sayılır.</summary>
        public decimal StandardDailyHours { get; private set; }
        /// <summary>Fazla mesai saatlik ücret çarpanı (İş Kanunu: 1,5).</summary>
        public decimal OvertimeMultiplier { get; private set; }
        /// <summary>Operatörler kendi kazanç / bakiye bilgisini görebilsin mi?</summary>
        public bool ShowEarningsToDrivers { get; private set; }
        /// <summary>Bakım zamanına kaç saat kala uyarı verilsin.</summary>
        public int ServiceDueWarningHours { get; private set; }

        private Company() { }

        public static Company Create(string name, string? phone)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new BusinessRuleException("Şirket adı boş olamaz.");
            return new Company
            {
                Id = Guid.NewGuid(),
                Name = name.Trim(),
                Phone = phone,
                StandardDailyHours = 9,
                OvertimeMultiplier = 1.5m,
                ShowEarningsToDrivers = false,
                ServiceDueWarningHours = 25
            };
        }

        public void UpdateProfile(string name, string? taxNumber, string? phone, string? address)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new BusinessRuleException("Şirket adı boş olamaz.");
            Name = name.Trim();
            TaxNumber = taxNumber;
            Phone = phone;
            Address = address;
        }

        public void UpdateWorkSettings(decimal standardDailyHours, decimal overtimeMultiplier, bool showEarningsToDrivers, int serviceDueWarningHours)
        {
            if (standardDailyHours <= 0 || standardDailyHours > 24) throw new BusinessRuleException("Günlük normal çalışma saati 0-24 arasında olmalıdır.");
            if (overtimeMultiplier < 1) throw new BusinessRuleException("Fazla mesai çarpanı 1'den küçük olamaz.");
            StandardDailyHours = standardDailyHours;
            OvertimeMultiplier = overtimeMultiplier;
            ShowEarningsToDrivers = showEarningsToDrivers;
            ServiceDueWarningHours = Math.Max(0, serviceDueWarningHours);
        }
    }
}
