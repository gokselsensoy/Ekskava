using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Machines.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Machines.Queries.GetMachines
{
    public class GetMachinesQueryHandler : IRequestHandler<GetMachinesQuery, PaginatedResponse<MachineDto>>
    {
        private readonly IMachineQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetMachinesQueryHandler(IMachineQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<PaginatedResponse<MachineDto>> Handle(GetMachinesQuery request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            return _queryRepository.GetMachinesAsync(request, cancellationToken);
        }
    }
}
