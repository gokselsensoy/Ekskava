using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>Hesap kapatmaya giren kalemlerin toplamları (ödeme anındaki hâliyle saklanır).</summary>
    public record SettlementTotals(int WorkLogCount, int WorkDays, decimal WorkHours, decimal WorkAmount, decimal SalaryAmount,
        decimal ReimbursementAmount, decimal BonusAmount, decimal DeductedAmount)
    {
        public decimal Net => WorkAmount + SalaryAmount + ReimbursementAmount + BonusAmount - DeductedAmount;
    }

    /// <summary>
    /// Hesap kapatma: bir operatörün seçilen dönemdeki puantaj, maaş ve cepten masraflarının ödenip kapatılması.
    /// Kapanan her kayıt bu ödemeye bağlanır; böylece aynı kayıt iki kez ödenmez.
    /// </summary>
    public class DriverSettlement : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public Guid DriverId { get; private set; }
        public DateOnly PeriodFrom { get; private set; }
        public DateOnly PeriodTo { get; private set; }
        public DateOnly PaidDate { get; private set; }
        public PaymentMethod Method { get; private set; }

        public int WorkLogCount { get; private set; }
        public int WorkDays { get; private set; }
        public decimal WorkHours { get; private set; }
        public decimal WorkAmount { get; private set; }
        public decimal SalaryAmount { get; private set; }
        /// <summary>Operatörün cebinden ödediği yakıt ve masraflar.</summary>
        public decimal ReimbursementAmount { get; private set; }
        public decimal BonusAmount { get; private set; }
        /// <summary>Düşülen avans, kesinti ve önceden yapılmış ödemeler.</summary>
        public decimal DeductedAmount { get; private set; }

        /// <summary>Kaydı olmayan bir sebeple verilen fazladan tutar.</summary>
        public decimal ExtraAmount { get; private set; }
        public string? ExtraReason { get; private set; }
        /// <summary>Operatörün eline geçen tutar.</summary>
        public decimal PaidAmount { get; private set; }
        public string? Note { get; private set; }

        private DriverSettlement() { }

        public static DriverSettlement Create(Guid companyId, Guid driverId, DateOnly from, DateOnly to, DateOnly paidDate,
            PaymentMethod method, SettlementTotals totals, decimal extraAmount, string? extraReason, string? note)
        {
            if (driverId == Guid.Empty) throw new BusinessRuleException("Operatör seçilmelidir.");
            if (to < from) throw new BusinessRuleException("Bitiş tarihi başlangıçtan önce olamaz.");
            if (paidDate > DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))) throw new BusinessRuleException("Ödeme tarihi ileri bir gün olamaz.");
            if (method == PaymentMethod.PaidByDriver) throw new BusinessRuleException("Ödeme yöntemi geçersiz.");
            if (extraAmount < 0) throw new BusinessRuleException("Ek ödeme negatif olamaz.");
            if (extraAmount > 0 && string.IsNullOrWhiteSpace(extraReason)) throw new BusinessRuleException("Ek ödemenin sebebini yazın.");

            var extra = Math.Round(extraAmount, 2);
            var paid = Math.Round(totals.Net + extra, 2);
            if (paid < 0)
                throw new BusinessRuleException($"Verilen avanslar hakedişten {-paid:0.00} TL fazla; bu dönemde ödenecek tutar yok. Dönemi genişletip sonraki puantajlarla birlikte kapatabilirsiniz.");

            return new DriverSettlement
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                DriverId = driverId,
                PeriodFrom = from,
                PeriodTo = to,
                PaidDate = paidDate,
                Method = method,
                WorkLogCount = totals.WorkLogCount,
                WorkDays = totals.WorkDays,
                WorkHours = totals.WorkHours,
                WorkAmount = totals.WorkAmount,
                SalaryAmount = totals.SalaryAmount,
                ReimbursementAmount = totals.ReimbursementAmount,
                BonusAmount = totals.BonusAmount,
                DeductedAmount = totals.DeductedAmount,
                ExtraAmount = extra,
                ExtraReason = extra > 0 ? extraReason!.Trim() : null,
                PaidAmount = paid,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
            };
        }

        /// <summary>
        /// Bakiye (ekstre) hesabının tutması için ödeme hareketleri: ek ödeme alacağa prim olarak yazılır,
        /// ele geçen para masraf iadesi + hakediş ödemesi olarak düşülür.
        /// </summary>
        public IEnumerable<DriverPayment> CreateLedgerEntries()
        {
            var period = $"{PeriodFrom:dd.MM.yyyy} - {PeriodTo:dd.MM.yyyy}";
            var reimbursement = Math.Min(ReimbursementAmount, PaidAmount);
            var salary = PaidAmount - reimbursement;
            if (ExtraAmount > 0) yield return DriverPayment.CreateForSettlement(this, DriverPaymentType.Bonus, ExtraAmount, $"Ek ödeme: {ExtraReason}");
            if (reimbursement > 0) yield return DriverPayment.CreateForSettlement(this, DriverPaymentType.Reimbursement, reimbursement, $"Cepten masraf iadesi ({period})");
            if (salary > 0) yield return DriverPayment.CreateForSettlement(this, DriverPaymentType.Salary, salary, $"Hesap kapatma ({period})");
        }
    }
}
