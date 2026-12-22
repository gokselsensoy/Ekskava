using Domain.Enums;
using Domain.ValueObjects;
using FluentValidation;

namespace Application.Features.Expenses.DTOs
{
    public abstract class ExpenseInput
    {
        public DateOnly Date { get; set; }
        public ExpenseCategory Category { get; set; }
        public decimal Amount { get; set; }
        public Guid? MachineId { get; set; }
        public Guid? SiteId { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
        public string? Description { get; set; }

        public ExpenseDetails ToDetails() => new(Date, Category, Amount, MachineId, SiteId, PaymentMethod, Description);
    }

    public class ExpenseInputValidator<T> : AbstractValidator<T> where T : ExpenseInput
    {
        public ExpenseInputValidator()
        {
            RuleFor(x => x.Date).NotEmpty();
            RuleFor(x => x.Category).IsInEnum();
            RuleFor(x => x.PaymentMethod).IsInEnum();
            RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Tutar 0'dan büyük olmalıdır.");
            RuleFor(x => x.Description).MaximumLength(1000);
        }
    }

    public class ExpenseDto
    {
        public Guid Id { get; set; }
        public Guid? DriverId { get; set; }
        public string? DriverName { get; set; }
        public DateOnly Date { get; set; }
        public string Category { get; set; } = default!;
        public decimal Amount { get; set; }
        public decimal ReportedAmount { get; set; }
        public Guid? MachineId { get; set; }
        public string? MachineName { get; set; }
        public Guid? SiteId { get; set; }
        public string? SiteName { get; set; }
        public string PaymentMethod { get; set; } = default!;
        public string? Description { get; set; }
        public string Status { get; set; } = default!;
        public bool IsCorrected { get; set; }
        /// <summary>Cepten ödendiyse operatöre iade edildi mi? Şirketin ödediği kayıtlarda null.</summary>
        public bool? IsPaid { get; set; }
        public int OpenAlertCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ExpenseSummaryDto
    {
        public int Count { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidByDriverAmount { get; set; }
        public int PendingCount { get; set; }
    }
}
