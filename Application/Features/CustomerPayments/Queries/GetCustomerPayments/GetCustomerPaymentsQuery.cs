using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.CustomerPayments.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using Domain.Enums;
using MediatR;

namespace Application.Features.CustomerPayments.Queries.GetCustomerPayments
{
    public class GetCustomerPaymentsQuery : PaginatedRequest, IRequest<PagedResultWithSummary<CustomerPaymentDto, CustomerPaymentSummaryDto>>
    {
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public Guid? CustomerId { get; set; }
        public Guid? SiteId { get; set; }
        public CustomerPaymentType? Type { get; set; }
    }

    public class GetCustomerPaymentsQueryHandler : IRequestHandler<GetCustomerPaymentsQuery, PagedResultWithSummary<CustomerPaymentDto, CustomerPaymentSummaryDto>>
    {
        private readonly ICustomerPaymentQueryRepository _repository;
        private readonly ICurrentUserService _currentUser;

        public GetCustomerPaymentsQueryHandler(ICustomerPaymentQueryRepository repository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public Task<PagedResultWithSummary<CustomerPaymentDto, CustomerPaymentSummaryDto>> Handle(GetCustomerPaymentsQuery request, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            return _repository.GetPaymentsAsync(request, ct);
        }
    }
}
