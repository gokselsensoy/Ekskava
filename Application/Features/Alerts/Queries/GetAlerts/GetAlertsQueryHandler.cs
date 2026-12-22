using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Alerts.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Alerts.Queries.GetAlerts
{
    public class GetAlertsQueryHandler : IRequestHandler<GetAlertsQuery, PaginatedResponse<AlertDto>>
    {
        private readonly IAlertQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetAlertsQueryHandler(IAlertQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<PaginatedResponse<AlertDto>> Handle(GetAlertsQuery request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            return _queryRepository.GetAlertsAsync(request, cancellationToken);
        }
    }
}
