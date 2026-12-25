using Application.Abstractions.QueryRepositories;
using Application.Features.Reports.DTOs;
using Application.Features.Settlements.DTOs;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

using static Infrastructure.Persistence.QueryRepositories.QueryHelpers;

namespace Infrastructure.Persistence.QueryRepositories
{
    public class SettlementQueryRepository : RecordQueryRepositoryBase, ISettlementQueryRepository
    {
        public SettlementQueryRepository(ApplicationDbContext context) : base(context) { }

        public async Task<SettlementSource> GetSourceAsync(Guid? driverId, DateOnly from, DateOnly to, CancellationToken ct = default)
        {
            var companyFuel = await NotDeleted(_context.FuelEntries).AsNoTracking()
                .Where(x => x.DriverId != null && (driverId == null || x.DriverId == driverId) && x.PaymentMethod != PaymentMethod.PaidByDriver && x.Date >= from && x.Date <= to)
                .GroupBy(x => x.DriverId!.Value).Select(g => new CompanyPaidRow { DriverId = g.Key, Count = g.Count(), Amount = g.Sum(x => x.TotalAmount) }).ToListAsync(ct);
            var companyExpenses = await NotDeleted(_context.Expenses).AsNoTracking()
                .Where(x => x.DriverId != null && (driverId == null || x.DriverId == driverId) && x.PaymentMethod != PaymentMethod.PaidByDriver && x.Date >= from && x.Date <= to)
                .GroupBy(x => x.DriverId!.Value).Select(g => new CompanyPaidRow { DriverId = g.Key, Count = g.Count(), Amount = g.Sum(x => x.Amount) }).ToListAsync(ct);

            return new SettlementSource
            {
                Drivers = await NotDeleted(_context.Drivers).AsNoTracking().Where(d => driverId == null || d.Id == driverId)
                    .Select(d => new DriverInfoRow { Id = d.Id, FullName = d.FullName, EmploymentType = d.EmploymentType, IsActive = d.IsActive }).ToListAsync(ct),
                Rates = await _context.DriverRates.AsNoTracking().Where(r => driverId == null || r.DriverId == driverId)
                    .Select(r => new DriverRateRow { DriverId = r.DriverId, EffectiveFrom = r.EffectiveFrom, PayType = r.PayType, Amount = r.Amount }).ToListAsync(ct),
                Open = await LoadItemsAsync(
                    NotDeleted(_context.WorkLogs).Where(x => x.SettlementId == null && (x.PaidAmount == 0 || x.PaidAmount < x.DriverCost) && x.WorkDate <= to && (driverId == null || x.DriverId == driverId)),
                    NotDeleted(_context.FuelEntries).Where(x => x.SettlementId == null && x.Date <= to && x.DriverId != null && x.PaymentMethod == PaymentMethod.PaidByDriver && (driverId == null || x.DriverId == driverId)),
                    NotDeleted(_context.Expenses).Where(x => x.SettlementId == null && x.Date <= to && x.DriverId != null && x.PaymentMethod == PaymentMethod.PaidByDriver && (driverId == null || x.DriverId == driverId)),
                    NotDeleted(_context.DriverPayments).Where(x => x.SettlementId == null && x.Allocations.Sum(a => a.Amount) < x.Amount && (driverId == null || x.DriverId == driverId)), ct),
                Settlements = await Project(NotDeleted(_context.DriverSettlements).AsNoTracking().Where(x => driverId == null || x.DriverId == driverId)).ToListAsync(ct),
                DirectPaid = await NotDeleted(_context.WorkLogs).AsNoTracking()
                    .Where(x => x.PaidAmount > 0 && x.WorkDate >= from && x.WorkDate <= to && (driverId == null || x.DriverId == driverId))
                    .GroupBy(x => x.DriverId).Select(g => new CompanyPaidRow { DriverId = g.Key, Count = g.Count(), Amount = g.Sum(x => x.PaidAmount) }).ToListAsync(ct),
                CompanyPaid = companyFuel.Concat(companyExpenses).GroupBy(x => x.DriverId)
                    .Select(g => new CompanyPaidRow { DriverId = g.Key, Count = g.Sum(x => x.Count), Amount = g.Sum(x => x.Amount) }).ToList()
            };
        }

        public async Task<SettlementReportDto> GetReportAsync(Guid? driverId, DateOnly from, DateOnly to, CancellationToken ct = default)
        {
            var settlements = await Project(NotDeleted(_context.DriverSettlements).AsNoTracking()
                .Where(x => x.PaidDate >= from && x.PaidDate <= to && (driverId == null || x.DriverId == driverId))
                .OrderByDescending(x => x.PaidDate).ThenByDescending(x => x.CreatedAt)).ToListAsync(ct);

            // Ayrıca verilen para: avans, elle girilmiş maaş ve masraf iadesi. Prim/kesinti para hareketi değildir.
            var other = await NotDeleted(_context.DriverPayments).AsNoTracking()
                .Where(x => !x.IsSettlementEntry && x.Date >= from && x.Date <= to && (driverId == null || x.DriverId == driverId)
                            && (x.Type == DriverPaymentType.Advance || x.Type == DriverPaymentType.Salary || x.Type == DriverPaymentType.Reimbursement))
                .GroupBy(x => x.DriverId).Select(g => new { DriverId = g.Key, Amount = g.Sum(x => x.Amount) }).ToListAsync(ct);

            var ids = settlements.Select(x => x.DriverId).Concat(other.Select(x => x.DriverId)).Distinct().ToList();
            var names = await AllDrivers.AsNoTracking().Where(d => ids.Contains(d.Id)).Select(d => new { d.Id, d.FullName }).ToDictionaryAsync(d => d.Id, d => d.FullName, ct);
            var rows = ids.Select(id =>
            {
                var own = settlements.Where(x => x.DriverId == id).ToList();
                var row = new DriverPaidRow
                {
                    DriverId = id,
                    DriverName = names.GetValueOrDefault(id, "—"),
                    SettlementAmount = own.Sum(x => x.PaidAmount),
                    ExtraAmount = own.Sum(x => x.ExtraAmount),
                    OtherAmount = other.Where(x => x.DriverId == id).Sum(x => x.Amount)
                };
                row.TotalAmount = row.SettlementAmount + row.OtherAmount;
                return row;
            }).OrderByDescending(x => x.TotalAmount).ToList();

            return new SettlementReportDto
            {
                TotalAmount = rows.Sum(x => x.TotalAmount),
                SettlementAmount = rows.Sum(x => x.SettlementAmount),
                ExtraAmount = rows.Sum(x => x.ExtraAmount),
                OtherAmount = rows.Sum(x => x.OtherAmount),
                Drivers = rows,
                Settlements = settlements
            };
        }

        public async Task<SettlementDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var dto = await Project(NotDeleted(_context.DriverSettlements).AsNoTracking().Where(x => x.Id == id)).FirstOrDefaultAsync(ct);
            if (dto is null) return null;
            dto.Items = await LoadItemsAsync(
                NotDeleted(_context.WorkLogs).Where(x => x.SettlementId == id),
                NotDeleted(_context.FuelEntries).Where(x => x.SettlementId == id),
                NotDeleted(_context.Expenses).Where(x => x.SettlementId == id),
                NotDeleted(_context.DriverPayments).Where(x => x.SettlementId == id && !x.IsSettlementEntry), ct);
            return dto;
        }

        private async Task<SettlementItems> LoadItemsAsync(IQueryable<WorkLog> logs, IQueryable<FuelEntry> fuel, IQueryable<Expense> expenses, IQueryable<DriverPayment> payments, CancellationToken ct)
        {
            var fuelRows = await fuel.AsNoTracking().Select(f => new
            {
                f.Id, f.DriverId, f.Date, f.Liters, f.TotalAmount, f.Status,
                Machine = AllMachines.Where(m => m.Id == f.MachineId).Select(m => m.Name).FirstOrDefault()
            }).ToListAsync(ct);
            var expenseRows = await expenses.AsNoTracking().Select(e => new { e.Id, e.DriverId, e.Date, e.Category, e.Description, e.Amount, e.Status }).ToListAsync(ct);

            return new SettlementItems
            {
                WorkLogs = await logs.AsNoTracking().OrderBy(w => w.WorkDate).Select(w => new SettlementWorkLine
                {
                    Id = w.Id,
                    DriverId = w.DriverId,
                    Date = w.WorkDate,
                    MachineName = w.ExternalMachine != null ? "Dış makine: " + w.ExternalMachine : AllMachines.Where(m => m.Id == w.MachineId).Select(m => m.Name).FirstOrDefault(),
                    SiteName = AllSites.Where(s => s.Id == w.SiteId).Select(s => s.Name).FirstOrDefault(),
                    Hours = w.WorkedHours,
                    OvertimeHours = w.OvertimeHours,
                    PayType = w.Pay.PayType.ToString(),
                    PayRate = w.Pay.Rate,
                    Amount = w.DriverCost - w.PaidAmount,
                    AlreadyPaid = w.PaidAmount,
                    NormalCost = w.NormalDriverCost,
                    IsPending = w.Status == RecordStatus.Pending
                }).ToListAsync(ct),
                Reimbursements = fuelRows.Select(f => new SettlementReimbursementLine
                {
                    Id = f.Id, DriverId = f.DriverId!.Value, RecordType = RecordType.FuelEntry, Date = f.Date,
                    Description = $"{f.Liters:0.##} lt · {f.Machine}", Amount = f.TotalAmount, IsPending = f.Status == RecordStatus.Pending
                }).Concat(expenseRows.Select(e => new SettlementReimbursementLine
                {
                    Id = e.Id, DriverId = e.DriverId!.Value, RecordType = RecordType.Expense, Date = e.Date, Category = e.Category.ToString(),
                    Description = e.Description, Amount = e.Amount, IsPending = e.Status == RecordStatus.Pending
                })).OrderBy(x => x.Date).ToList(),
                Payments = await payments.AsNoTracking().OrderBy(p => p.Date).Select(p => new SettlementPaymentLine
                {
                    Id = p.Id, DriverId = p.DriverId, Date = p.Date, Type = p.Type, Amount = p.Amount - p.Allocations.Sum(a => a.Amount), Description = p.Description
                }).ToListAsync(ct)
            };
        }

        private IQueryable<SettlementDto> Project(IQueryable<DriverSettlement> q) => q.Select(x => new SettlementDto
        {
            Id = x.Id,
            DriverId = x.DriverId,
            DriverName = AllDrivers.Where(d => d.Id == x.DriverId).Select(d => d.FullName).FirstOrDefault()!,
            PeriodFrom = x.PeriodFrom,
            PeriodTo = x.PeriodTo,
            PaidDate = x.PaidDate,
            Method = x.Method.ToString(),
            WorkLogCount = x.WorkLogCount,
            WorkDays = x.WorkDays,
            WorkHours = x.WorkHours,
            WorkAmount = x.WorkAmount,
            SalaryAmount = x.SalaryAmount,
            ReimbursementAmount = x.ReimbursementAmount,
            BonusAmount = x.BonusAmount,
            DeductedAmount = x.DeductedAmount,
            ExtraAmount = x.ExtraAmount,
            ExtraReason = x.ExtraReason,
            PaidAmount = x.PaidAmount,
            Note = x.Note
        });
    }
}
