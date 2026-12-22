using Application.Abstractions.QueryRepositories;
using Application.Features.DriverPayments.DTOs;
using Application.Features.Reports.DTOs;
using Domain.Enums;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

using static Infrastructure.Persistence.QueryRepositories.QueryHelpers;

namespace Infrastructure.Persistence.QueryRepositories
{
    public class ReportQueryRepository : RecordQueryRepositoryBase, IReportQueryRepository
    {
        public ReportQueryRepository(ApplicationDbContext context) : base(context) { }

        public Task<List<DriverInfoRow>> GetDriversAsync(Guid? driverId, CancellationToken ct = default) =>
            NotDeleted(_context.Drivers).AsNoTracking().Where(d => driverId == null || d.Id == driverId)
                .Select(d => new DriverInfoRow { Id = d.Id, FullName = d.FullName, EmploymentType = d.EmploymentType, IsActive = d.IsActive })
                .ToListAsync(ct);

        public Task<List<DriverRateRow>> GetDriverRatesAsync(Guid? driverId, CancellationToken ct = default) =>
            _context.DriverRates.AsNoTracking().Where(r => driverId == null || r.DriverId == driverId)
                .Select(r => new DriverRateRow { DriverId = r.DriverId, EffectiveFrom = r.EffectiveFrom, PayType = r.PayType, Amount = r.Amount })
                .ToListAsync(ct);

        public async Task<List<DriverMoneyRow>> GetDriverMoneyAsync(DateOnly? from, DateOnly to, Guid? driverId, CancellationToken ct = default)
        {
            var logs = await NotDeleted(_context.WorkLogs).AsNoTracking()
                .Where(w => (from == null || w.WorkDate >= from) && w.WorkDate <= to && (driverId == null || w.DriverId == driverId))
                .GroupBy(w => w.DriverId)
                .Select(g => new
                {
                    DriverId = g.Key,
                    Days = g.Select(x => x.WorkDate).Distinct().Count(),
                    Hours = g.Sum(x => x.WorkedHours),
                    Overtime = g.Sum(x => x.OvertimeHours),
                    Cost = g.Sum(x => x.DriverCost),
                    Trips = g.Sum(x => x.TripCount ?? 0),
                    Pending = g.Count(x => x.Status == RecordStatus.Pending)
                }).ToListAsync(ct);

            var fuel = await NotDeleted(_context.FuelEntries).AsNoTracking()
                .Where(f => f.DriverId != null && f.PaymentMethod == PaymentMethod.PaidByDriver
                            && (from == null || f.Date >= from) && f.Date <= to && (driverId == null || f.DriverId == driverId))
                .GroupBy(f => f.DriverId!.Value).Select(g => new { DriverId = g.Key, Amount = g.Sum(x => x.TotalAmount) }).ToListAsync(ct);

            var expenses = await NotDeleted(_context.Expenses).AsNoTracking()
                .Where(e => e.DriverId != null && e.PaymentMethod == PaymentMethod.PaidByDriver
                            && (from == null || e.Date >= from) && e.Date <= to && (driverId == null || e.DriverId == driverId))
                .GroupBy(e => e.DriverId!.Value).Select(g => new { DriverId = g.Key, Amount = g.Sum(x => x.Amount) }).ToListAsync(ct);

            var payments = await NotDeleted(_context.DriverPayments).AsNoTracking()
                .Where(p => (from == null || p.Date >= from) && p.Date <= to && (driverId == null || p.DriverId == driverId))
                .GroupBy(p => new { p.DriverId, p.Type }).Select(g => new { g.Key.DriverId, g.Key.Type, Amount = g.Sum(x => x.Amount) }).ToListAsync(ct);

            var ids = logs.Select(x => x.DriverId).Concat(fuel.Select(x => x.DriverId)).Concat(expenses.Select(x => x.DriverId))
                .Concat(payments.Select(x => x.DriverId)).Distinct();

            return ids.Select(id =>
            {
                var l = logs.FirstOrDefault(x => x.DriverId == id);
                decimal Pay(DriverPaymentType t) => payments.Where(p => p.DriverId == id && p.Type == t).Sum(p => p.Amount);
                return new DriverMoneyRow
                {
                    DriverId = id,
                    DaysWorked = l?.Days ?? 0,
                    Hours = l?.Hours ?? 0,
                    OvertimeHours = l?.Overtime ?? 0,
                    WorkEarnings = l?.Cost ?? 0,
                    Trips = l?.Trips ?? 0,
                    PendingRecords = l?.Pending ?? 0,
                    Reimbursable = fuel.Where(f => f.DriverId == id).Sum(f => f.Amount) + expenses.Where(e => e.DriverId == id).Sum(e => e.Amount),
                    Advance = Pay(DriverPaymentType.Advance),
                    SalaryPaid = Pay(DriverPaymentType.Salary),
                    Bonus = Pay(DriverPaymentType.Bonus),
                    Deduction = Pay(DriverPaymentType.Deduction),
                    ReimbursementPaid = Pay(DriverPaymentType.Reimbursement)
                };
            }).ToList();
        }

        public Task<List<DriverStatementLineDto>> GetDriverStatementLinesAsync(Guid driverId, DateOnly from, DateOnly to, CancellationToken ct = default) =>
            NotDeleted(_context.WorkLogs).AsNoTracking()
                .Where(w => w.DriverId == driverId && w.WorkDate >= from && w.WorkDate <= to)
                .OrderBy(w => w.WorkDate).ThenBy(w => w.StartTime)
                .Select(w => new DriverStatementLineDto
                {
                    WorkLogId = w.Id,
                    Date = w.WorkDate,
                    MachineName = w.ExternalMachine != null ? "Dış makine: " + w.ExternalMachine : AllMachines.Where(m => m.Id == w.MachineId).Select(m => m.Name).FirstOrDefault(),
                    SiteName = AllSites.Where(s => s.Id == w.SiteId).Select(s => s.Name).FirstOrDefault(),
                    Hours = w.WorkedHours,
                    OvertimeHours = w.OvertimeHours,
                    TripCount = w.TripCount,
                    PayType = w.Pay.PayType.ToString(),
                    PayRate = w.Pay.Rate,
                    Cost = w.DriverCost,
                    Status = w.Status.ToString(),
                    IsCorrected = w.IsCorrected
                }).ToListAsync(ct);

        public async Task<List<ReimbursementLineDto>> GetReimbursementLinesAsync(Guid driverId, DateOnly from, DateOnly to, CancellationToken ct = default)
        {
            var fuelRows = await NotDeleted(_context.FuelEntries).AsNoTracking()
                .Where(f => f.DriverId == driverId && f.PaymentMethod == PaymentMethod.PaidByDriver && f.Date >= from && f.Date <= to)
                .Select(f => new
                {
                    f.Date, f.Liters, f.TotalAmount, f.Status,
                    MachineName = AllMachines.Where(m => m.Id == f.MachineId).Select(m => m.Name).FirstOrDefault()
                }).ToListAsync(ct);
            var fuel = fuelRows.Select(f => new ReimbursementLineDto
            {
                Date = f.Date,
                Kind = "Yakıt",
                Description = $"{f.Liters:0.##} L - {f.MachineName}",
                Amount = f.TotalAmount,
                Status = f.Status.ToString()
            });

            var expenses = await NotDeleted(_context.Expenses).AsNoTracking()
                .Where(e => e.DriverId == driverId && e.PaymentMethod == PaymentMethod.PaidByDriver && e.Date >= from && e.Date <= to)
                .Select(e => new { e.Date, e.Category, e.Description, e.Amount, e.Status }).ToListAsync(ct);

            return fuel.Concat(expenses.Select(e => new ReimbursementLineDto
            {
                Date = e.Date,
                Kind = "Masraf (" + e.Category + ")",
                Description = e.Description,
                Amount = e.Amount,
                Status = e.Status.ToString()
            })).OrderBy(x => x.Date).ToList();
        }

        public Task<List<DriverPaymentDto>> GetPaymentLinesAsync(Guid driverId, DateOnly from, DateOnly to, CancellationToken ct = default) =>
            NotDeleted(_context.DriverPayments).AsNoTracking()
                .Where(p => p.DriverId == driverId && p.Date >= from && p.Date <= to)
                .OrderBy(p => p.Date)
                .Select(p => new DriverPaymentDto
                {
                    Id = p.Id,
                    DriverId = p.DriverId,
                    DriverName = "",
                    Date = p.Date,
                    Type = p.Type.ToString(),
                    Amount = p.Amount,
                    Method = p.Method.ToString(),
                    Description = p.Description
                }).ToListAsync(ct);

        public async Task<List<MachineReportRow>> GetMachineRowsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
        {
            var machines = await NotDeleted(_context.Machines).AsNoTracking()
                .Select(m => new
                {
                    m.Id, m.Name, m.Type, m.Ownership, m.MeterType, m.RentalCostPerHour, m.CurrentMeterReading,
                    m.ServiceInterval, m.LastServiceMeterReading, m.IsActive
                }).ToListAsync(ct);

            var logs = await NotDeleted(_context.WorkLogs).AsNoTracking()
                .Where(w => w.MachineId != null && w.WorkDate >= from && w.WorkDate <= to)
                .GroupBy(w => w.MachineId!.Value)
                .Select(g => new
                {
                    MachineId = g.Key,
                    Days = g.Select(x => x.WorkDate).Distinct().Count(),
                    Hours = g.Sum(x => x.WorkedHours),
                    MeterHours = g.Where(x => x.MeterStart != null && x.MeterEnd != null).Sum(x => x.MeterEnd!.Value - x.MeterStart!.Value),
                    Trips = g.Sum(x => x.TripCount ?? 0),
                    Cost = g.Sum(x => x.DriverCost),
                    Billing = g.Sum(x => x.BillingAmount)
                }).ToListAsync(ct);

            var fuel = await NotDeleted(_context.FuelEntries).AsNoTracking().Where(f => f.Date >= from && f.Date <= to)
                .GroupBy(f => f.MachineId).Select(g => new { MachineId = g.Key, Liters = g.Sum(x => x.Liters), Amount = g.Sum(x => x.TotalAmount) }).ToListAsync(ct);
            var maintenance = await NotDeleted(_context.MaintenanceRecords).AsNoTracking().Where(m => m.Date >= from && m.Date <= to)
                .GroupBy(m => m.MachineId).Select(g => new { MachineId = g.Key, Cost = g.Sum(x => x.Cost) }).ToListAsync(ct);
            var expenses = await NotDeleted(_context.Expenses).AsNoTracking().Where(e => e.MachineId != null && e.Date >= from && e.Date <= to)
                .GroupBy(e => e.MachineId!.Value).Select(g => new { MachineId = g.Key, Amount = g.Sum(x => x.Amount) }).ToListAsync(ct);

            return machines.Select(m =>
            {
                var l = logs.FirstOrDefault(x => x.MachineId == m.Id);
                var f = fuel.FirstOrDefault(x => x.MachineId == m.Id);
                return new MachineReportRow
                {
                    MachineId = m.Id,
                    MachineName = m.Name,
                    Type = m.Type.ToString(),
                    Ownership = m.Ownership.ToString(),
                    MeterType = m.MeterType.ToString(),
                    RentalCostPerHour = m.RentalCostPerHour,
                    CurrentMeterReading = m.CurrentMeterReading,
                    NextServiceAt = m.ServiceInterval.HasValue ? (m.LastServiceMeterReading ?? 0) + m.ServiceInterval : null,
                    WorkDays = l?.Days ?? 0,
                    WorkedHours = l?.Hours ?? 0,
                    MeterHours = l?.MeterHours ?? 0,
                    Trips = l?.Trips ?? 0,
                    DriverCost = l?.Cost ?? 0,
                    BillingAmount = l?.Billing ?? 0,
                    FuelLiters = f?.Liters ?? 0,
                    FuelAmount = f?.Amount ?? 0,
                    MaintenanceCost = maintenance.FirstOrDefault(x => x.MachineId == m.Id)?.Cost ?? 0,
                    ExpenseAmount = expenses.FirstOrDefault(x => x.MachineId == m.Id)?.Amount ?? 0
                };
            })
            .Where(r => machines.First(m => m.Id == r.MachineId).IsActive || r.WorkedHours > 0 || r.FuelAmount > 0 || r.MaintenanceCost > 0)
            .ToList();
        }

        public async Task<List<SiteReportRow>> GetSiteRowsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
        {
            var sites = await NotDeleted(_context.Sites).AsNoTracking()
                .Select(s => new
                {
                    s.Id, s.Name, s.Status, s.PricePerTrip,
                    CustomerName = NotDeleted(_context.Customers).Where(c => c.Id == s.CustomerId).Select(c => c.Name).FirstOrDefault()
                }).ToListAsync(ct);

            var logs = await NotDeleted(_context.WorkLogs).AsNoTracking()
                .Where(w => w.SiteId != null && w.WorkDate >= from && w.WorkDate <= to)
                .GroupBy(w => w.SiteId!.Value)
                .Select(g => new
                {
                    SiteId = g.Key,
                    Days = g.Select(x => x.WorkDate).Distinct().Count(),
                    Hours = g.Sum(x => x.WorkedHours),
                    Trips = g.Sum(x => x.TripCount ?? 0),
                    Volume = g.Sum(x => x.VolumeM3 ?? 0),
                    Cost = g.Sum(x => x.DriverCost),
                    Billing = g.Sum(x => x.BillingAmount)
                }).ToListAsync(ct);

            var fuel = await NotDeleted(_context.FuelEntries).AsNoTracking().Where(f => f.SiteId != null && f.Date >= from && f.Date <= to)
                .GroupBy(f => f.SiteId!.Value).Select(g => new { SiteId = g.Key, Amount = g.Sum(x => x.TotalAmount) }).ToListAsync(ct);
            var expenses = await NotDeleted(_context.Expenses).AsNoTracking().Where(e => e.SiteId != null && e.Date >= from && e.Date <= to)
                .GroupBy(e => e.SiteId!.Value).Select(g => new { SiteId = g.Key, Amount = g.Sum(x => x.Amount) }).ToListAsync(ct);

            return sites.Select(s =>
            {
                var l = logs.FirstOrDefault(x => x.SiteId == s.Id);
                return new SiteReportRow
                {
                    SiteId = s.Id,
                    SiteName = s.Name,
                    CustomerName = s.CustomerName,
                    Status = s.Status.ToString(),
                    PricePerTrip = s.PricePerTrip,
                    WorkDays = l?.Days ?? 0,
                    Hours = l?.Hours ?? 0,
                    Trips = l?.Trips ?? 0,
                    VolumeM3 = l?.Volume ?? 0,
                    HourlyBilling = l?.Billing ?? 0,
                    DriverCost = l?.Cost ?? 0,
                    FuelAmount = fuel.FirstOrDefault(x => x.SiteId == s.Id)?.Amount ?? 0,
                    ExpenseAmount = expenses.FirstOrDefault(x => x.SiteId == s.Id)?.Amount ?? 0
                };
            })
            .Where(r => r.Status == nameof(SiteStatus.Active) || r.Hours > 0 || r.FuelAmount > 0 || r.ExpenseAmount > 0)
            .ToList();
        }

        public Task<SiteStatementDto?> GetSiteStatementHeaderAsync(Guid siteId, CancellationToken ct = default) =>
            NotDeleted(_context.Sites).AsNoTracking().Where(s => s.Id == siteId).Select(s => new SiteStatementDto
            {
                SiteId = s.Id,
                SiteName = s.Name,
                PricePerTrip = s.PricePerTrip,
                CustomerName = NotDeleted(_context.Customers).Where(c => c.Id == s.CustomerId).Select(c => c.Name).FirstOrDefault()
            }).FirstOrDefaultAsync(ct);

        public Task<List<SiteStatementLineDto>> GetSiteStatementLinesAsync(Guid siteId, DateOnly from, DateOnly to, bool onlyApproved, CancellationToken ct = default) =>
            NotDeleted(_context.WorkLogs).AsNoTracking()
                .Where(w => w.SiteId == siteId && w.WorkDate >= from && w.WorkDate <= to && (!onlyApproved || w.Status == RecordStatus.Approved))
                .OrderBy(w => w.WorkDate).ThenBy(w => w.StartTime)
                .Select(w => new SiteStatementLineDto
                {
                    Date = w.WorkDate,
                    MachineName = w.ExternalMachine != null ? "Dış makine: " + w.ExternalMachine : AllMachines.Where(m => m.Id == w.MachineId).Select(m => m.Name).FirstOrDefault(),
                    MachineType = AllMachines.Where(m => m.Id == w.MachineId).Select(m => (MachineType?)m.Type).FirstOrDefault(),
                    DriverName = AllDrivers.Where(d => d.Id == w.DriverId).Select(d => d.FullName).FirstOrDefault()!,
                    StartTime = w.StartTime,
                    EndTime = w.EndTime,
                    Hours = w.WorkedHours,
                    TripCount = w.TripCount,
                    VolumeM3 = w.VolumeM3,
                    BillingHourlyRate = w.BillingHourlyRate,
                    BillingAmount = w.BillingAmount,
                    Status = w.Status.ToString()
                }).ToListAsync(ct);
    }
}
