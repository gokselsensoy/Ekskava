using Application.Abstractions.Services;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Drivers.Commands.CreateDriver
{
    public class CreateDriverCommandHandler : IRequestHandler<CreateDriverCommand, Guid>
    {
        private readonly IDriverRepository _driverRepository;
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IUnitOfWork _unitOfWork;

        public CreateDriverCommandHandler(IDriverRepository driverRepository, IUserRepository userRepository,
            ICurrentUserService currentUser, IPasswordHasher passwordHasher, IUnitOfWork unitOfWork)
        {
            _driverRepository = driverRepository;
            _userRepository = userRepository;
            _currentUser = currentUser;
            _passwordHasher = passwordHasher;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateDriverCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var companyId = _currentUser.RequireCompanyId();

            var driver = Driver.Create(companyId, request.FullName, request.PhoneNumber, request.EmploymentType,
                request.SubcontractorName, request.LicenseInfo, request.LicenseExpiryDate, request.Notes);

            if (request.InitialRate is { } rate)
                driver.SetRate(rate.EffectiveFrom, rate.PayType, rate.Amount, rate.OvertimeEnabled, rate.StandardDailyHours, rate.OvertimeHourlyRate, "İlk ücret tanımı");

            if (request.CreateAccount)
            {
                var phone = User.NormalizePhone(request.PhoneNumber!);
                if (await _userRepository.PhoneExistsAsync(phone, null, cancellationToken))
                    throw new BusinessRuleException("Bu telefon numarası başka bir kullanıcıda kayıtlı.");
                var user = User.Create(companyId, request.FullName, phone, null,
                    _passwordHasher.Hash(request.AccountPassword!), UserRole.Driver, driver.Id, mustChangePassword: true);
                driver.LinkUser(user.Id);
                _userRepository.Add(user);
            }

            _driverRepository.Add(driver);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return driver.Id;
        }
    }
}
