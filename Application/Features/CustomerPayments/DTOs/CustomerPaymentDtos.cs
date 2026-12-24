using Domain.Enums;
using FluentValidation;

namespace Application.Features.CustomerPayments.DTOs
{
    public abstract class CustomerPaymentInput
    {
        public Guid CustomerId { get; set; }
        /// <summary>Boşsa müşterinin tüm işlerine sayılır.</summary>
        public Guid? SiteId { get; set; }
        public DateOnly Date { get; set; }
        /// <summary>Payment: yapılan işin ödemesi; Advance: peşinat.</summary>
        public CustomerPaymentType Type { get; set; } = CustomerPaymentType.Payment;
        public decimal Amount { get; set; }
        public PaymentMethod Method { get; set; } = PaymentMethod.BankTransfer;
        public string? Description { get; set; }
    }

    public class CustomerPaymentInputValidator<T> : AbstractValidator<T> where T : CustomerPaymentInput
    {
        public CustomerPaymentInputValidator()
        {
            RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Müşteri seçilmelidir.");
            RuleFor(x => x.Date).NotEmpty().WithMessage("Tarih gereklidir.");
            RuleFor(x => x.Type).IsInEnum();
            RuleFor(x => x.Method).IsInEnum();
            RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Tutar 0'dan büyük olmalıdır.");
            RuleFor(x => x.Description).MaximumLength(500);
        }
    }

    public class CustomerPaymentDto
    {
        public Guid Id { get; set; }
        public Guid CustomerId { get; set; }
        public string CustomerName { get; set; } = default!;
        public Guid? SiteId { get; set; }
        public string? SiteName { get; set; }
        public DateOnly Date { get; set; }
        public string Type { get; set; } = default!;
        public decimal Amount { get; set; }
        public string Method { get; set; } = default!;
        public string? Description { get; set; }
    }

    public class CustomerPaymentSummaryDto
    {
        public int Count { get; set; }
        public decimal TotalAmount { get; set; }
        /// <summary>TotalAmount içindeki peşinatlar.</summary>
        public decimal AdvanceAmount { get; set; }
    }
}
