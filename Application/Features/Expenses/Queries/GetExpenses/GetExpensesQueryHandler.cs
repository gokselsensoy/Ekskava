using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Expenses.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Expenses.Queries.GetExpenses
{
    public class GetExpensesQueryHandler : IRequestHandler<GetExpensesQuery, PagedResultWithSummary<ExpenseDto, ExpenseSummaryDto>>
    {
        private readonly IExpenseQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetExpensesQueryHandler(IExpenseQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<PagedResultWithSummary<ExpenseDto, ExpenseSummaryDto>> Handle(GetExpensesQuery request, CancellationToken cancellationToken)
        {
            request.DriverId = _currentUser.ScopeDriverFilter(request.DriverId);
            return _queryRepository.GetExpensesAsync(request, cancellationToken);
        }
    }
}
