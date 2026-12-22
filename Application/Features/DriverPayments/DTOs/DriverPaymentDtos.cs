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
    }

    public class DriverPaymentInputValidator<T> : AbstractValidator<T> where T : DriverPaymentInput
    {
        public DriverPaymentInputValidator()
        {
            RuleFor(x => x.DriverId).NotEmpty().WithMessage("Operatör seçilmelidir.");
            RuleFor(x => x.Type).IsInEnum();
            RuleFor(x => x.Method).IsInEnum();
            RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Tutar 0'dan büyük olmalıdır.");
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
