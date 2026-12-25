using Application.Abstractions.QueryRepositories;
using Application.Features.AlertRules.DTOs;
using Application.Features.Alerts.DTOs;
using Application.Features.Alerts.Queries.GetAlerts;
using Application.Features.CustomerPayments.DTOs;
using Application.Features.CustomerPayments.Queries.GetCustomerPayments;
using Application.Features.DriverPayments.DTOs;
using Application.Features.DriverPayments.Queries.GetDriverPayments;
using Application.Features.Expenses.DTOs;
using Application.Features.Expenses.Queries.GetExpenses;
using Application.Features.FuelEntries.DTOs;
using Application.Features.FuelEntries.Queries.GetFuelEntries;
using Application.Features.Records.DTOs;
using Application.Features.WorkLogs.DTOs;
using Application.Features.WorkLogs.Queries.GetWorkLogs;
using Application.Shared.Pagination;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

using static Infrastructure.Persistence.QueryRepositories.QueryHelpers;

namespace Infrastructure.Persistence.QueryRepositories
{
    /// <summary>Silinmiş operatör/makine/şantiye adlarının geçmiş kayıtlarda görünmeye devam etmesi için soft-delete filtresiz setler.</summary>
    public abstract class RecordQueryRepositoryBase
    {
        protected readonly ApplicationDbContext _context;
        protected RecordQueryRepositoryBase(ApplicationDbContext context) => _context = context;

        protected IQueryable<CustomerPaymentDto> ProjectCustomerPayments(IQueryable<CustomerPayment> q) => q.Select(x => new CustomerPaymentDto
        {
            Id = x.Id,
            CustomerId = x.CustomerId,
            CustomerName = AllCustomers.Where(c => c.Id == x.CustomerId).Select(c => c.Name).FirstOrDefault()!,
            SiteId = x.SiteId,
            SiteName = AllSites.Where(s => s.Id == x.SiteId).Select(s => s.Name).FirstOrDefault(),
            Date = x.Date,
            Type = x.Type.ToString(),
            Amount = x.Amount,
            Method = x.Method.ToString(),
            Description = x.Description
        });

        /// <summary>Ödemelerin hangi puantajlara sayıldığını doldurur.</summary>
        protected async Task LoadAllocationsAsync(IReadOnlyCollection<DriverPaymentDto> payments, CancellationToken ct)
        {
            var ids = payments.Select(p => p.Id).ToList();
            if (ids.Count == 0) return;
            var rows = await _context.WorkLogPayments.AsNoTracking().Where(a => ids.Contains(a.DriverPaymentId))
                .Join(_context.WorkLogs.IgnoreQueryFilters([QueryFilters.SoftDelete]), a => a.WorkLogId, w => w.Id, (a, w) => new
                {
                    a.DriverPaymentId, a.WorkLogId, a.Amount, w.WorkDate,
                    MachineName = w.ExternalMachine ?? AllMachines.Where(m => m.Id == w.MachineId).Select(m => m.Name).FirstOrDefault(),
                    SiteName = AllSites.Where(s => s.Id == w.SiteId).Select(s => s.Name).FirstOrDefault()
                }).ToListAsync(ct);
            foreach (var p in payments)
                p.Allocations = rows.Where(x => x.DriverPaymentId == p.Id).OrderBy(x => x.WorkDate).Select(x => new PaymentAllocationDto
                {
                    WorkLogId = x.WorkLogId, Date = x.WorkDate, MachineName = x.MachineName, SiteName = x.SiteName, Amount = x.Amount
                }).ToList();
        }

        protected IQueryable<Driver> AllDrivers => _context.Drivers.IgnoreQueryFilters([QueryFilters.SoftDelete]);
        protected IQueryable<Machine> AllMachines => _context.Machines.IgnoreQueryFilters([QueryFilters.SoftDelete]);
        protected IQueryable<Site> AllSites => _context.Sites.IgnoreQueryFilters([QueryFilters.SoftDelete]);
        protected IQueryable<Customer> AllCustomers => _context.Customers.IgnoreQueryFilters([QueryFilters.SoftDelete]);
        protected IQueryable<Alert> OpenAlerts => _context.Alerts.Where(a => a.Status == AlertStatus.Open);
    }

    public class WorkLogQueryRepository : RecordQueryRepositoryBase, IWorkLogQueryRepository
    {
        public WorkLogQueryRepository(ApplicationDbContext context) : base(context) { }

        public async Task<PagedResultWithSummary<WorkLogDto, WorkLogSummaryDto>> GetWorkLogsAsync(GetWorkLogsQuery r, CancellationToken ct = default)
        {
            var q = NotDeleted(_context.WorkLogs).AsNoTracking();
            if (r.StartDate.HasValue) q = q.Where(x => x.WorkDate >= r.StartDate);
            if (r.EndDate.HasValue) q = q.Where(x => x.WorkDate <= r.EndDate);
            if (r.DriverId.HasValue) q = q.Where(x => x.DriverId == r.DriverId);
            if (r.MachineId.HasValue) q = q.Where(x => x.MachineId == r.MachineId);
            if (r.SiteId.HasValue) q = q.Where(x => x.SiteId == r.SiteId);
            if (r.Status.HasValue) q = q.Where(x => x.Status == r.Status);
            if (r.Paid == true) q = q.Where(x => x.SettlementId != null || (x.PaidAmount > 0 && x.PaidAmount >= x.DriverCost));
            if (r.Paid == false) q = q.Where(x => x.SettlementId == null && (x.PaidAmount == 0 || x.PaidAmount < x.DriverCost));
            if (r.OnlyCorrected) q = q.Where(x => x.IsCorrected);
            if (r.OnlyWithOpenAlerts) q = q.Where(x => OpenAlerts.Any(a => a.RecordId == x.Id));

            if (r.OnlyUnpriced) q = q.Where(x => x.BillingAmount == 0 && x.NormalBillingAmount == null);

            var summary = await q.GroupBy(_ => 1).Select(g => new WorkLogSummaryDto
            {
                Count = g.Count(),
                TotalHours = g.Sum(x => x.WorkedHours),
                OvertimeHours = g.Sum(x => x.OvertimeHours),
                DriverCost = g.Sum(x => x.DriverCost),
                UnpaidCost = g.Where(x => x.SettlementId == null).Sum(x => x.DriverCost - x.PaidAmount),
                BillingAmount = g.Sum(x => x.BillingAmount),
                Trips = g.Sum(x => x.TripCount ?? 0),
                VolumeM3 = g.Sum(x => x.VolumeM3 ?? 0),
                WeightKg = g.Sum(x => x.WeightKg ?? 0),
                PendingCount = g.Count(x => x.Status == RecordStatus.Pending)
            }).FirstOrDefaultAsync(ct) ?? new WorkLogSummaryDto { DriverCost = 0, UnpaidCost = 0, BillingAmount = 0 };
            summary.DayCount = await q.Select(x => new { x.DriverId, x.WorkDate }).Distinct().CountAsync(ct);

            var page = await Project(q.OrderByDescending(x => x.WorkDate).ThenByDescending(x => x.CreatedAt)).ToPaginatedAsync(r, ct);
            return new PagedResultWithSummary<WorkLogDto, WorkLogSummaryDto> { Page = page, Summary = summary };
        }

        public Task<WorkLogDto?> GetWorkLogByIdAsync(Guid id, CancellationToken ct = default) =>
            Project(NotDeleted(_context.WorkLogs).AsNoTracking().Where(x => x.Id == id)).FirstOrDefaultAsync(ct);

        public async Task<List<WorkLogPaymentDto>> GetPaymentsAsync(Guid workLogId, CancellationToken ct = default)
        {
            var direct = await _context.WorkLogPayments.AsNoTracking().Where(a => a.WorkLogId == workLogId)
                .Join(NotDeleted(_context.DriverPayments), a => a.DriverPaymentId, p => p.Id, (a, p) => new WorkLogPaymentDto
                {
                    PaymentId = p.Id, Date = p.Date, Type = p.Type.ToString(), Method = p.Method.ToString(), Amount = a.Amount, Description = p.Description
                }).ToListAsync(ct);
            var settled = await NotDeleted(_context.WorkLogs).AsNoTracking().Where(w => w.Id == workLogId && w.SettlementId != null)
                .Join(NotDeleted(_context.DriverSettlements), w => w.SettlementId, s => s.Id, (w, s) => new WorkLogPaymentDto
                {
                    SettlementId = s.Id, Date = s.PaidDate, Method = s.Method.ToString(), Amount = w.DriverCost - w.PaidAmount
                }).ToListAsync(ct);
            return direct.Concat(settled).OrderBy(x => x.Date).ToList();
        }

        private IQueryable<WorkLogDto> Project(IQueryable<WorkLog> q) => q.Select(x => new WorkLogDto
        {
            Id = x.Id,
            DriverId = x.DriverId,
            DriverName = AllDrivers.Where(d => d.Id == x.DriverId).Select(d => d.FullName).FirstOrDefault()!,
            MachineId = x.MachineId,
            MachineName = x.ExternalMachine != null ? "Dış makine: " + x.ExternalMachine : AllMachines.Where(m => m.Id == x.MachineId).Select(m => m.Name).FirstOrDefault(),
            ExternalMachine = x.ExternalMachine,
            SiteId = x.SiteId,
            SiteName = AllSites.Where(s => s.Id == x.SiteId).Select(s => s.Name).FirstOrDefault(),
            WorkDate = x.WorkDate,
            StartTime = x.StartTime,
            EndTime = x.EndTime,
            BreakMinutes = x.BreakMinutes,
            WorkedHours = x.WorkedHours,
            ReportedWorkedHours = x.ReportedWorkedHours,
            MeterStart = x.MeterStart,
            MeterEnd = x.MeterEnd,
            TripCount = x.TripCount,
            VolumeM3 = x.VolumeM3,
            WeightKg = x.WeightKg,
            CustomerName = AllCustomers.Where(c => c.Id == AllSites.Where(s => s.Id == x.SiteId).Select(s => s.CustomerId).FirstOrDefault()).Select(c => c.Name).FirstOrDefault(),
            DieselPrice = x.DieselPrice,
            BillingUnit = x.BillingUnit.ToString(),
            Notes = x.Notes,
            Status = x.Status.ToString(),
            IsCorrected = x.IsCorrected,
            PayType = x.Pay.PayType.ToString(),
            PayRate = x.Pay.Rate,
            RegularHours = x.RegularHours,
            OvertimeHours = x.OvertimeHours,
            DriverCost = x.DriverCost,
            BillingHourlyRate = x.BillingHourlyRate,
            BillingAmount = x.BillingAmount,
            NormalBillingAmount = x.NormalBillingAmount,
            NormalDriverCost = x.NormalDriverCost,
            IsSettled = x.SettlementId != null,
            IsPaid = x.SettlementId != null || (x.PaidAmount > 0 && x.PaidAmount >= x.DriverCost),
            PaidAmount = x.SettlementId != null ? x.DriverCost : x.PaidAmount,
            RemainingAmount = x.SettlementId != null ? 0 : x.DriverCost - x.PaidAmount,
            OpenAlertCount = OpenAlerts.Count(a => a.RecordId == x.Id),
            CreatedAt = x.CreatedAt
        });
    }

    public class FuelEntryQueryRepository : RecordQueryRepositoryBase, IFuelEntryQueryRepository
    {
        public FuelEntryQueryRepository(ApplicationDbContext context) : base(context) { }

        public async Task<PagedResultWithSummary<FuelEntryDto, FuelSummaryDto>> GetFuelEntriesAsync(GetFuelEntriesQuery r, CancellationToken ct = default)
        {
            var q = NotDeleted(_context.FuelEntries).AsNoTracking();
            if (r.Id.HasValue) q = q.Where(x => x.Id == r.Id);
            if (r.StartDate.HasValue) q = q.Where(x => x.Date >= r.StartDate);
            if (r.EndDate.HasValue) q = q.Where(x => x.Date <= r.EndDate);
            if (r.DriverId.HasValue) q = q.Where(x => x.DriverId == r.DriverId);
            if (r.MachineId.HasValue) q = q.Where(x => x.MachineId == r.MachineId);
            if (r.SiteId.HasValue) q = q.Where(x => x.SiteId == r.SiteId);
            if (r.PaymentMethod.HasValue) q = q.Where(x => x.PaymentMethod == r.PaymentMethod);
            if (r.Status.HasValue) q = q.Where(x => x.Status == r.Status);
            if (r.Paid == true) q = q.Where(x => x.SettlementId != null);
            if (r.Paid == false) q = q.Where(x => x.SettlementId == null && x.DriverId != null && x.PaymentMethod == PaymentMethod.PaidByDriver);
            if (r.OnlyCorrected) q = q.Where(x => x.IsCorrected);
            if (r.OnlyWithOpenAlerts) q = q.Where(x => OpenAlerts.Any(a => a.RecordId == x.Id));

            var summary = await q.GroupBy(_ => 1).Select(g => new FuelSummaryDto
            {
                Count = g.Count(),
                TotalLiters = g.Sum(x => x.Liters),
                TotalAmount = g.Sum(x => x.TotalAmount),
                PaidByDriverAmount = g.Where(x => x.PaymentMethod == PaymentMethod.PaidByDriver).Sum(x => x.TotalAmount),
                PendingCount = g.Count(x => x.Status == RecordStatus.Pending)
            }).FirstOrDefaultAsync(ct) ?? new FuelSummaryDto();
            summary.AverageUnitPrice = summary.TotalLiters > 0 ? Math.Round(summary.TotalAmount / summary.TotalLiters, 2) : 0;

            var page = await q.OrderByDescending(x => x.Date).ThenByDescending(x => x.CreatedAt).Select(x => new FuelEntryDto
            {
                Id = x.Id,
                DriverId = x.DriverId,
                DriverName = AllDrivers.Where(d => d.Id == x.DriverId).Select(d => d.FullName).FirstOrDefault(),
                MachineId = x.MachineId,
                MachineName = AllMachines.Where(m => m.Id == x.MachineId).Select(m => m.Name).FirstOrDefault()!,
                SiteId = x.SiteId,
                SiteName = AllSites.Where(s => s.Id == x.SiteId).Select(s => s.Name).FirstOrDefault(),
                Date = x.Date,
                FuelType = x.FuelType.ToString(),
                Liters = x.Liters,
                UnitPrice = x.UnitPrice,
                TotalAmount = x.TotalAmount,
                ReportedLiters = x.ReportedLiters,
                ReportedTotalAmount = x.ReportedTotalAmount,
                MeterReading = x.MeterReading,
                Station = x.Station,
                PaymentMethod = x.PaymentMethod.ToString(),
                ReceiptNumber = x.ReceiptNumber,
                Notes = x.Notes,
                Status = x.Status.ToString(),
                IsCorrected = x.IsCorrected,
                IsPaid = x.DriverId != null && x.PaymentMethod == PaymentMethod.PaidByDriver ? x.SettlementId != null : null,
                OpenAlertCount = OpenAlerts.Count(a => a.RecordId == x.Id),
                CreatedAt = x.CreatedAt
            }).ToPaginatedAsync(r, ct);

            return new PagedResultWithSummary<FuelEntryDto, FuelSummaryDto> { Page = page, Summary = summary };
        }
    }

    public class ExpenseQueryRepository : RecordQueryRepositoryBase, IExpenseQueryRepository
    {
        public ExpenseQueryRepository(ApplicationDbContext context) : base(context) { }

        public async Task<PagedResultWithSummary<ExpenseDto, ExpenseSummaryDto>> GetExpensesAsync(GetExpensesQuery r, CancellationToken ct = default)
        {
            var q = NotDeleted(_context.Expenses).AsNoTracking();
            if (r.Id.HasValue) q = q.Where(x => x.Id == r.Id);
            if (r.StartDate.HasValue) q = q.Where(x => x.Date >= r.StartDate);
            if (r.EndDate.HasValue) q = q.Where(x => x.Date <= r.EndDate);
            if (r.DriverId.HasValue) q = q.Where(x => x.DriverId == r.DriverId);
            if (r.MachineId.HasValue) q = q.Where(x => x.MachineId == r.MachineId);
            if (r.SiteId.HasValue) q = q.Where(x => x.SiteId == r.SiteId);
            if (r.Category.HasValue) q = q.Where(x => x.Category == r.Category);
            if (r.Status.HasValue) q = q.Where(x => x.Status == r.Status);
            if (r.Paid == true) q = q.Where(x => x.SettlementId != null);
            if (r.Paid == false) q = q.Where(x => x.SettlementId == null && x.DriverId != null && x.PaymentMethod == PaymentMethod.PaidByDriver);

            var summary = await q.GroupBy(_ => 1).Select(g => new ExpenseSummaryDto
            {
                Count = g.Count(),
                TotalAmount = g.Sum(x => x.Amount),
                PaidByDriverAmount = g.Where(x => x.PaymentMethod == PaymentMethod.PaidByDriver).Sum(x => x.Amount),
                PendingCount = g.Count(x => x.Status == RecordStatus.Pending)
            }).FirstOrDefaultAsync(ct) ?? new ExpenseSummaryDto();

            var page = await q.OrderByDescending(x => x.Date).ThenByDescending(x => x.CreatedAt).Select(x => new ExpenseDto
            {
                Id = x.Id,
                DriverId = x.DriverId,
                DriverName = AllDrivers.Where(d => d.Id == x.DriverId).Select(d => d.FullName).FirstOrDefault(),
                Date = x.Date,
                Category = x.Category.ToString(),
                Amount = x.Amount,
                ReportedAmount = x.ReportedAmount,
                MachineId = x.MachineId,
                MachineName = AllMachines.Where(m => m.Id == x.MachineId).Select(m => m.Name).FirstOrDefault(),
                SiteId = x.SiteId,
                SiteName = AllSites.Where(s => s.Id == x.SiteId).Select(s => s.Name).FirstOrDefault(),
                PaymentMethod = x.PaymentMethod.ToString(),
                Description = x.Description,
                Status = x.Status.ToString(),
                IsCorrected = x.IsCorrected,
                IsPaid = x.DriverId != null && x.PaymentMethod == PaymentMethod.PaidByDriver ? x.SettlementId != null : null,
                OpenAlertCount = OpenAlerts.Count(a => a.RecordId == x.Id),
                CreatedAt = x.CreatedAt
            }).ToPaginatedAsync(r, ct);

            return new PagedResultWithSummary<ExpenseDto, ExpenseSummaryDto> { Page = page, Summary = summary };
        }
    }

    public class DriverPaymentQueryRepository : RecordQueryRepositoryBase, IDriverPaymentQueryRepository
    {
        public DriverPaymentQueryRepository(ApplicationDbContext context) : base(context) { }

        public async Task<PagedResultWithSummary<DriverPaymentDto, DriverPaymentSummaryDto>> GetPaymentsAsync(GetDriverPaymentsQuery r, CancellationToken ct = default)
        {
            var q = NotDeleted(_context.DriverPayments).AsNoTracking();
            if (r.StartDate.HasValue) q = q.Where(x => x.Date >= r.StartDate);
            if (r.EndDate.HasValue) q = q.Where(x => x.Date <= r.EndDate);
            if (r.DriverId.HasValue) q = q.Where(x => x.DriverId == r.DriverId);
            if (r.Type.HasValue) q = q.Where(x => x.Type == r.Type);

            var summary = await q.GroupBy(_ => 1).Select(g => new DriverPaymentSummaryDto
            {
                Count = g.Count(),
                TotalAdvance = g.Where(x => x.Type == DriverPaymentType.Advance).Sum(x => x.Amount),
                TotalSalary = g.Where(x => x.Type == DriverPaymentType.Salary).Sum(x => x.Amount),
                TotalBonus = g.Where(x => x.Type == DriverPaymentType.Bonus).Sum(x => x.Amount),
                TotalDeduction = g.Where(x => x.Type == DriverPaymentType.Deduction).Sum(x => x.Amount),
                TotalReimbursement = g.Where(x => x.Type == DriverPaymentType.Reimbursement).Sum(x => x.Amount)
            }).FirstOrDefaultAsync(ct) ?? new DriverPaymentSummaryDto();

            var page = await q.OrderByDescending(x => x.Date).ThenByDescending(x => x.CreatedAt).Select(x => new DriverPaymentDto
            {
                Id = x.Id,
                DriverId = x.DriverId,
                DriverName = AllDrivers.Where(d => d.Id == x.DriverId).Select(d => d.FullName).FirstOrDefault()!,
                Date = x.Date,
                Type = x.Type.ToString(),
                Amount = x.Amount,
                Method = x.Method.ToString(),
                Description = x.Description,
                SettlementId = x.SettlementId,
                IsSettlementEntry = x.IsSettlementEntry
            }).ToPaginatedAsync(r, ct);

            await LoadAllocationsAsync(page.Items, ct);
            return new PagedResultWithSummary<DriverPaymentDto, DriverPaymentSummaryDto> { Page = page, Summary = summary };
        }

        public async Task<List<PayableWorkLogDto>> GetPayableWorkLogsAsync(Guid driverId, Guid? paymentId, CancellationToken ct = default)
        {
            var own = paymentId == null ? new Dictionary<Guid, decimal>()
                : await _context.WorkLogPayments.AsNoTracking().Where(a => a.DriverPaymentId == paymentId).ToDictionaryAsync(a => a.WorkLogId, a => a.Amount, ct);
            var ids = own.Keys.ToList();
            var rows = await NotDeleted(_context.WorkLogs).AsNoTracking()
                .Where(w => w.DriverId == driverId && w.SettlementId == null && (w.PaidAmount < w.DriverCost || ids.Contains(w.Id)))
                .OrderBy(w => w.WorkDate).ThenBy(w => w.CreatedAt)
                .Select(w => new PayableWorkLogDto
                {
                    Id = w.Id,
                    Date = w.WorkDate,
                    MachineName = w.ExternalMachine != null ? "Dış makine: " + w.ExternalMachine : AllMachines.Where(m => m.Id == w.MachineId).Select(m => m.Name).FirstOrDefault(),
                    SiteName = AllSites.Where(s => s.Id == w.SiteId).Select(s => s.Name).FirstOrDefault(),
                    Hours = w.WorkedHours,
                    TripCount = w.TripCount,
                    Cost = w.DriverCost,
                    NormalCost = w.NormalDriverCost,
                    PaidAmount = w.PaidAmount
                }).ToListAsync(ct);
            foreach (var row in rows) row.PaidAmount -= own.GetValueOrDefault(row.Id);
            return rows;
        }
    }

    public class CustomerPaymentQueryRepository : RecordQueryRepositoryBase, ICustomerPaymentQueryRepository
    {
        public CustomerPaymentQueryRepository(ApplicationDbContext context) : base(context) { }

        public async Task<PagedResultWithSummary<CustomerPaymentDto, CustomerPaymentSummaryDto>> GetPaymentsAsync(GetCustomerPaymentsQuery r, CancellationToken ct = default)
        {
            var q = NotDeleted(_context.CustomerPayments).AsNoTracking();
            if (r.StartDate.HasValue) q = q.Where(x => x.Date >= r.StartDate);
            if (r.EndDate.HasValue) q = q.Where(x => x.Date <= r.EndDate);
            if (r.CustomerId.HasValue) q = q.Where(x => x.CustomerId == r.CustomerId);
            if (r.SiteId.HasValue) q = q.Where(x => x.SiteId == r.SiteId);
            if (r.Type.HasValue) q = q.Where(x => x.Type == r.Type);

            var summary = await q.GroupBy(_ => 1).Select(g => new CustomerPaymentSummaryDto
            {
                Count = g.Count(),
                TotalAmount = g.Sum(x => x.Amount),
                AdvanceAmount = g.Where(x => x.Type == CustomerPaymentType.Advance).Sum(x => x.Amount)
            }).FirstOrDefaultAsync(ct) ?? new CustomerPaymentSummaryDto();
            var page = await ProjectCustomerPayments(q.OrderByDescending(x => x.Date).ThenByDescending(x => x.CreatedAt)).ToPaginatedAsync(r, ct);
            return new PagedResultWithSummary<CustomerPaymentDto, CustomerPaymentSummaryDto> { Page = page, Summary = summary };
        }
    }

    public class RecordRevisionQueryRepository : IRecordRevisionQueryRepository
    {
        private readonly ApplicationDbContext _context;
        public RecordRevisionQueryRepository(ApplicationDbContext context) => _context = context;

        public async Task<List<RecordRevisionDto>> GetRevisionsAsync(RecordType recordType, Guid recordId, CancellationToken ct = default)
        {
            var users = _context.Users.IgnoreQueryFilters([QueryFilters.SoftDelete]);
            var rows = await _context.RecordRevisions.AsNoTracking()
                .Where(r => r.RecordType == recordType && r.RecordId == recordId)
                .OrderByDescending(r => r.ChangedAt)
                .Select(r => new
                {
                    r.Id, r.ChangedAt, r.Reason, r.Changes,
                    ChangedByName = users.Where(u => u.Id == r.ChangedBy).Select(u => u.FullName).FirstOrDefault()
                }).ToListAsync(ct);

            return rows.Select(r => new RecordRevisionDto
            {
                Id = r.Id, ChangedAt = r.ChangedAt, Reason = r.Reason, Changes = r.Changes, ChangedByName = r.ChangedByName
            }).ToList();
        }
    }

    public class AlertQueryRepository : RecordQueryRepositoryBase, IAlertQueryRepository
    {
        public AlertQueryRepository(ApplicationDbContext context) : base(context) { }

        public Task<PaginatedResponse<AlertDto>> GetAlertsAsync(GetAlertsQuery r, CancellationToken ct = default)
        {
            var q = _context.Alerts.AsNoTracking();
            if (r.Status.HasValue) q = q.Where(x => x.Status == r.Status);
            if (r.Severity.HasValue) q = q.Where(x => x.Severity == r.Severity);
            if (r.RecordType.HasValue) q = q.Where(x => x.RecordType == r.RecordType);
            if (r.RecordId.HasValue) q = q.Where(x => x.RecordId == r.RecordId);
            if (r.StartDate.HasValue)
            {
                var from = r.StartDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-3);
                q = q.Where(x => x.CreatedAt >= from);
            }
            if (r.EndDate.HasValue)
            {
                var to = r.EndDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-3);
                q = q.Where(x => x.CreatedAt < to);
            }

            var users = _context.Users.IgnoreQueryFilters([QueryFilters.SoftDelete]);
            return Project(q.OrderByDescending(x => x.CreatedAt), users).ToPaginatedAsync(r, ct);
        }

        internal IQueryable<AlertDto> Project(IQueryable<Alert> q, IQueryable<User> users) => q.Select(x => new AlertDto
        {
            Id = x.Id,
            Source = x.Source.ToString(),
            Severity = x.Severity.ToString(),
            Title = x.Title,
            Message = x.Message,
            RecordType = x.RecordType.HasValue ? x.RecordType.Value.ToString() : null,
            RecordId = x.RecordId,
            DriverId = x.DriverId,
            DriverName = AllDrivers.Where(d => d.Id == x.DriverId).Select(d => d.FullName).FirstOrDefault(),
            MachineId = x.MachineId,
            MachineName = AllMachines.Where(m => m.Id == x.MachineId).Select(m => m.Name).FirstOrDefault(),
            Status = x.Status.ToString(),
            CreatedAt = x.CreatedAt,
            ResolvedAt = x.ResolvedAt,
            ResolvedByName = users.Where(u => u.Id == x.ResolvedBy).Select(u => u.FullName).FirstOrDefault(),
            ResolutionNote = x.ResolutionNote
        });

        public async Task<List<AlertRuleDto>> GetRulesAsync(CancellationToken ct = default)
        {
            return await NotDeleted(_context.AlertRules).AsNoTracking().OrderBy(x => x.Name).Select(x => new AlertRuleDto
            {
                Id = x.Id,
                Name = x.Name,
                Metric = x.Metric.ToString(),
                Operator = x.Operator.ToString(),
                Threshold = x.Threshold,
                Severity = x.Severity.ToString(),
                MachineType = x.MachineType.HasValue ? x.MachineType.Value.ToString() : null,
                IsActive = x.IsActive,
                OpenAlertCount = OpenAlerts.Count(a => a.AlertRuleId == x.Id)
            }).ToListAsync(ct);
        }

        public Task<bool> HasOpenAlertAsync(Guid ruleId, Guid recordId, CancellationToken ct = default) =>
            OpenAlerts.AnyAsync(a => a.AlertRuleId == ruleId && a.RecordId == recordId, ct);

        public async Task<bool> HasOpenSystemAlertAsync(AlertSource source, Guid? driverId, Guid? machineId, CancellationToken ct = default)
        {
            // Aynı istek/job içinde henüz kaydedilmemiş (Added) uyarıları da hesaba kat.
            var pending = _context.ChangeTracker.Entries<Alert>().Any(e =>
                e.State == EntityState.Added && e.Entity.Source == source
                && (driverId == null || e.Entity.DriverId == driverId)
                && (machineId == null || e.Entity.MachineId == machineId));
            if (pending) return true;

            return await _context.Alerts.IgnoreQueryFilters([QueryFilters.Tenant]).AnyAsync(a =>
                a.Status == AlertStatus.Open && a.Source == source
                && (driverId == null || a.DriverId == driverId)
                && (machineId == null || a.MachineId == machineId), ct);
        }
    }
}
