using Application.Features.Reports.DTOs;
using Domain.Enums;
using Domain.Services;

namespace Application.Features.Reports.Services
{
    /// <summary>
    /// Operatör bakiyesi: (puantaj kazancı + maaş tahakkuku + cepten masraf + prim) - (avans + maaş ödemesi + masraf iadesi + kesinti).
    /// Pozitif bakiye = şirket operatöre borçlu.
    /// </summary>
    public static class DriverBalanceCalculator
    {
        public static DriverBalanceDto Build(DriverInfoRow driver, DriverMoneyRow? period, DriverMoneyRow? before,
            IReadOnlyList<DriverRateRow> rates, DateOnly from, DateOnly to)
        {
            period ??= new DriverMoneyRow { DriverId = driver.Id };
            before ??= new DriverMoneyRow { DriverId = driver.Id };

            var salaryBefore = rates.Count == 0 ? 0 : SalaryAccrual(rates, rates.Min(r => r.EffectiveFrom), from.AddDays(-1));
            var salaryPeriod = SalaryAccrual(rates, from, to);

            var opening = Earned(before, salaryBefore) - Paid(before);
            var dto = new DriverBalanceDto
            {
                DriverId = driver.Id,
                DriverName = driver.FullName,
                EmploymentType = driver.EmploymentType.ToString(),
                DaysWorked = period.DaysWorked,
                Hours = period.Hours,
                OvertimeHours = period.OvertimeHours,
                Trips = period.Trips,
                WorkEarnings = period.WorkEarnings,
                SalaryAccrual = salaryPeriod,
                Reimbursable = period.Reimbursable,
                Bonus = period.Bonus,
                TotalEarned = Earned(period, salaryPeriod),
                Advance = period.Advance,
                SalaryPaid = period.SalaryPaid,
                ReimbursementPaid = period.ReimbursementPaid,
                Deduction = period.Deduction,
                TotalPaid = Paid(period),
                OpeningBalance = WorkPayCalculator.Round(opening),
                PendingRecords = period.PendingRecords
            };
            dto.ClosingBalance = WorkPayCalculator.Round(dto.OpeningBalance + dto.TotalEarned - dto.TotalPaid);
            return dto;
        }

        private static decimal Earned(DriverMoneyRow r, decimal salary) =>
            WorkPayCalculator.Round(r.WorkEarnings + salary + r.Reimbursable + r.Bonus);

        private static decimal Paid(DriverMoneyRow r) =>
            WorkPayCalculator.Round(r.Advance + r.SalaryPaid + r.ReimbursementPaid + r.Deduction);

        /// <summary>Aylık maaşı gün gün tahakkuk ettirir (o gün geçerli ücret aylık ise maaş / ayın gün sayısı).</summary>
        public static decimal SalaryAccrual(IReadOnlyList<DriverRateRow> rates, DateOnly from, DateOnly to)
        {
            if (to < from || rates.Count == 0) return 0;
            var ordered = rates.OrderBy(r => r.EffectiveFrom).ToList();
            decimal total = 0;
            for (var d = from; d <= to; d = d.AddDays(1))
            {
                DriverRateRow? current = null;
                foreach (var r in ordered)
                {
                    if (r.EffectiveFrom <= d) current = r; else break;
                }
                if (current?.PayType == PayType.Monthly)
                    total += current.Amount / DateTime.DaysInMonth(d.Year, d.Month);
            }
            return WorkPayCalculator.Round(total);
        }

        public static DriverBalanceDto Sum(IEnumerable<DriverBalanceDto> rows)
        {
            var list = rows.ToList();
            return new DriverBalanceDto
            {
                DriverName = "Toplam",
                EmploymentType = "",
                DaysWorked = list.Sum(x => x.DaysWorked),
                Hours = list.Sum(x => x.Hours),
                OvertimeHours = list.Sum(x => x.OvertimeHours),
                Trips = list.Sum(x => x.Trips),
                WorkEarnings = list.Sum(x => x.WorkEarnings),
                SalaryAccrual = list.Sum(x => x.SalaryAccrual),
                Reimbursable = list.Sum(x => x.Reimbursable),
                Bonus = list.Sum(x => x.Bonus),
                TotalEarned = list.Sum(x => x.TotalEarned),
                Advance = list.Sum(x => x.Advance),
                SalaryPaid = list.Sum(x => x.SalaryPaid),
                ReimbursementPaid = list.Sum(x => x.ReimbursementPaid),
                Deduction = list.Sum(x => x.Deduction),
                TotalPaid = list.Sum(x => x.TotalPaid),
                OpeningBalance = list.Sum(x => x.OpeningBalance),
                ClosingBalance = list.Sum(x => x.ClosingBalance),
                PendingRecords = list.Sum(x => x.PendingRecords)
            };
        }
    }
}
