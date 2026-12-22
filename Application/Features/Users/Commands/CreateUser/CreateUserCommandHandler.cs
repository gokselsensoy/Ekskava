using Application.Abstractions.Services;
using Application.Exceptions;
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
        private readonly IDriverRepository _driverRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IUnitOfWork _unitOfWork;

        public CreateUserCommandHandler(IUserRepository userRepository, IDriverRepository driverRepository,
            ICurrentUserService currentUser, IPasswordHasher passwordHasher, IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _driverRepository = driverRepository;
            _currentUser = currentUser;
            _passwordHasher = passwordHasher;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateUserCommand request, CancellationToken cancellationToken)
        {
            // Operatör hesabını yönetici de açabilir; yönetici/sahip hesabını sadece sahip açar.
            if (request.Role == UserRole.Driver) _currentUser.EnsureManager();
            else _currentUser.EnsureOwner();

            var companyId = _currentUser.RequireCompanyId();
            var phone = User.NormalizePhone(request.PhoneNumber);
            if (await _userRepository.PhoneExistsAsync(phone, null, cancellationToken))
                throw new BusinessRuleException("Bu telefon numarası başka bir kullanıcıda kayıtlı.");

            Driver? driver = null;
            if (request.Role == UserRole.Driver)
            {
                driver = await _driverRepository.GetByIdAsync(request.DriverId!.Value, cancellationToken)
                         ?? throw new NotFoundException(nameof(Driver), request.DriverId!);
            }

            var user = User.Create(companyId, request.FullName, phone, request.Email,
                _passwordHasher.Hash(request.Password), request.Role, driver?.Id, mustChangePassword: true);
            driver?.LinkUser(user.Id);

            _userRepository.Add(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return user.Id;
        }
    }
}
