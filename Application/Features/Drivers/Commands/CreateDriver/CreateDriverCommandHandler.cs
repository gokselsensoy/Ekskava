using Application.Abstractions.Services;
using Application.Features.Users.Services;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Drivers.Commands.CreateDriver
{
    public class CreateDriverCommandHandler : IRequestHandler<CreateDriverCommand, Guid>
    {
        private readonly IDriverRepository _driverRepository;
        private readonly OperatorAccountService _operatorAccounts;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CreateDriverCommandHandler(IDriverRepository driverRepository, OperatorAccountService operatorAccounts,
            ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _driverRepository = driverRepository;
            _operatorAccounts = operatorAccounts;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateDriverCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var companyId = _currentUser.RequireCompanyId();

            var driver = Driver.Create(companyId, request.FullName, request.EmploymentType,
                request.SubcontractorName, request.LicenseInfo, request.LicenseExpiryDate, request.Notes);

            if (request.InitialRate is { } rate)
                driver.SetRate(rate.EffectiveFrom, rate.PayType, rate.Amount, rate.OvertimeEnabled, rate.StandardDailyHours, rate.OvertimeHourlyRate, "İlk ücret tanımı");

            if (request.Account is { } account)
                await _operatorAccounts.AttachAsync(driver, account, cancellationToken);

            _driverRepository.Add(driver);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return driver.Id;
        }
    }
}
