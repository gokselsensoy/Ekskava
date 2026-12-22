using Domain.Entities;
using Domain.Enums;
using Domain.SeedWork;

namespace Domain.Repositories
{
    public interface IUserRepository : IRepository<User>
    {
        /// <summary>Giriş için: tenant filtresi olmadan telefona göre arar.</summary>
        Task<User?> GetByPhoneForLoginAsync(string normalizedPhone, CancellationToken cancellationToken = default);
        Task<bool> PhoneExistsAsync(string normalizedPhone, Guid? excludeUserId = null, CancellationToken cancellationToken = default);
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
