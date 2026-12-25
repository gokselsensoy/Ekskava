using Domain.Enums;
using FluentValidation;

namespace Application.Features.DriverPayments.DTOs
{
    public abstract class DriverPaymentInput
    {
        public Guid DriverId { get; set; }
        public DateOnly Date { get; set; }
        public DriverPaymentType Type { get; set; } = DriverPaymentType.Advance;
        public decimal Amount { get; set; }
        public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
        public string? Description { get; set; }
        /// <summary>Ödemenin sayılacağı puantajlar. Boş liste: hiçbiri. Güncellemede null: mevcut bağlantılar korunur.</summary>
        public List<PaymentAllocationInput>? Allocations { get; set; }
    }

    public class PaymentAllocationInput
    {
        public Guid WorkLogId { get; set; }
        public decimal Amount { get; set; }
    }

    public class DriverPaymentInputValidator<T> : AbstractValidator<T> where T : DriverPaymentInput
    {
        public DriverPaymentInputValidator()
        {
            RuleFor(x => x.DriverId).NotEmpty().WithMessage("Operatör seçilmelidir.");
            RuleFor(x => x.Type).IsInEnum();
            RuleFor(x => x.Method).IsInEnum();
            RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Tutar 0'dan büyük olmalıdır.");
            RuleForEach(x => x.Allocations).Must(a => a.Amount > 0).WithMessage("Puantaja ayrılan tutar 0'dan büyük olmalıdır.");
        }
    }

    public class DriverPaymentDto
    {
        public Guid Id { get; set; }
        public Guid DriverId { get; set; }
        public string DriverName { get; set; } = default!;
        public DateOnly Date { get; set; }
        public string Type { get; set; } = default!;
        public decimal Amount { get; set; }
        public string Method { get; set; } = default!;
        public string? Description { get; set; }
        public Guid? SettlementId { get; set; }
        public bool IsSettlementEntry { get; set; }
        /// <summary>Bu ödemeyle ödenen puantajlar.</summary>
        public List<PaymentAllocationDto> Allocations { get; set; } = new();
        /// <summary>Puantaja bağlanmamış kısım (sonraki hesap kapatmadan düşülür).</summary>
        public decimal UnallocatedAmount => Amount - Allocations.Sum(a => a.Amount);
    }

    public class PaymentAllocationDto
    {
        public Guid WorkLogId { get; set; }
        public DateOnly Date { get; set; }
        public string? MachineName { get; set; }
        public string? SiteName { get; set; }
        public decimal Amount { get; set; }
    }

    /// <summary>Ödemesi tamamlanmamış puantaj (ödeme formundaki seçim listesi).</summary>
    public class PayableWorkLogDto
    {
        public Guid Id { get; set; }
        public DateOnly Date { get; set; }
        public string? MachineName { get; set; }
        public string? SiteName { get; set; }
        public decimal Hours { get; set; }
        public int? TripCount { get; set; }
        public decimal Cost { get; set; }
        /// <summary>Doluysa ücret elle girilmiştir (özel tutar); tarifeye göre çıkan ücret.</summary>
        public decimal? NormalCost { get; set; }
        /// <summary>Bu ödeme dışında ödenen.</summary>
        public decimal PaidAmount { get; set; }
        public decimal Remaining => Cost - PaidAmount;
    }

    public class DriverPaymentSummaryDto
    {
        public int Count { get; set; }
        public decimal TotalAdvance { get; set; }
        public decimal TotalSalary { get; set; }
        public decimal TotalBonus { get; set; }
        public decimal TotalDeduction { get; set; }
        public decimal TotalReimbursement { get; set; }
    }
}
