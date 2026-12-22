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
        private readonly ICompanyMemberRepository _memberRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IUnitOfWork _unitOfWork;

        public RegisterCompanyCommandHandler(IRepository<Company> companyRepository, IUserRepository userRepository, ICompanyMemberRepository memberRepository,
            IPasswordHasher passwordHasher, IJwtTokenService jwtTokenService, IUnitOfWork unitOfWork)
        {
            _companyRepository = companyRepository;
            _userRepository = userRepository;
            _memberRepository = memberRepository;
            _passwordHasher = passwordHasher;
            _jwtTokenService = jwtTokenService;
            _unitOfWork = unitOfWork;
        }

        public async Task<AuthResponse> Handle(RegisterCompanyCommand request, CancellationToken cancellationToken)
        {
            var email = User.NormalizeEmail(request.Email);
            if (await _userRepository.GetByEmailAsync(email, cancellationToken) is not null)
                throw new BusinessRuleException("Bu e-posta ile kayıtlı bir hesap zaten var.");

            var company = Company.Create(request.CompanyName);
            var owner = User.CreateManager(request.FullName, email, _passwordHasher.Hash(request.Password), mustChangePassword: false);
            var member = CompanyMember.CreateManager(company.Id, owner.Id, UserRole.Owner);

            _companyRepository.Add(company);
            _userRepository.Add(owner);
            _memberRepository.Add(member);
            var membership = new UserMembership(member, company);
            var response = _jwtTokenService.SignIn(owner, membership, [membership]);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return response;
        }
    }
}
