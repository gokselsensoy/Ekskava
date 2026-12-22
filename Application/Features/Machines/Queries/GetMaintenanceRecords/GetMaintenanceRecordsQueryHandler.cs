using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Machines.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Machines.Queries.GetMaintenanceRecords
{
    public class GetMaintenanceRecordsQueryHandler : IRequestHandler<GetMaintenanceRecordsQuery, PaginatedResponse<MaintenanceRecordDto>>
    {
        private readonly IMachineQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetMaintenanceRecordsQueryHandler(IMachineQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<PaginatedResponse<MaintenanceRecordDto>> Handle(GetMaintenanceRecordsQuery request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            return _queryRepository.GetMaintenanceRecordsAsync(request, cancellationToken);
        }
    }
}
