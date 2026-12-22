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
        private readonly IRepository<Company> _companyRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IUnitOfWork _unitOfWork;

        public LoginCommandHandler(IUserRepository userRepository, IRepository<Company> companyRepository,
            IPasswordHasher passwordHasher, IJwtTokenService jwtTokenService, IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _companyRepository = companyRepository;
            _passwordHasher = passwordHasher;
            _jwtTokenService = jwtTokenService;
            _unitOfWork = unitOfWork;
        }

        public async Task<AuthResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            string phone;
            try { phone = User.NormalizePhone(request.PhoneNumber); }
            catch (BusinessRuleException) { throw new UnauthorizedException("Telefon veya şifre hatalı."); }

            var user = await _userRepository.GetByPhoneForLoginAsync(phone, cancellationToken);
            if (user is null || !_passwordHasher.Verify(user.PasswordHash, request.Password))
                throw new UnauthorizedException("Telefon veya şifre hatalı.");
            if (!user.IsActive)
                throw new UnauthorizedException("Hesabınız pasif durumda. Yöneticinizle görüşün.");

            var company = await _companyRepository.GetByIdAsync(user.CompanyId, cancellationToken)
                          ?? throw new UnauthorizedException("Şirket bulunamadı.");

            user.RecordLogin();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var (token, expiresAt) = _jwtTokenService.CreateToken(user);
            return new AuthResponse { Token = token, ExpiresAt = expiresAt, User = AuthMapper.ToDto(user, company) };
        }
    }
}
