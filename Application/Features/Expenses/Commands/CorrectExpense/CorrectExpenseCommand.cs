using Application.Abstractions.Messaging;
using Application.Features.Expenses.DTOs;
using FluentValidation;

namespace Application.Features.Expenses.Commands.CorrectExpense
{
    public class CorrectExpenseCommand : ExpenseInput, ICommand
    {
        public Guid Id { get; set; }
        public Guid? DriverId { get; set; }
        public string Reason { get; set; } = default!;
        public bool Approve { get; set; }
    }

    public class CorrectExpenseCommandValidator : ExpenseInputValidator<CorrectExpenseCommand>
    {
        public CorrectExpenseCommandValidator()
        {
            RuleFor(x => x.Reason).NotEmpty().MaximumLength(500).WithMessage("Düzeltme gerekçesi yazılmalıdır.");
        }
    }
}
