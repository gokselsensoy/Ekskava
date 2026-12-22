using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Users.DTOs;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Users.Queries.GetUsers
{
    public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, List<UserDto>>
    {
        private readonly IUserQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetUsersQueryHandler(IUserQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<List<UserDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            return _queryRepository.GetUsersAsync(cancellationToken);
        }
    }
}
