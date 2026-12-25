using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Application.Features.FuelPrices;
using Application.Features.WorkLogs.Services;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.WorkLogs.Commands.UpdateWorkLog
{
    public class UpdateWorkLogCommandHandler : IRequestHandler<UpdateWorkLogCommand>
    {
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IDriverRepository _driverRepository;
        private readonly IRepository<Machine> _machineRepository;
        private readonly IRepository<Site> _siteRepository;
        private readonly IRepository<Company> _companyRepository;
        private readonly DieselPriceService _fuelPrices;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateWorkLogCommandHandler(IWorkLogRepository workLogRepository, IDriverRepository driverRepository, IRepository<Machine> machineRepository,
            IRepository<Site> siteRepository, IRepository<Company> companyRepository, DieselPriceService fuelPrices, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _workLogRepository = workLogRepository;
            _driverRepository = driverRepository;
            _machineRepository = machineRepository;
            _siteRepository = siteRepository;
            _companyRepository = companyRepository;
            _fuelPrices = fuelPrices;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateWorkLogCommand request, CancellationToken cancellationToken)
        {
            var driverId = _currentUser.RequireDriverId();
            var log = await _workLogRepository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(WorkLog), request.Id);
            Machine? machine = null;
            if (request.MachineId is { } mid)
                machine = await _machineRepository.GetByIdAsync(mid, cancellationToken) ?? throw new NotFoundException(nameof(Machine), mid);
            Site? site = null;
            if (request.SiteId is { } sid)
                site = await _siteRepository.GetByIdAsync(sid, cancellationToken) ?? throw new NotFoundException(nameof(Site), sid);

            if (!string.IsNullOrWhiteSpace(request.ExternalMachine))
            {
                var driver = await _driverRepository.GetByIdAsync(driverId, cancellationToken) ?? throw new NotFoundException(nameof(Driver), driverId);
                driver.EnsureCanUseExternalMachine(request.ExternalMachine);
            }
            // Makine, şantiye veya hesap birimi değiştiyse fiyat da onunkine döner; değişmediyse kayıt anındaki fiyat korunur.
            var sameMachine = machine is not null && machine.Id == log.MachineId;
            var unit = request.BillingUnit ?? (sameMachine ? log.BillingUnit : null);
            if (request.BillingUnit is { } chosen && (!sameMachine || chosen != log.BillingUnit)) machine?.EnsureCanBill(chosen);
            var billing = !sameMachine || request.SiteId != log.SiteId || unit != log.BillingUnit
                ? BillingTermsFactory.Create(machine, site, request.TripCount, unit) : null;
            log.UpdateByDriver(driverId, request.ToDetails(), billing);
            var company = await _companyRepository.GetByIdAsync(log.CompanyId, cancellationToken) ?? throw new NotFoundException(nameof(Company), log.CompanyId);
            await _fuelPrices.ApplyAsync(log, company.FuelPriceProvinceCode, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
