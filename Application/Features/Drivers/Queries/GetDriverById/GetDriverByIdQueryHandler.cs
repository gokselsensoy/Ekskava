using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Drivers.DTOs;
using Application.Shared.Security;
using Domain.Entities;
using MediatR;

namespace Application.Features.Drivers.Queries.GetDriverById
{
    public class GetDriverByIdQueryHandler : IRequestHandler<GetDriverByIdQuery, DriverDetailDto>
    {
        private readonly IDriverQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetDriverByIdQueryHandler(IDriverQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public async Task<DriverDetailDto> Handle(GetDriverByIdQuery request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            return await _queryRepository.GetDriverByIdAsync(request.Id, cancellationToken)
                   ?? throw new NotFoundException(nameof(Driver), request.Id);
        }
    }
}
