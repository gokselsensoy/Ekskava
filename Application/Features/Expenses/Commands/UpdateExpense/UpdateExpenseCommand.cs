using Application.Abstractions.Messaging;
using Application.Features.Expenses.DTOs;

namespace Application.Features.Expenses.Commands.UpdateExpense
{
    public class UpdateExpenseCommand : ExpenseInput, ICommand
    {
        public Guid Id { get; set; }
    }

    public class UpdateExpenseCommandValidator : ExpenseInputValidator<UpdateExpenseCommand> { }
}
