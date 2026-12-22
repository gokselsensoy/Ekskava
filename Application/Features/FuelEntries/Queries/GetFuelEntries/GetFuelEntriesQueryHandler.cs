using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.FuelEntries.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.FuelEntries.Queries.GetFuelEntries
{
    public class GetFuelEntriesQueryHandler : IRequestHandler<GetFuelEntriesQuery, PagedResultWithSummary<FuelEntryDto, FuelSummaryDto>>
    {
        private readonly IFuelEntryQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetFuelEntriesQueryHandler(IFuelEntryQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<PagedResultWithSummary<FuelEntryDto, FuelSummaryDto>> Handle(GetFuelEntriesQuery request, CancellationToken cancellationToken)
        {
            request.DriverId = _currentUser.ScopeDriverFilter(request.DriverId);
            return _queryRepository.GetFuelEntriesAsync(request, cancellationToken);
        }
    }
}
