using Domain.Enums;

namespace Domain.ValueObjects
{
    public record ExpenseDetails(
        DateOnly Date,
        ExpenseCategory Category,
        decimal Amount,
        Guid? MachineId,
        Guid? SiteId,
        PaymentMethod PaymentMethod,
        string? Description);
}
