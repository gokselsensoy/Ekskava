using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Sites.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Sites.Queries.GetSites
{
    public class GetSitesQueryHandler : IRequestHandler<GetSitesQuery, PaginatedResponse<SiteDto>>
    {
        private readonly ISiteQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetSitesQueryHandler(ISiteQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<PaginatedResponse<SiteDto>> Handle(GetSitesQuery request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            return _queryRepository.GetSitesAsync(request, cancellationToken);
        }
    }
}
