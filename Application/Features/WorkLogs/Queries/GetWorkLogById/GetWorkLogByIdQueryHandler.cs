using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.WorkLogs.DTOs;
using Application.Shared.Security;
using Domain.Entities;
using MediatR;

namespace Application.Features.WorkLogs.Queries.GetWorkLogById
{
    public class GetWorkLogByIdQueryHandler : IRequestHandler<GetWorkLogByIdQuery, WorkLogDto>
    {
        private readonly IWorkLogQueryRepository _queryRepository;
        private readonly ICompanyQueryRepository _companyQueryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetWorkLogByIdQueryHandler(IWorkLogQueryRepository queryRepository, ICompanyQueryRepository companyQueryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _companyQueryRepository = companyQueryRepository;
            _currentUser = currentUser;
        }

        public async Task<WorkLogDto> Handle(GetWorkLogByIdQuery request, CancellationToken cancellationToken)
        {
            var dto = await _queryRepository.GetWorkLogByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(WorkLog), request.Id);
            if (!_currentUser.IsManager())
            {
                if (dto.DriverId != _currentUser.RequireDriverId()) throw new NotFoundException(nameof(WorkLog), request.Id);
                WorkLogVisibility.HideForDriver(dto, await _companyQueryRepository.ShowEarningsToDriversAsync(cancellationToken));
            }
            return dto;
        }
    }
}
