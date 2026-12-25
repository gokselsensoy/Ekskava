using Domain.Entities;
using Domain.Repositories;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    public class DriverPaymentRepository : BaseRepository<DriverPayment>, IDriverPaymentRepository
    {
        public DriverPaymentRepository(ApplicationDbContext context) : base(context) { }

        public Task<DriverPayment?> GetWithAllocationsAsync(Guid id, CancellationToken cancellationToken = default) =>
            _context.DriverPayments.Include(p => p.Allocations).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public class CustomerPaymentRepository : BaseRepository<CustomerPayment>, ICustomerPaymentRepository
    {
        public CustomerPaymentRepository(ApplicationDbContext context) : base(context) { }

        public Task<bool> AnyAsync(Guid? customerId, Guid? siteId, CancellationToken cancellationToken = default) =>
            _context.CustomerPayments.AnyAsync(p => (customerId == null || p.CustomerId == customerId) && (siteId == null || p.SiteId == siteId), cancellationToken);
    }

    public class FuelPriceRepository : IFuelPriceRepository
    {
        private readonly ApplicationDbContext _context;
        public FuelPriceRepository(ApplicationDbContext context) => _context = context;

        public void Add(FuelPrice price) => _context.FuelPrices.Add(price);

        public Task<List<FuelPrice>> GetRecentAsync(DateOnly from, CancellationToken cancellationToken = default) =>
            _context.FuelPrices.Where(p => p.Date >= from).ToListAsync(cancellationToken);

        public Task<List<int>> GetProvincesAsync(CancellationToken cancellationToken = default) =>
            _context.Companies.IgnoreQueryFilters().Where(c => !c.IsDeleted && c.IsActive).Select(c => c.FuelPriceProvinceCode).Distinct().ToListAsync(cancellationToken);

        public Task ReplaceInWorkLogsAsync(int provinceCode, DateOnly date, decimal oldPrice, decimal newPrice, CancellationToken cancellationToken = default) =>
            _context.Database.ExecuteSqlAsync($"""
                UPDATE "WorkLogs" w SET "DieselPrice" = {newPrice}
                FROM "Companies" c
                WHERE c."Id" = w."CompanyId" AND c."FuelPriceProvinceCode" = {provinceCode} AND w."WorkDate" = {date} AND w."DieselPrice" = {oldPrice}
                """, cancellationToken);

        public Task<decimal?> GetDieselAsync(int provinceCode, DateOnly date, CancellationToken cancellationToken = default) =>
            _context.FuelPrices.Where(p => p.ProvinceCode == provinceCode && p.Date == date).Select(p => (decimal?)p.Diesel).FirstOrDefaultAsync(cancellationToken);

        // Arka plan işinde oturum (şirket) yoktur: tenant filtresi bilerek kapatılır, yalnızca il ve tarih okunur.
        public async Task<List<MissingFuelPriceDay>> GetMissingDaysAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            var rows = await _context.WorkLogs.IgnoreQueryFilters()
                .Where(w => !w.IsDeleted && w.DieselPrice == null && w.WorkDate >= from && w.WorkDate <= to)
                .Join(_context.Companies.IgnoreQueryFilters(), w => w.CompanyId, c => c.Id, (w, c) => new { c.FuelPriceProvinceCode, w.WorkDate })
                .Distinct()
                .Where(x => !_context.FuelPrices.Any(p => p.ProvinceCode == x.FuelPriceProvinceCode && p.Date == x.WorkDate))
                .ToListAsync(cancellationToken);
            return rows.Select(x => new MissingFuelPriceDay(x.FuelPriceProvinceCode, x.WorkDate)).ToList();
        }

        public Task<int> FillWorkLogsAsync(CancellationToken cancellationToken = default) =>
            _context.Database.ExecuteSqlAsync($"""
                UPDATE "WorkLogs" w SET "DieselPrice" = p."Diesel"
                FROM "Companies" c, "FuelPrices" p
                WHERE w."DieselPrice" IS NULL AND NOT w."IsDeleted" AND c."Id" = w."CompanyId"
                  AND p."ProvinceCode" = c."FuelPriceProvinceCode" AND p."Date" = w."WorkDate"
                """, cancellationToken);
    }
}
