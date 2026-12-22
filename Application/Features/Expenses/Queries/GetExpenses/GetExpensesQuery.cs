using Application.Features.Expenses.DTOs;
using Application.Shared.Pagination;
using Domain.Enums;
using MediatR;

namespace Application.Features.Expenses.Queries.GetExpenses
{
    public class GetExpensesQuery : PaginatedRequest, IRequest<PagedResultWithSummary<ExpenseDto, ExpenseSummaryDto>>
    {
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public Guid? DriverId { get; set; }
        public Guid? MachineId { get; set; }
        public Guid? SiteId { get; set; }
        public ExpenseCategory? Category { get; set; }
        public RecordStatus? Status { get; set; }
        /// <summary>true: operatöre ödenmiş; false: operatöre ödenecek.</summary>
        public bool? Paid { get; set; }
        public Guid? Id { get; set; }
    }
}
