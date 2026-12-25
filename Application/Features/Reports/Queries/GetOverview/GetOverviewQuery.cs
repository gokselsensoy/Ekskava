using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Reports.DTOs;
using Application.Features.Reports.Queries.GetCustomerBalances;
using Application.Features.Reports.Queries.GetMachineReport;
using Application.Features.Reports.Queries.GetPayrollSummary;
using Application.Shared.Security;
using Domain.Enums;
using MediatR;

namespace Application.Features.Reports.Queries.GetOverview
{
    /// <summary>Şirket geneli ciro, gider, kâr, kasa ve alacak/borç özeti.</summary>
    public class GetOverviewQuery : DateRangeQuery, IRequest<OverviewDto> { }

    public class GetOverviewQueryValidator : DateRangeQueryValidator<GetOverviewQuery> { }

    public class GetOverviewQueryHandler : IRequestHandler<GetOverviewQuery, OverviewDto>
    {
        private readonly IReportQueryRepository _repository;
        private readonly ISender _sender;
        private readonly ICurrentUserService _currentUser;

        public GetOverviewQueryHandler(IReportQueryRepository repository, ISender sender, ICurrentUserService currentUser)
        {
            _repository = repository;
            _sender = sender;
            _currentUser = currentUser;
        }

        public async Task<OverviewDto> Handle(GetOverviewQuery r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var work = await _repository.GetWorkLinesAsync(new WorkLineFilter { From = r.From, To = r.To }, ct);
            var fuel = await _repository.GetFuelLinesAsync(r.From, r.To, null, ct);
            var expenses = await _repository.GetExpenseLinesAsync(r.From, r.To, ct);
            var maintenance = await _repository.GetMaintenanceLinesAsync(r.From, r.To, null, ct);
            var machines = await _sender.Send(new GetMachineReportQuery { From = r.From, To = r.To }, ct);
            var payroll = (await _sender.Send(new GetPayrollSummaryQuery { From = r.From, To = r.To, IncludeInactive = true }, ct)).Total;
            var customers = await _sender.Send(new GetCustomerBalancesQuery { From = r.From, To = r.To }, ct);

            decimal Billed(BillingUnit unit) => work.Where(x => x.BillingUnit == unit.ToString()).Sum(x => x.BillingAmount);
            const string byDriver = nameof(PaymentMethod.PaidByDriver);
            static List<AmountByKeyDto> Group<T>(IEnumerable<T> rows, Func<T, string> key, Func<T, decimal> amount) =>
                rows.GroupBy(key).Select(g => new AmountByKeyDto { Key = g.Key, Count = g.Count(), Amount = g.Sum(amount) }).OrderByDescending(x => x.Amount).ToList();

            var dto = new OverviewDto
            {
                From = r.From,
                To = r.To,
                Billing = work.Sum(x => x.BillingAmount),
                HourlyBilling = Billed(BillingUnit.Hour),
                TripBilling = Billed(BillingUnit.Trip),
                VolumeBilling = Billed(BillingUnit.CubicMeter),
                WeightBilling = Billed(BillingUnit.Kilogram),
                WorkLogCount = work.Count,
                Hours = work.Sum(x => x.Hours),
                DriverWork = payroll.WorkEarnings,
                DriverSalary = payroll.SalaryAccrual,
                DriverBonus = payroll.Bonus,
                DriverDeduction = payroll.Deduction,
                // Operatörün cebinden ödediği yakıt/masraf burada değil, yakıt ve masraf kalemlerinin içinde sayılır.
                DriverCost = payroll.WorkEarnings + payroll.SalaryAccrual + payroll.Bonus - payroll.Deduction,
                FuelLiters = fuel.Sum(x => x.Liters),
                FuelAmount = fuel.Sum(x => x.Amount),
                FuelByMethod = Group(fuel, x => x.PaymentMethod, x => x.Amount),
                ExpenseAmount = expenses.Sum(x => x.Amount),
                ExpensesByCategory = Group(expenses, x => x.Category, x => x.Amount),
                ExpensesByMethod = Group(expenses, x => x.PaymentMethod, x => x.Amount),
                MaintenanceCost = maintenance.Sum(x => x.Cost),
                RentalCost = machines.Machines.Sum(x => x.RentalCost),
                CustomerAdvance = customers.Total.AdvanceReceived,
                CustomerReceived = customers.Total.AdvanceReceived + customers.Total.PaymentReceived,
                DriverPaid = payroll.Advance + payroll.SalaryPaid + payroll.ReimbursementPaid,
                CompanyPaidFuel = fuel.Where(x => x.PaymentMethod != byDriver).Sum(x => x.Amount),
                CompanyPaidExpense = expenses.Where(x => x.PaymentMethod != byDriver).Sum(x => x.Amount),
                CustomerReceivable = customers.Receivable,
                CustomerPrepaid = customers.Prepaid,
                DriverOwed = payroll.ClosingBalance,
                UnpricedWorkLogs = work.Count(x => x.BillingAmount == 0 && x.NormalBillingAmount is null),
                WorkLogsWithoutCustomer = work.Count(x => x.CustomerId is null),
                PendingWorkLogs = work.Count(x => x.Status == nameof(RecordStatus.Pending)),
                Customers = customers.Customers
            };
            dto.TotalCost = dto.DriverCost + dto.FuelAmount + dto.ExpenseAmount + dto.MaintenanceCost + dto.RentalCost;
            dto.NetProfit = dto.Billing - dto.TotalCost;
            dto.CashOut = dto.DriverPaid + dto.CompanyPaidFuel + dto.CompanyPaidExpense + dto.MaintenanceCost;
            dto.NetCash = dto.CustomerReceived - dto.CashOut;
            return dto;
        }
    }
}
