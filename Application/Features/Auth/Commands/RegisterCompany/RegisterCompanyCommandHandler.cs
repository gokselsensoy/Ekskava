using Application.Abstractions.Services;
using Application.Features.Auth.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Auth.Commands.RegisterCompany
{
    public class RegisterCompanyCommandHandler : IRequestHandler<RegisterCompanyCommand, AuthResponse>
    {
        private readonly IRepository<Company> _companyRepository;
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IUnitOfWork _unitOfWork;

        public RegisterCompanyCommandHandler(IRepository<Company> companyRepository, IUserRepository userRepository,
            IPasswordHasher passwordHasher, IJwtTokenService jwtTokenService, IUnitOfWork unitOfWork)
        {
            _companyRepository = companyRepository;
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
            _jwtTokenService = jwtTokenService;
            _unitOfWork = unitOfWork;
        }

        public async Task<AuthResponse> Handle(RegisterCompanyCommand request, CancellationToken cancellationToken)
        {
            var phone = User.NormalizePhone(request.PhoneNumber);
            if (await _userRepository.PhoneExistsAsync(phone, null, cancellationToken))
                throw new BusinessRuleException("Bu telefon numarası ile kayıtlı bir kullanıcı zaten var.");

            var company = Company.Create(request.CompanyName, phone);
            var owner = User.Create(company.Id, request.FullName, phone, request.Email,
                _passwordHasher.Hash(request.Password), UserRole.Owner, null, mustChangePassword: false);
            owner.RecordLogin();

            _companyRepository.Add(company);
            _userRepository.Add(owner);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var (token, expiresAt) = _jwtTokenService.CreateToken(owner);
            return new AuthResponse { Token = token, ExpiresAt = expiresAt, User = AuthMapper.ToDto(owner, company) };
        }
    }
}
