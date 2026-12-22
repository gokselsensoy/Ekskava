using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Auth.DTOs;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Auth.Queries.GetMe
{
    public class GetMeQueryHandler : IRequestHandler<GetMeQuery, CurrentUserDto>
    {
        private readonly IUserRepository _userRepository;
        private readonly IRepository<Company> _companyRepository;
        private readonly ICurrentUserService _currentUser;

        public GetMeQueryHandler(IUserRepository userRepository, IRepository<Company> companyRepository, ICurrentUserService currentUser)
        {
            _userRepository = userRepository;
            _companyRepository = companyRepository;
            _currentUser = currentUser;
        }

        public async Task<CurrentUserDto> Handle(GetMeQuery request, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetByIdAsync(_currentUser.UserId, cancellationToken);
            if (user is null || !user.IsActive) throw new UnauthorizedException();
            var company = await _companyRepository.GetByIdAsync(user.CompanyId, cancellationToken) ?? throw new UnauthorizedException();
            return AuthMapper.ToDto(user, company);
        }
    }
}
