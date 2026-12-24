using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.SeedWork;
using MediatR;
using CompanyEntity = Domain.Entities.Company;

namespace Application.Features.Companies.Commands.UpdateCompanySettings
{
    public class UpdateCompanySettingsCommandHandler : IRequestHandler<UpdateCompanySettingsCommand>
    {
        private readonly IRepository<CompanyEntity> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateCompanySettingsCommandHandler(IRepository<CompanyEntity> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateCompanySettingsCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureOwner();
            var company = await _repository.GetByIdAsync(_currentUser.RequireCompanyId(), cancellationToken)
                          ?? throw new NotFoundException(nameof(CompanyEntity), _currentUser.CompanyId!);
            company.UpdateProfile(request.Name, request.TaxNumber, request.Address);
            company.UpdateWorkSettings(request.StandardDailyHours, request.OvertimeMultiplier, request.ShowEarningsToDrivers, request.ServiceDueWarningHours, request.FuelPriceProvinceCode);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
