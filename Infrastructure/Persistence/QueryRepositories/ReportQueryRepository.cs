using Application.Abstractions.QueryRepositories;
using Application.Features.CustomerPayments.DTOs;
using Application.Features.DriverPayments.DTOs;
using Application.Features.Lookups.DTOs;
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
                    VolumeM3 = w.VolumeM3,
                    WeightKg = w.WeightKg,
                    PaidAmount = w.SettlementId != null ? w.DriverCost : w.PaidAmount,
                    PayType = w.Pay.PayType.ToString(),
                    PayRate = w.Pay.Rate,
                    Cost = w.DriverCost,
                    NormalCost = w.NormalDriverCost,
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

        public async Task<List<DriverPaymentDto>> GetPaymentLinesAsync(Guid? driverId, DateOnly from, DateOnly to, CancellationToken ct = default)
        {
            var rows = await NotDeleted(_context.DriverPayments).AsNoTracking()
                .Where(p => (driverId == null || p.DriverId == driverId) && p.Date >= from && p.Date <= to)
                .OrderBy(p => p.Date)
                .Select(p => new DriverPaymentDto
                {
                    Id = p.Id,
                    DriverId = p.DriverId,
                    DriverName = AllDrivers.Where(d => d.Id == p.DriverId).Select(d => d.FullName).FirstOrDefault()!,
                    Date = p.Date,
                    Type = p.Type.ToString(),
                    Amount = p.Amount,
                    Method = p.Method.ToString(),
                    Description = p.Description,
                    SettlementId = p.SettlementId,
                    IsSettlementEntry = p.IsSettlementEntry
                }).ToListAsync(ct);
            await LoadAllocationsAsync(rows, ct);
            return rows;
        }

        public async Task<List<MachineReportRow>> GetMachineRowsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
        {
            var machines = await NotDeleted(_context.Machines).AsNoTracking()
                .Select(m => new
                {
                    m.Id, m.Name, m.Type, m.Ownership, m.MeterType, m.RentalCostPerHour, m.CurrentMeterReading,
                    m.ServiceInterval, m.LastServiceMeterReading, m.IsActive, m.BillingUnit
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
                    Volume = g.Sum(x => x.VolumeM3 ?? 0),
                    Weight = g.Sum(x => x.WeightKg ?? 0),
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
                    BillingUnit = m.BillingUnit.ToString(),
                    RentalCostPerHour = m.RentalCostPerHour,
                    CurrentMeterReading = m.CurrentMeterReading,
                    NextServiceAt = m.ServiceInterval.HasValue ? (m.LastServiceMeterReading ?? 0) + m.ServiceInterval : null,
                    WorkDays = l?.Days ?? 0,
                    WorkedHours = l?.Hours ?? 0,
                    MeterHours = l?.MeterHours ?? 0,
                    Trips = l?.Trips ?? 0,
                    VolumeM3 = l?.Volume ?? 0,
                    WeightKg = l?.Weight ?? 0,
                    DriverCost = l?.Cost ?? 0,
                    BillingAmount = l?.Billing ?? 0,
                    FuelLiters = f?.Liters ?? 0,
                    FuelAmount = f?.Amount ?? 0,
                    MaintenanceCost = maintenance.FirstOrDefault(x => x.MachineId == m.Id)?.Cost ?? 0,
                    ExpenseAmount = expenses.FirstOrDefault(x => x.MachineId == m.Id)?.Amount ?? 0
                };
            })
            .Where(r => machines.First(m => m.Id == r.MachineId).IsActive || r.WorkDays > 0 || r.FuelAmount > 0 || r.MaintenanceCost > 0 || r.ExpenseAmount > 0)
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
                    Weight = g.Sum(x => x.WeightKg ?? 0),
                    Cost = g.Sum(x => x.DriverCost),
                    Hourly = g.Where(x => x.BillingUnit == BillingUnit.Hour).Sum(x => x.BillingAmount),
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
                    WeightKg = l?.Weight ?? 0,
                    HourlyBilling = l?.Hourly ?? 0,
                    TripBilling = (l?.Billing ?? 0) - (l?.Hourly ?? 0),
                    DriverCost = l?.Cost ?? 0,
                    FuelAmount = fuel.FirstOrDefault(x => x.SiteId == s.Id)?.Amount ?? 0,
                    ExpenseAmount = expenses.FirstOrDefault(x => x.SiteId == s.Id)?.Amount ?? 0
                };
            })
            .Where(r => r.Status == nameof(SiteStatus.Active) || r.WorkDays > 0 || r.FuelAmount > 0 || r.ExpenseAmount > 0)
            .ToList();
        }

        public Task<SiteStatementDto?> GetStatementHeaderAsync(Guid? customerId, Guid? siteId, CancellationToken ct = default) =>
            siteId.HasValue
                ? NotDeleted(_context.Sites).AsNoTracking().Where(s => s.Id == siteId).Select(s => new SiteStatementDto
                {
                    SiteId = s.Id,
                    SiteName = s.Name,
                    PricePerTrip = s.PricePerTrip,
                    CustomerId = s.CustomerId,
                    CustomerName = AllCustomers.Where(c => c.Id == s.CustomerId).Select(c => c.Name).FirstOrDefault()
                }).FirstOrDefaultAsync(ct)
                : NotDeleted(_context.Customers).AsNoTracking().Where(c => c.Id == customerId)
                    .Select(c => new SiteStatementDto { CustomerId = c.Id, CustomerName = c.Name }).FirstOrDefaultAsync(ct);

        public async Task<List<WorkLineDto>> GetWorkLinesAsync(WorkLineFilter f, CancellationToken ct = default)
        {
            var q = NotDeleted(_context.WorkLogs).AsNoTracking().Where(w => w.WorkDate >= f.From && w.WorkDate <= f.To);
            if (f.DriverId.HasValue) q = q.Where(w => w.DriverId == f.DriverId);
            if (f.MachineId.HasValue) q = q.Where(w => w.MachineId == f.MachineId);
            if (f.SiteId.HasValue) q = q.Where(w => w.SiteId == f.SiteId);
            if (f.CustomerId.HasValue) q = q.Where(w => AllSites.Any(s => s.Id == w.SiteId && s.CustomerId == f.CustomerId));
            if (f.OnlyApproved) q = q.Where(w => w.Status == RecordStatus.Approved);

            var rows = await q.OrderBy(w => w.WorkDate).ThenBy(w => w.StartTime).ThenBy(w => w.CreatedAt).Select(w => new
            {
                w,
                DriverName = AllDrivers.Where(d => d.Id == w.DriverId).Select(d => d.FullName).FirstOrDefault(),
                Machine = AllMachines.Where(m => m.Id == w.MachineId).Select(m => new { m.Name, m.Type }).FirstOrDefault(),
                Site = AllSites.Where(s => s.Id == w.SiteId).Select(s => new { s.Name, s.CustomerId }).FirstOrDefault()
            }).ToListAsync(ct);
            var customers = await AllCustomers.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);

            return rows.Select(x => new WorkLineDto
            {
                Id = x.w.Id,
                Date = x.w.WorkDate,
                DriverId = x.w.DriverId,
                DriverName = x.DriverName ?? "—",
                MachineId = x.w.MachineId,
                MachineName = x.w.ExternalMachine != null ? "Dış makine: " + x.w.ExternalMachine : x.Machine?.Name,
                MachineType = x.Machine?.Type.ToString(),
                SiteId = x.w.SiteId,
                SiteName = x.Site?.Name,
                CustomerId = x.Site?.CustomerId,
                CustomerName = x.Site?.CustomerId is { } cid ? customers.GetValueOrDefault(cid) : null,
                StartTime = x.w.StartTime,
                EndTime = x.w.EndTime,
                Hours = x.w.WorkedHours,
                OvertimeHours = x.w.OvertimeHours,
                TripCount = x.w.TripCount,
                VolumeM3 = x.w.VolumeM3,
                WeightKg = x.w.WeightKg,
                BillingUnit = x.w.BillingUnit.ToString(),
                UnitPrice = x.w.BillingHourlyRate,
                BillingAmount = x.w.BillingAmount,
                NormalBillingAmount = x.w.NormalBillingAmount,
                NormalCost = x.w.NormalDriverCost,
                DieselPrice = x.w.DieselPrice,
                PayType = x.w.Pay.PayType.ToString(),
                PayRate = x.w.Pay.Rate,
                Cost = x.w.DriverCost,
                PaidAmount = x.w.SettlementId != null ? x.w.DriverCost : x.w.PaidAmount,
                Status = x.w.Status.ToString(),
                Notes = x.w.Notes
            }).ToList();
        }

        public async Task<List<CustomerMoneyRow>> GetBillingTotalsAsync(DateOnly? from, DateOnly to, bool onlyApproved, CancellationToken ct = default)
        {
            var bySite = await NotDeleted(_context.WorkLogs).AsNoTracking()
                .Where(w => (from == null || w.WorkDate >= from) && w.WorkDate <= to && (!onlyApproved || w.Status == RecordStatus.Approved))
                .GroupBy(w => w.SiteId).Select(g => new { SiteId = g.Key, Amount = g.Sum(x => x.BillingAmount) }).ToListAsync(ct);
            var siteCustomers = await AllSites.AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.CustomerId, ct);
            return bySite.Select(x => new CustomerMoneyRow
            {
                SiteId = x.SiteId,
                CustomerId = x.SiteId is { } sid ? siteCustomers.GetValueOrDefault(sid) : null,
                Amount = x.Amount
            }).ToList();
        }

        public Task<List<CustomerMoneyRow>> GetCustomerPaymentTotalsAsync(DateOnly? from, DateOnly to, CancellationToken ct = default) =>
            NotDeleted(_context.CustomerPayments).AsNoTracking().Where(p => (from == null || p.Date >= from) && p.Date <= to)
                .GroupBy(p => new { p.CustomerId, p.SiteId }).Select(g => new CustomerMoneyRow
                {
                    CustomerId = g.Key.CustomerId,
                    SiteId = g.Key.SiteId,
                    Amount = g.Sum(x => x.Amount),
                    AdvanceAmount = g.Where(x => x.Type == CustomerPaymentType.Advance).Sum(x => x.Amount)
                }).ToListAsync(ct);

        public Task<List<LookupItem>> GetCustomerNamesAsync(CancellationToken ct = default) =>
            AllCustomers.AsNoTracking().Select(c => new LookupItem(c.Id, c.Name)).ToListAsync(ct);

        public Task<List<CustomerPaymentDto>> GetCustomerPaymentLinesAsync(DateOnly from, DateOnly to, Guid? customerId, Guid? siteId, CancellationToken ct = default) =>
            ProjectCustomerPayments(NotDeleted(_context.CustomerPayments).AsNoTracking()
                .Where(p => p.Date >= from && p.Date <= to && (customerId == null || p.CustomerId == customerId) && (siteId == null || p.SiteId == siteId))
                .OrderBy(p => p.Date).ThenBy(p => p.CreatedAt)).ToListAsync(ct);

        public Task<List<FuelLineDto>> GetFuelLinesAsync(DateOnly from, DateOnly to, Guid? machineId, CancellationToken ct = default) =>
            NotDeleted(_context.FuelEntries).AsNoTracking().Where(f => f.Date >= from && f.Date <= to && (machineId == null || f.MachineId == machineId))
                .OrderBy(f => f.Date).ThenBy(f => f.CreatedAt).Select(f => new FuelLineDto
                {
                    Date = f.Date,
                    MachineName = AllMachines.Where(m => m.Id == f.MachineId).Select(m => m.Name).FirstOrDefault()!,
                    DriverName = AllDrivers.Where(d => d.Id == f.DriverId).Select(d => d.FullName).FirstOrDefault(),
                    SiteName = AllSites.Where(s => s.Id == f.SiteId).Select(s => s.Name).FirstOrDefault(),
                    FuelType = f.FuelType.ToString(),
                    Liters = f.Liters,
                    UnitPrice = f.UnitPrice,
                    Amount = f.TotalAmount,
                    PaymentMethod = f.PaymentMethod.ToString(),
                    Station = f.Station,
                    Status = f.Status.ToString()
                }).ToListAsync(ct);

        public Task<List<ExpenseLineDto>> GetExpenseLinesAsync(DateOnly from, DateOnly to, CancellationToken ct = default) =>
            NotDeleted(_context.Expenses).AsNoTracking().Where(e => e.Date >= from && e.Date <= to)
                .OrderBy(e => e.Date).ThenBy(e => e.CreatedAt).Select(e => new ExpenseLineDto
                {
                    Date = e.Date,
                    Category = e.Category.ToString(),
                    DriverName = AllDrivers.Where(d => d.Id == e.DriverId).Select(d => d.FullName).FirstOrDefault(),
                    MachineName = AllMachines.Where(m => m.Id == e.MachineId).Select(m => m.Name).FirstOrDefault(),
                    SiteName = AllSites.Where(s => s.Id == e.SiteId).Select(s => s.Name).FirstOrDefault(),
                    Amount = e.Amount,
                    PaymentMethod = e.PaymentMethod.ToString(),
                    Description = e.Description,
                    Status = e.Status.ToString()
                }).ToListAsync(ct);

        public Task<List<MaintenanceLineDto>> GetMaintenanceLinesAsync(DateOnly from, DateOnly to, Guid? machineId, CancellationToken ct = default) =>
            NotDeleted(_context.MaintenanceRecords).AsNoTracking().Where(m => m.Date >= from && m.Date <= to && (machineId == null || m.MachineId == machineId))
                .OrderBy(m => m.Date).Select(m => new MaintenanceLineDto
                {
                    Date = m.Date,
                    MachineName = AllMachines.Where(x => x.Id == m.MachineId).Select(x => x.Name).FirstOrDefault()!,
                    Type = m.Type.ToString(),
                    Cost = m.Cost,
                    PerformedBy = m.PerformedBy,
                    Description = m.Description
                }).ToListAsync(ct);
    }
}
