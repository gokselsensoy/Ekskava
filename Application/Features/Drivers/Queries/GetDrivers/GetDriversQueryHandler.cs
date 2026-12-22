using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Drivers.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Drivers.Queries.GetDrivers
{
    public class GetDriversQueryHandler : IRequestHandler<GetDriversQuery, PaginatedResponse<DriverListItemDto>>
    {
        private readonly IDriverQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetDriversQueryHandler(IDriverQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<PaginatedResponse<DriverListItemDto>> Handle(GetDriversQuery request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            return _queryRepository.GetDriversAsync(request, cancellationToken);
        }
    }
}
