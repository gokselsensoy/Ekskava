using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Users.DTOs;
using Application.Features.Users.Services;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Users.Commands.CreateUser
{
    public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, Guid>
    {
        private readonly IUserRepository _userRepository;
        private readonly ICompanyMemberRepository _memberRepository;
        private readonly IDriverRepository _driverRepository;
        private readonly OperatorAccountService _operatorAccounts;
        private readonly ICurrentUserService _currentUser;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IUnitOfWork _unitOfWork;

        public CreateUserCommandHandler(IUserRepository userRepository, ICompanyMemberRepository memberRepository, IDriverRepository driverRepository,
            OperatorAccountService operatorAccounts, ICurrentUserService currentUser, IPasswordHasher passwordHasher, IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _memberRepository = memberRepository;
            _driverRepository = driverRepository;
            _operatorAccounts = operatorAccounts;
            _currentUser = currentUser;
            _passwordHasher = passwordHasher;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateUserCommand request, CancellationToken cancellationToken)
        {
            // Operatör hesabını yönetici de açabilir; yönetici/sahip hesabını sadece sahip açar.
            if (request.Role == UserRole.Driver) _currentUser.EnsureManager();
            else _currentUser.EnsureOwner();

            User user;
            if (request.Role == UserRole.Driver)
            {
                var driver = await _driverRepository.GetByIdAsync(request.DriverId!.Value, cancellationToken)
                             ?? throw new NotFoundException(nameof(Driver), request.DriverId!);
                user = await _operatorAccounts.AttachAsync(driver,
                    new OperatorAccountInput { Email = request.Email, Username = request.Username, Password = request.Password }, cancellationToken);
            }
            else
            {
                var email = User.NormalizeEmail(request.Email);
                if (await _userRepository.GetByEmailAsync(email, cancellationToken) is not null)
                    throw new BusinessRuleException("Bu e-posta ile kayıtlı bir hesap zaten var.");
                user = User.CreateManager(request.FullName!, email, _passwordHasher.Hash(request.Password!), mustChangePassword: true);
                _userRepository.Add(user);
                _memberRepository.Add(CompanyMember.CreateManager(_currentUser.RequireCompanyId(), user.Id, request.Role));
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return user.Id;
        }
    }
}
