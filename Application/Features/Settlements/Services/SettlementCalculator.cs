using Application.Features.Reports.DTOs;
using Application.Features.Reports.Services;
using Application.Features.Settlements.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;

namespace Application.Features.Settlements.Services
{
    /// <summary>
    /// Ödenecek tutar = kapatılmamış puantaj ücretleri + kapatılmamış günlerin aylık maaşı + cepten masraflar + primler
    /// - henüz düşülmemiş avans/kesinti/ödemeler. Şirketin ödediği yakıt ve masraflar hesaba girmez.
    /// </summary>
    public static class SettlementCalculator
    {
        public static List<SettlementDueDto> BuildAll(SettlementSource src, DateOnly from, DateOnly to, bool? includePrevious = null, bool includeLater = false)
        {
            var rates = src.Rates.ToLookup(x => x.DriverId);
            var logs = src.Open.WorkLogs.ToLookup(x => x.DriverId);
            var reimbursements = src.Open.Reimbursements.ToLookup(x => x.DriverId);
            var payments = src.Open.Payments.ToLookup(x => x.DriverId);
            var settlements = src.Settlements.ToLookup(x => x.DriverId);
            var companyPaid = src.CompanyPaid.ToDictionary(x => x.DriverId);
            var directPaid = src.DirectPaid.ToDictionary(x => x.DriverId, x => x.Amount);

            return src.Drivers.Select(d => Build(d, rates[d.Id].ToList(), logs[d.Id].ToList(), reimbursements[d.Id].ToList(), payments[d.Id].ToList(),
                settlements[d.Id].ToList(), companyPaid.GetValueOrDefault(d.Id), directPaid.GetValueOrDefault(d.Id), from, to, includePrevious, includeLater)).ToList();
        }

        private static SettlementDueDto Build(DriverInfoRow driver, List<DriverRateRow> rates, List<SettlementWorkLine> logs,
            List<SettlementReimbursementLine> reimbursements, List<SettlementPaymentLine> payments, List<SettlementDto> settlements,
            CompanyPaidRow? companyPaid, decimal directPaid, DateOnly from, DateOnly to, bool? includePrevious, bool includeLater)
        {
            // Maaşı daha önce ödenmiş günler tekrar tahakkuk etmez.
            var paidRanges = settlements.Where(s => s.SalaryAmount > 0).Select(s => (s.PeriodFrom, s.PeriodTo)).ToList();
            var firstRate = rates.Count == 0 ? from : rates.Min(r => r.EffectiveFrom);
            var previousSalary = UnpaidSalary(rates, paidRanges, firstRate, from.AddDays(-1), out var firstSalaryDay);
            var periodSalary = UnpaidSalary(rates, paidRanges, from, to, out _);

            var previousLogs = logs.Where(x => x.Date < from).ToList();
            var previousReimbursements = reimbursements.Where(x => x.Date < from).ToList();
            var previousPayments = payments.Where(x => x.Date < from).ToList();
            var hasPreviousEarnings = previousLogs.Count > 0 || previousReimbursements.Count > 0 || previousSalary > 0;

            // Önceki dönemden sadece avans kaldıysa kendiliğinden düşülür; ödenmemiş çalışma varsa patron karar verir.
            var withPrevious = includePrevious ?? (!hasPreviousEarnings && previousPayments.Count > 0);

            var start = from;
            if (withPrevious && hasPreviousEarnings)
                start = previousLogs.Select(x => x.Date).Concat(previousReimbursements.Select(x => x.Date))
                    .Concat(firstSalaryDay.HasValue ? [firstSalaryDay.Value] : Array.Empty<DateOnly>()).Min();

            bool InScope(DateOnly d) => d <= to && (d >= from || withPrevious);
            var items = new SettlementItems
            {
                WorkLogs = logs.Where(x => InScope(x.Date)).OrderBy(x => x.Date).ToList(),
                Reimbursements = reimbursements.Where(x => InScope(x.Date)).OrderBy(x => x.Date).ToList(),
                Payments = payments.Where(x => InScope(x.Date) || (includeLater && x.Date > to)).OrderBy(x => x.Date).ToList()
            };
            var salary = periodSalary + (withPrevious ? previousSalary : 0);
            var overlapping = settlements.Where(s => s.PeriodFrom <= to && s.PeriodTo >= from).ToList();

            var dto = new SettlementDueDto
            {
                DriverId = driver.Id,
                DriverName = driver.FullName,
                EmploymentType = driver.EmploymentType.ToString(),
                PeriodFrom = start,
                PeriodTo = to,
                WorkLogCount = items.WorkLogs.Count,
                WorkDays = items.WorkLogs.Select(x => x.Date).Distinct().Count(),
                WorkHours = items.WorkLogs.Sum(x => x.Hours),
                WorkAmount = items.WorkLogs.Sum(x => x.Amount),
                SalaryAmount = salary,
                ReimbursementAmount = items.Reimbursements.Sum(x => x.Amount),
                BonusAmount = items.Payments.Where(x => x.Type == DriverPaymentType.Bonus).Sum(x => x.Amount),
                DeductedAmount = Deductions(items.Payments),
                PendingCount = items.WorkLogs.Count(x => x.IsPending) + items.Reimbursements.Count(x => x.IsPending),
                MissingRateCount = items.WorkLogs.Count(x => x.PayType == nameof(PayType.Undefined)),
                HasPrevious = hasPreviousEarnings || previousPayments.Count > 0,
                PreviousNet = previousLogs.Sum(x => x.Amount) + previousReimbursements.Sum(x => x.Amount) + previousSalary + Signed(previousPayments),
                IncludesPrevious = withPrevious,
                LaterDeductions = -Signed(payments.Where(x => x.Date > to).ToList()),
                IncludesLater = includeLater,
                CompanyPaidCount = companyPaid?.Count ?? 0,
                CompanyPaidAmount = companyPaid?.Amount ?? 0,
                AlreadyPaidAmount = overlapping.Sum(s => s.PaidAmount),
                LastPaidDate = overlapping.Count == 0 ? null : overlapping.Max(s => s.PaidDate),
                DirectPaidAmount = directPaid,
                Items = items
            };
            dto.NetAmount = ToTotals(dto).Net;
            dto.HasOpenItems = items.WorkLogs.Count > 0 || items.Reimbursements.Count > 0 || items.Payments.Count > 0 || salary > 0;
            return dto;
        }

        public static SettlementTotals ToTotals(SettlementDueDto d) =>
            new(d.WorkLogCount, d.WorkDays, d.WorkHours, d.WorkAmount, d.SalaryAmount, d.ReimbursementAmount, d.BonusAmount, d.DeductedAmount);

        private static decimal Deductions(List<SettlementPaymentLine> p) => p.Where(x => x.Type != DriverPaymentType.Bonus).Sum(x => x.Amount);
        private static decimal Signed(List<SettlementPaymentLine> p) => p.Sum(x => x.Type == DriverPaymentType.Bonus ? x.Amount : -x.Amount);

        /// <summary>Aralıkta maaşı ödenmemiş günleri bulur, bitişik parçalar hâlinde tahakkuk ettirir.</summary>
        private static decimal UnpaidSalary(List<DriverRateRow> rates, List<(DateOnly From, DateOnly To)> paid, DateOnly from, DateOnly to, out DateOnly? firstDay)
        {
            firstDay = null;
            if (rates.All(r => r.PayType != PayType.Monthly)) return 0;
            decimal total = 0;
            DateOnly? segment = null;
            for (var d = from; d <= to.AddDays(1); d = d.AddDays(1))
            {
                var open = d <= to && !paid.Any(p => d >= p.From && d <= p.To);
                if (open) { segment ??= d; continue; }
                if (segment is not { } s) continue;
                total += DriverBalanceCalculator.SalaryAccrual(rates, s, d.AddDays(-1));
                segment = null;
            }
            if (total > 0)
                for (var d = from; d <= to && firstDay is null; d = d.AddDays(1))
                    if (!paid.Any(p => d >= p.From && d <= p.To) && DriverBalanceCalculator.SalaryAccrual(rates, d, d) > 0) firstDay = d;
            return WorkPayCalculator.Round(total);
        }
    }
}
