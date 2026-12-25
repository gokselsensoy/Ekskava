using Domain.Entities;
using Domain.Enums;
using Domain.SeedWork;

namespace Domain.Repositories
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
        Task<User?> GetByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default);
    }

    /// <summary>Kullanıcının bağlı olduğu bir şirket (giriş ve şirket değiştirme için).</summary>
    public record UserMembership(CompanyMember Member, Company Company);

    public interface ICompanyMemberRepository : IRepository<CompanyMember>
    {
        /// <summary>Oturumdaki şirketin üyesi. Başka şirketin kullanıcısı için null döner.</summary>
        Task<CompanyMember?> GetInCurrentCompanyAsync(Guid userId, CancellationToken cancellationToken = default);
        /// <summary>Kullanıcının giriş yapabileceği şirketler (tenant filtresi olmadan), en son kullanılan önce.</summary>
        Task<List<UserMembership>> GetActiveMembershipsAsync(Guid userId, CancellationToken cancellationToken = default);
        /// <summary>Kullanıcı verilen şirket dışında bir şirkete de bağlı mı (pasif üyelik dahil)?</summary>
        Task<bool> IsMemberElsewhereAsync(Guid userId, Guid companyId, CancellationToken cancellationToken = default);
    }

    public interface IDriverRepository : IRepository<Driver>
    {
        Task<Driver?> GetWithRatesAsync(Guid driverId, CancellationToken cancellationToken = default);
    }

    public interface IAlertRuleRepository : IRepository<AlertRule>
    {
        Task<List<AlertRule>> GetActiveRulesAsync(RecordType recordType, CancellationToken cancellationToken = default);
    }

    public interface IDriverPaymentRepository : IRepository<DriverPayment>
    {
        Task<DriverPayment?> GetWithAllocationsAsync(Guid id, CancellationToken cancellationToken = default);
    }

    public interface ICustomerPaymentRepository : IRepository<CustomerPayment>
    {
        /// <summary>Müşteriye veya şantiyeye girilmiş ödeme var mı?</summary>
        Task<bool> AnyAsync(Guid? customerId, Guid? siteId, CancellationToken cancellationToken = default);
    }

    public record MissingFuelPriceDay(int ProvinceCode, DateOnly Date);

    /// <summary>Akaryakıt fiyatları şirketten bağımsızdır; metotlar tüm şirketler için çalışır.</summary>
    public interface IFuelPriceRepository
    {
        void Add(FuelPrice price);
        Task<List<FuelPrice>> GetRecentAsync(DateOnly from, CancellationToken cancellationToken = default);
        /// <summary>Şirketlerin seçtiği iller.</summary>
        Task<List<int>> GetProvincesAsync(CancellationToken cancellationToken = default);
        /// <summary>Sonradan düzelen günlük fiyatı, otomatik yazılmış puantajlara da işler (elle girilen farklı fiyata dokunmaz).</summary>
        Task ReplaceInWorkLogsAsync(int provinceCode, DateOnly date, decimal oldPrice, decimal newPrice, CancellationToken cancellationToken = default);
        Task<decimal?> GetDieselAsync(int provinceCode, DateOnly date, CancellationToken cancellationToken = default);
        /// <summary>Fiyatı olmayan puantajı bulunan ve fiyatı henüz kayıtlı olmayan il-gün çiftleri.</summary>
        Task<List<MissingFuelPriceDay>> GetMissingDaysAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        /// <summary>Fiyatı boş puantajlara kayıtlı günlük fiyatı yazar.</summary>
        Task<int> FillWorkLogsAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>Bir hesap kapatmaya giren, takip edilen (tracked) kayıtlar.</summary>
    public record SettlementRecords(List<WorkLog> WorkLogs, List<FuelEntry> FuelEntries, List<Expense> Expenses, List<DriverPayment> Payments)
    {
        public IEnumerable<ApprovableRecord> Records => WorkLogs.Cast<ApprovableRecord>().Concat(FuelEntries).Concat(Expenses);
    }

    public interface IDriverSettlementRepository : IRepository<DriverSettlement>
    {
        Task<SettlementRecords> GetRecordsAsync(IReadOnlyCollection<Guid> workLogIds, IReadOnlyCollection<Guid> fuelIds, IReadOnlyCollection<Guid> expenseIds, IReadOnlyCollection<Guid> paymentIds, CancellationToken cancellationToken = default);
        Task<SettlementRecords> GetSettledRecordsAsync(Guid settlementId, CancellationToken cancellationToken = default);
    }

    public interface IWorkLogRepository : IRepository<WorkLog>
    {
        Task<List<WorkLog>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
        Task<List<WorkLog>> GetByDriverAndDateRangeAsync(Guid driverId, DateOnly from, DateOnly? to, CancellationToken cancellationToken = default);
    }
}
