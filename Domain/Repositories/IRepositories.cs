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
        Task<List<WorkLog>> GetByDriverAndDateRangeAsync(Guid driverId, DateOnly from, DateOnly? to, CancellationToken cancellationToken = default);
    }
}
