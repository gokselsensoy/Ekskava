using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Auth.DTOs;
using Domain.Repositories;
using MediatR;

namespace Application.Features.Auth.Queries.GetMe
{
    public class GetMeQueryHandler : IRequestHandler<GetMeQuery, CurrentUserDto>
    {
        private readonly IUserRepository _userRepository;
        private readonly ICompanyMemberRepository _memberRepository;
        private readonly ICurrentUserService _currentUser;

        public GetMeQueryHandler(IUserRepository userRepository, ICompanyMemberRepository memberRepository, ICurrentUserService currentUser)
        {
            _userRepository = userRepository;
            _memberRepository = memberRepository;
            _currentUser = currentUser;
        }

        public async Task<CurrentUserDto> Handle(GetMeQuery request, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetByIdAsync(_currentUser.UserId, cancellationToken);
            if (user is null || !user.IsActive) throw new UnauthorizedException();
            var memberships = await _memberRepository.GetActiveMembershipsAsync(user.Id, cancellationToken);
            var current = memberships.FirstOrDefault(m => m.Company.Id == _currentUser.CompanyId) ?? throw new UnauthorizedException();
            return AuthMapper.ToDto(user, current, memberships);
        }
    }
}
