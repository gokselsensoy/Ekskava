using Application.Abstractions.Messaging;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Auth.DTOs;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Auth.Commands.SwitchCompany
{
    /// <summary>Birden fazla şirkete bağlı kullanıcının diğer şirketine geçmesi (yeni token döner).</summary>
    public class SwitchCompanyCommand : ICommand<AuthResponse>
    {
        public Guid CompanyId { get; set; }
    }

    public class SwitchCompanyCommandHandler : IRequestHandler<SwitchCompanyCommand, AuthResponse>
    {
        private readonly IUserRepository _userRepository;
        private readonly ICompanyMemberRepository _memberRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IUnitOfWork _unitOfWork;

        public SwitchCompanyCommandHandler(IUserRepository userRepository, ICompanyMemberRepository memberRepository,
            ICurrentUserService currentUser, IJwtTokenService jwtTokenService, IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _memberRepository = memberRepository;
            _currentUser = currentUser;
            _jwtTokenService = jwtTokenService;
            _unitOfWork = unitOfWork;
        }

        public async Task<AuthResponse> Handle(SwitchCompanyCommand request, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetByIdAsync(_currentUser.UserId, cancellationToken);
            if (user is null || !user.IsActive) throw new UnauthorizedException();
            var memberships = await _memberRepository.GetActiveMembershipsAsync(user.Id, cancellationToken);
            var target = memberships.FirstOrDefault(m => m.Company.Id == request.CompanyId)
                         ?? throw new ForbiddenAccessException("Bu şirkete erişiminiz yok.");

            var response = _jwtTokenService.SignIn(user, target, memberships);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return response;
        }
    }
}
