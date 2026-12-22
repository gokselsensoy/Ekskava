using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Auth.DTOs;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Auth.Commands.Login
{
    public class LoginCommandHandler : IRequestHandler<LoginCommand, AuthResponse>
    {
        private readonly IUserRepository _userRepository;
        private readonly ICompanyMemberRepository _memberRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IUnitOfWork _unitOfWork;

        public LoginCommandHandler(IUserRepository userRepository, ICompanyMemberRepository memberRepository,
            IPasswordHasher passwordHasher, IJwtTokenService jwtTokenService, IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _memberRepository = memberRepository;
            _passwordHasher = passwordHasher;
            _jwtTokenService = jwtTokenService;
            _unitOfWork = unitOfWork;
        }

        public async Task<AuthResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            var user = await FindAsync(request.Login, cancellationToken);
            if (user is null || !_passwordHasher.Verify(user.PasswordHash, request.Password))
                throw new UnauthorizedException("Giriş bilgileri hatalı. Patronlar e-posta, operatörler kullanıcı adıyla girer.");

            var memberships = await _memberRepository.GetActiveMembershipsAsync(user.Id, cancellationToken);
            if (!user.IsActive || memberships.Count == 0)
                throw new UnauthorizedException("Hesabınız şu anda aktif bir şirkete bağlı değil. Yöneticinizle görüşün.");

            var response = _jwtTokenService.SignIn(user, memberships[0], memberships);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return response;
        }

        /// <summary>Operatör hesabı e-posta ile, yönetici hesabı kullanıcı adı ile bulunamaz.</summary>
        private async Task<User?> FindAsync(string login, CancellationToken cancellationToken)
        {
            try
            {
                if (!login.Contains('@')) return await _userRepository.GetByUsernameAsync(User.NormalizeUsername(login), cancellationToken);
                var user = await _userRepository.GetByEmailAsync(User.NormalizeEmail(login), cancellationToken);
                return user is { IsOperatorAccount: false } ? user : null;
            }
            catch (BusinessRuleException) { return null; }
        }
    }
}
