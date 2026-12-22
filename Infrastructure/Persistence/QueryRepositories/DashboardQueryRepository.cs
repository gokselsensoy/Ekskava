using Application.Abstractions.QueryRepositories;
using Application.Features.Dashboard.DTOs;
using Application.Features.WorkLogs.Queries.GetWorkLogs;
using Domain.Enums;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

using static Infrastructure.Persistence.QueryRepositories.QueryHelpers;

namespace Infrastructure.Persistence.QueryRepositories
{
    public class DashboardQueryRepository : RecordQueryRepositoryBase, IDashboardQueryRepository
    {
        private readonly IWorkLogQueryRepository _workLogQueryRepository;
        private readonly AlertQueryRepository _alertQueryRepository;

        public DashboardQueryRepository(ApplicationDbContext context, IWorkLogQueryRepository workLogQueryRepository) : base(context)
        {
            _workLogQueryRepository = workLogQueryRepository;
            _alertQueryRepository = new AlertQueryRepository(context);
        }

        public async Task<DashboardDto> GetDashboardAsync(DateOnly today, CancellationToken ct = default)
        {
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var chartStart = today.AddDays(-13);
            var dto = new DashboardDto
            {
                Today = today,
                TodayTotals = await TotalsAsync(today, today, ct),
                MonthTotals = await TotalsAsync(monthStart, today, ct),
                PendingWorkLogs = await NotDeleted(_context.WorkLogs).CountAsync(x => x.Status == RecordStatus.Pending, ct),
                PendingFuelEntries = await NotDeleted(_context.FuelEntries).CountAsync(x => x.Status == RecordStatus.Pending, ct),
                PendingExpenses = await NotDeleted(_context.Expenses).CountAsync(x => x.Status == RecordStatus.Pending, ct),
                OpenAlerts = await OpenAlerts.CountAsync(ct),
                CriticalAlerts = await OpenAlerts.CountAsync(a => a.Severity == AlertSeverity.Critical, ct)
            };

            var hoursByDay = await NotDeleted(_context.WorkLogs).AsNoTracking().Where(w => w.WorkDate >= chartStart && w.WorkDate <= today)
                .GroupBy(w => w.WorkDate).Select(g => new { Date = g.Key, Hours = g.Sum(x => x.WorkedHours) }).ToListAsync(ct);
            var fuelByDay = await NotDeleted(_context.FuelEntries).AsNoTracking().Where(f => f.Date >= chartStart && f.Date <= today)
                .GroupBy(f => f.Date).Select(g => new { Date = g.Key, Liters = g.Sum(x => x.Liters), Amount = g.Sum(x => x.TotalAmount) }).ToListAsync(ct);
            for (var d = chartStart; d <= today; d = d.AddDays(1))
            {
                var fuel = fuelByDay.FirstOrDefault(x => x.Date == d);
                dto.Last14Days.Add(new DailyPointDto
                {
                    Date = d,
                    Hours = hoursByDay.FirstOrDefault(x => x.Date == d)?.Hours ?? 0,
                    FuelLiters = fuel?.Liters ?? 0,
                    FuelAmount = fuel?.Amount ?? 0
                });
            }

            var warning = await NotDeleted(_context.Companies).Where(c => c.Id == _context.CurrentCompanyId).Select(c => c.ServiceDueWarningHours).FirstOrDefaultAsync(ct);
            dto.ServiceDueMachines = (await NotDeleted(_context.Machines).AsNoTracking()
                    .Where(m => m.IsActive && m.ServiceInterval != null && m.CurrentMeterReading >= (m.LastServiceMeterReading ?? 0) + m.ServiceInterval - warning)
                    .Select(m => new { m.Id, m.Name, m.CurrentMeterReading, Next = (m.LastServiceMeterReading ?? 0) + m.ServiceInterval!.Value })
                    .ToListAsync(ct))
                .Select(m => new ServiceDueMachineDto { MachineId = m.Id, Name = m.Name, CurrentMeterReading = m.CurrentMeterReading, NextServiceAt = m.Next, Remaining = m.Next - m.CurrentMeterReading })
                .OrderBy(m => m.Remaining).ToList();

            dto.DriversWithoutLogToday = await NotDeleted(_context.Drivers).AsNoTracking()
                .Where(d => d.IsActive && d.UserId != null && !NotDeleted(_context.WorkLogs).Any(w => w.DriverId == d.Id && w.WorkDate == today))
                .OrderBy(d => d.FullName)
                .Select(d => new DriverNoLogDto { DriverId = d.Id, FullName = d.FullName, PhoneNumber = d.PhoneNumber })
                .ToListAsync(ct);

            var users = _context.Users.IgnoreQueryFilters([QueryFilters.SoftDelete]);
            dto.RecentAlerts = await _alertQueryRepository.Project(OpenAlerts.OrderByDescending(a => a.CreatedAt).Take(5), users).ToListAsync(ct);
            return dto;
        }

        private async Task<PeriodTotalsDto> TotalsAsync(DateOnly from, DateOnly to, CancellationToken ct)
        {
            var logs = await NotDeleted(_context.WorkLogs).AsNoTracking().Where(w => w.WorkDate >= from && w.WorkDate <= to)
                .GroupBy(_ => 1).Select(g => new
                {
                    Hours = g.Sum(x => x.WorkedHours),
                    Count = g.Count(),
                    Drivers = g.Select(x => x.DriverId).Distinct().Count(),
                    Trips = g.Sum(x => x.TripCount ?? 0),
                    Cost = g.Sum(x => x.DriverCost),
                    Billing = g.Sum(x => x.BillingAmount)
                }).FirstOrDefaultAsync(ct);
            var fuel = await NotDeleted(_context.FuelEntries).AsNoTracking().Where(f => f.Date >= from && f.Date <= to)
                .GroupBy(_ => 1).Select(g => new { Liters = g.Sum(x => x.Liters), Amount = g.Sum(x => x.TotalAmount) }).FirstOrDefaultAsync(ct);
            var expense = await NotDeleted(_context.Expenses).AsNoTracking().Where(e => e.Date >= from && e.Date <= to).SumAsync(e => (decimal?)e.Amount, ct) ?? 0;

            return new PeriodTotalsDto
            {
                Hours = logs?.Hours ?? 0,
                WorkLogCount = logs?.Count ?? 0,
                ActiveDrivers = logs?.Drivers ?? 0,
                Trips = logs?.Trips ?? 0,
                DriverCost = logs?.Cost ?? 0,
                BillingAmount = logs?.Billing ?? 0,
                FuelLiters = fuel?.Liters ?? 0,
                FuelAmount = fuel?.Amount ?? 0,
                ExpenseAmount = expense
            };
        }

        public async Task<DriverDashboardDto> GetDriverDashboardAsync(Guid driverId, DateOnly today, CancellationToken ct = default)
        {
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var todayLogs = await _workLogQueryRepository.GetWorkLogsAsync(new GetWorkLogsQuery
            {
                DriverId = driverId, StartDate = today, EndDate = today, PageSize = 50
            }, ct);

            var month = await NotDeleted(_context.WorkLogs).AsNoTracking().Where(w => w.DriverId == driverId && w.WorkDate >= monthStart && w.WorkDate <= today)
                .GroupBy(_ => 1).Select(g => new
                {
                    Days = g.Select(x => x.WorkDate).Distinct().Count(),
                    Hours = g.Sum(x => x.WorkedHours),
                    Overtime = g.Sum(x => x.OvertimeHours),
                    Trips = g.Sum(x => x.TripCount ?? 0),
                    Corrected = g.Count(x => x.IsCorrected)
                }).FirstOrDefaultAsync(ct);

            var pending = await NotDeleted(_context.WorkLogs).CountAsync(w => w.DriverId == driverId && w.Status == RecordStatus.Pending, ct)
                        + await NotDeleted(_context.FuelEntries).CountAsync(f => f.DriverId == driverId && f.Status == RecordStatus.Pending, ct)
                        + await NotDeleted(_context.Expenses).CountAsync(e => e.DriverId == driverId && e.Status == RecordStatus.Pending, ct);

            return new DriverDashboardDto
            {
                Today = today,
                DriverName = await NotDeleted(_context.Drivers).Where(d => d.Id == driverId).Select(d => d.FullName).FirstOrDefaultAsync(ct) ?? "",
                TodayLogs = todayLogs.Page.Items,
                MonthDays = month?.Days ?? 0,
                MonthHours = month?.Hours ?? 0,
                MonthOvertimeHours = month?.Overtime ?? 0,
                MonthTrips = month?.Trips ?? 0,
                CorrectedRecordsThisMonth = month?.Corrected ?? 0,
                MonthFuelLiters = await NotDeleted(_context.FuelEntries).Where(f => f.DriverId == driverId && f.Date >= monthStart && f.Date <= today).SumAsync(f => (decimal?)f.Liters, ct) ?? 0,
                PendingRecords = pending,
                LastMeterReading = await NotDeleted(_context.WorkLogs).Where(w => w.DriverId == driverId && w.MeterEnd != null)
                    .OrderByDescending(w => w.WorkDate).ThenByDescending(w => w.CreatedAt).Select(w => w.MeterEnd).FirstOrDefaultAsync(ct)
            };
        }
    }

    public class DailyCheckQueryRepository : IDailyCheckQueryRepository
    {
        private readonly ApplicationDbContext _context;
        public DailyCheckQueryRepository(ApplicationDbContext context) => _context = context;

        public Task<List<ServiceDueMachineRow>> GetServiceDueMachinesAsync(CancellationToken ct = default) =>
            (from m in _context.Machines.IgnoreQueryFilters([QueryFilters.Tenant])
             join c in NotDeleted(_context.Companies) on m.CompanyId equals c.Id
             where m.IsActive && m.ServiceInterval != null
                   && m.CurrentMeterReading >= (m.LastServiceMeterReading ?? 0) + m.ServiceInterval - c.ServiceDueWarningHours
             select new ServiceDueMachineRow(m.CompanyId, m.Id, m.Name, m.CurrentMeterReading, (m.LastServiceMeterReading ?? 0) + m.ServiceInterval!.Value))
            .ToListAsync(ct);

        public async Task<List<ExpiringDocumentRow>> GetExpiringDocumentsAsync(DateOnly today, DateOnly until, CancellationToken ct = default)
        {
            var machines = _context.Machines.IgnoreQueryFilters([QueryFilters.Tenant]).Where(m => m.IsActive);
            var inspection = await machines.Where(m => m.InspectionExpiryDate != null && m.InspectionExpiryDate <= until)
                .Select(m => new ExpiringDocumentRow(m.CompanyId, null, m.Id, m.Name, "Muayene", m.InspectionExpiryDate!.Value)).ToListAsync(ct);
            var insurance = await machines.Where(m => m.InsuranceExpiryDate != null && m.InsuranceExpiryDate <= until)
                .Select(m => new ExpiringDocumentRow(m.CompanyId, null, m.Id, m.Name, "Sigorta", m.InsuranceExpiryDate!.Value)).ToListAsync(ct);
            var licenses = await _context.Drivers.IgnoreQueryFilters([QueryFilters.Tenant]).Where(d => d.IsActive && d.LicenseExpiryDate != null && d.LicenseExpiryDate <= until)
                .Select(d => new ExpiringDocumentRow(d.CompanyId, d.Id, null, d.FullName, "Operatör belgesi", d.LicenseExpiryDate!.Value)).ToListAsync(ct);
            return inspection.Concat(insurance).Concat(licenses).ToList();
        }
    }
}
