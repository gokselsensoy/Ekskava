using Application.Abstractions.Messaging;
using Application.Features.Expenses.DTOs;

namespace Application.Features.Expenses.Commands.SubmitExpense
{
    public class SubmitExpenseCommand : ExpenseInput, ICommand<Guid>
    {
        public Guid? DriverId { get; set; }
    }

    public class SubmitExpenseCommandValidator : ExpenseInputValidator<SubmitExpenseCommand> { }
}
