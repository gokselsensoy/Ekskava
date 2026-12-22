using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Dashboard.DTOs;
using Application.Shared.Security;
using Application.Shared.Time;
using MediatR;

namespace Application.Features.Dashboard.Queries.GetDashboard
{
    public class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
    {
        private readonly IDashboardQueryRepository _repository;
        private readonly ICurrentUserService _currentUser;

        public GetDashboardQueryHandler(IDashboardQueryRepository repository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            return _repository.GetDashboardAsync(AppClock.Today, cancellationToken);
        }
    }
}
