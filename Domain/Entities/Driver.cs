using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>
    /// Operatör / şoför kartı. Kendi personeli olabileceği gibi dışarıdan
    /// kiralanmış (taşeron) bir operatör de olabilir. Hesabı olmak zorunda değildir.
    /// </summary>
    public class Driver : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public string FullName { get; private set; } = default!;
        public string? PhoneNumber { get; private set; }
        public EmploymentType EmploymentType { get; private set; }
        /// <summary>Taşeron ise bağlı olduğu firma / kişi.</summary>
        public string? SubcontractorName { get; private set; }
        /// <summary>Operatör belgesi / ehliyet sınıfı vb.</summary>
        public string? LicenseInfo { get; private set; }
        public DateOnly? LicenseExpiryDate { get; private set; }
        public string? Notes { get; private set; }
        public Guid? UserId { get; private set; }

        private readonly List<DriverRate> _rates = new();
        public IReadOnlyCollection<DriverRate> Rates => _rates.AsReadOnly();

        private Driver() { }

        public static Driver Create(Guid companyId, string fullName, string? phoneNumber, EmploymentType employmentType, string? subcontractorName, string? licenseInfo, DateOnly? licenseExpiryDate, string? notes)
        {
            if (string.IsNullOrWhiteSpace(fullName)) throw new BusinessRuleException("Operatör adı boş olamaz.");
            var driver = new Driver { Id = Guid.NewGuid(), CompanyId = companyId };
            driver.Update(fullName, phoneNumber, employmentType, subcontractorName, licenseInfo, licenseExpiryDate, notes);
            return driver;
        }

        public void Update(string fullName, string? phoneNumber, EmploymentType employmentType, string? subcontractorName, string? licenseInfo, DateOnly? licenseExpiryDate, string? notes)
        {
            if (string.IsNullOrWhiteSpace(fullName)) throw new BusinessRuleException("Operatör adı boş olamaz.");
            FullName = fullName.Trim();
            PhoneNumber = phoneNumber;
            EmploymentType = employmentType;
            SubcontractorName = employmentType == EmploymentType.Subcontractor ? subcontractorName : null;
            LicenseInfo = licenseInfo;
            LicenseExpiryDate = licenseExpiryDate;
            Notes = notes;
        }

        /// <summary>Kendi makinesiyle gelebilen (dış makine seçilebilen) operatör mü?</summary>
        public bool CanBringOwnMachine => EmploymentType == EmploymentType.Subcontractor;

        public void EnsureCanUseExternalMachine(string? externalMachine)
        {
            if (!string.IsNullOrWhiteSpace(externalMachine) && !CanBringOwnMachine)
                throw new BusinessRuleException("Dış makine yalnızca dışarıdan çalışan operatörler için seçilebilir.");
        }

        public void LinkUser(Guid userId)
        {
            if (UserId.HasValue && UserId != userId) throw new BusinessRuleException("Bu operatörün zaten bir kullanıcı hesabı var.");
            UserId = userId;
        }

        /// <summary>
        /// Operatörün ücretini belirler / değiştirir. Operatörün her an tek bir tarifesi vardır:
        /// - Güncel tarifeyle aynı başlangıç günü verilirse güncel tarife düzeltilir.
        /// - Daha sonraki bir gün verilirse o günden itibaren yeni tarife geçerli olur; eski tarife o güne kadar geçerli kalır.
        /// - Güncel tarifeden önceki bir gün verilemez (geçmiş kayıtlar puantaj düzeltmesiyle değiştirilir).
        /// Kayıtlar girildiği andaki ücreti saklar; tarife değişikliği eski kayıtları kendiliğinden değiştirmez.
        /// </summary>
        public DriverRate SetRate(DateOnly effectiveFrom, PayType payType, decimal amount, bool overtimeEnabled, decimal? standardDailyHours, decimal? overtimeHourlyRate, string? note)
        {
            var latest = _rates.OrderByDescending(r => r.EffectiveFrom).FirstOrDefault();
            if (latest is not null && effectiveFrom < latest.EffectiveFrom)
                throw new BusinessRuleException($"Yeni ücret, güncel ücretin başlangıcından ({latest.EffectiveFrom:dd.MM.yyyy}) önce başlayamaz.");

            var rate = latest is not null && latest.EffectiveFrom == effectiveFrom ? latest : new DriverRate(Id, effectiveFrom);
            rate.Set(payType, amount, overtimeEnabled, standardDailyHours, overtimeHourlyRate, note);
            if (!ReferenceEquals(rate, latest)) _rates.Add(rate);
            return rate;
        }

        /// <summary>Yalnızca en son tarife geri alınabilir; böylece önceki tarife yeniden güncel olur.</summary>
        public void RemoveRate(Guid rateId)
        {
            var rate = _rates.FirstOrDefault(r => r.Id == rateId) ?? throw new BusinessRuleException("Ücret kaydı bulunamadı.");
            var latest = _rates.OrderByDescending(r => r.EffectiveFrom).First();
            if (!ReferenceEquals(rate, latest)) throw new BusinessRuleException("Yalnızca en son ücret değişikliği geri alınabilir.");
            _rates.Remove(rate);
        }

        /// <summary>Verilen tarihte geçerli olan ücret.</summary>
        public DriverRate? GetRateAt(DateOnly date) =>
            _rates.Where(r => r.EffectiveFrom <= date).OrderByDescending(r => r.EffectiveFrom).FirstOrDefault();

        /// <summary>Bu ücretin geçerli olduğu son gün (bir sonraki ücretten bir gün önce), yoksa null.</summary>
        public DateOnly? GetRateValidUntil(DriverRate rate)
        {
            var next = _rates.Where(r => r.EffectiveFrom > rate.EffectiveFrom).OrderBy(r => r.EffectiveFrom).FirstOrDefault();
            return next?.EffectiveFrom.AddDays(-1);
        }
    }
}
