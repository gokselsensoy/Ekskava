using Domain.Entities;
using Domain.Enums;
using Domain.Repositories;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    public class UserRepository : BaseRepository<User>, IUserRepository
    {
        public UserRepository(ApplicationDbContext context) : base(context) { }

        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            _context.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        public Task<User?> GetByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default) =>
            _context.Users.FirstOrDefaultAsync(u => u.Username == normalizedUsername, cancellationToken);
    }

    public class CompanyMemberRepository : BaseRepository<CompanyMember>, ICompanyMemberRepository
    {
        public CompanyMemberRepository(ApplicationDbContext context) : base(context) { }

        public Task<CompanyMember?> GetInCurrentCompanyAsync(Guid userId, CancellationToken cancellationToken = default) =>
            _context.CompanyMembers.FirstOrDefaultAsync(m => m.UserId == userId, cancellationToken);

        public async Task<List<UserMembership>> GetActiveMembershipsAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var rows = await (from m in _context.CompanyMembers.IgnoreQueryFilters([QueryFilters.Tenant])
                              join c in _context.Companies on m.CompanyId equals c.Id
                              where m.UserId == userId && m.IsActive
                              orderby m.LastLoginAt.HasValue descending, m.LastLoginAt descending, m.CreatedAt
                              select new { m, c }).ToListAsync(cancellationToken);
            return rows.Select(x => new UserMembership(x.m, x.c)).ToList();
        }

        public Task<bool> IsMemberElsewhereAsync(Guid userId, Guid companyId, CancellationToken cancellationToken = default) =>
            _context.CompanyMembers.IgnoreQueryFilters([QueryFilters.Tenant])
                .AnyAsync(m => m.UserId == userId && m.CompanyId != companyId, cancellationToken);
    }

    public class DriverRepository : BaseRepository<Driver>, IDriverRepository
    {
        public DriverRepository(ApplicationDbContext context) : base(context) { }

        public Task<Driver?> GetWithRatesAsync(Guid driverId, CancellationToken cancellationToken = default) =>
            _context.Drivers.Include(d => d.Rates).FirstOrDefaultAsync(d => d.Id == driverId, cancellationToken);
    }

    public class AlertRuleRepository : BaseRepository<AlertRule>, IAlertRuleRepository
    {
        public AlertRuleRepository(ApplicationDbContext context) : base(context) { }

        public Task<List<AlertRule>> GetActiveRulesAsync(RecordType recordType, CancellationToken cancellationToken = default)
        {
            var metrics = Enum.GetValues<AlertMetric>().Where(m => AlertRule.RecordTypeOf(m) == recordType).ToList();
            return _context.AlertRules.Where(r => r.IsActive && metrics.Contains(r.Metric)).ToListAsync(cancellationToken);
        }
    }

    public class DriverSettlementRepository : BaseRepository<DriverSettlement>, IDriverSettlementRepository
    {
        public DriverSettlementRepository(ApplicationDbContext context) : base(context) { }

        public async Task<SettlementRecords> GetRecordsAsync(IReadOnlyCollection<Guid> workLogIds, IReadOnlyCollection<Guid> fuelIds, IReadOnlyCollection<Guid> expenseIds, IReadOnlyCollection<Guid> paymentIds, CancellationToken cancellationToken = default) => new(
            await _context.WorkLogs.Where(x => workLogIds.Contains(x.Id)).ToListAsync(cancellationToken),
            await _context.FuelEntries.Where(x => fuelIds.Contains(x.Id)).ToListAsync(cancellationToken),
            await _context.Expenses.Where(x => expenseIds.Contains(x.Id)).ToListAsync(cancellationToken),
            await _context.DriverPayments.Where(x => paymentIds.Contains(x.Id)).ToListAsync(cancellationToken));

        public async Task<SettlementRecords> GetSettledRecordsAsync(Guid settlementId, CancellationToken cancellationToken = default) => new(
            await _context.WorkLogs.Where(x => x.SettlementId == settlementId).ToListAsync(cancellationToken),
            await _context.FuelEntries.Where(x => x.SettlementId == settlementId).ToListAsync(cancellationToken),
            await _context.Expenses.Where(x => x.SettlementId == settlementId).ToListAsync(cancellationToken),
            await _context.DriverPayments.Where(x => x.SettlementId == settlementId).ToListAsync(cancellationToken));
    }

    public class WorkLogRepository : BaseRepository<WorkLog>, IWorkLogRepository
    {
        public WorkLogRepository(ApplicationDbContext context) : base(context) { }

        public Task<List<WorkLog>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            _context.WorkLogs.Where(w => ids.Contains(w.Id)).ToListAsync(cancellationToken);

        public Task<List<WorkLog>> GetByDriverAndDateRangeAsync(Guid driverId, DateOnly from, DateOnly? to, CancellationToken cancellationToken = default) =>
            _context.WorkLogs.Where(w => w.DriverId == driverId && w.WorkDate >= from && (to == null || w.WorkDate <= to))
                .ToListAsync(cancellationToken);
    }
}
