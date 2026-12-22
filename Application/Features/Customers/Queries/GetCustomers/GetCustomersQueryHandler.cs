using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Customers.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Customers.Queries.GetCustomers
{
    public class GetCustomersQueryHandler : IRequestHandler<GetCustomersQuery, PaginatedResponse<CustomerDto>>
    {
        private readonly ISiteQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetCustomersQueryHandler(ISiteQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<PaginatedResponse<CustomerDto>> Handle(GetCustomersQuery request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            return _queryRepository.GetCustomersAsync(request, cancellationToken);
        }
    }
}
