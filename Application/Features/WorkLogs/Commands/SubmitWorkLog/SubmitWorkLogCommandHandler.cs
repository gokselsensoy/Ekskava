using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Pay;
using Application.Shared.Security;
using Application.Features.FuelPrices;
using Application.Features.WorkLogs.DTOs;
using Application.Features.WorkLogs.Services;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.WorkLogs.Commands.SubmitWorkLog
{
    public class SubmitWorkLogCommandHandler : IRequestHandler<SubmitWorkLogCommand, Guid>
    {
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IDriverRepository _driverRepository;
        private readonly IRepository<Machine> _machineRepository;
        private readonly IRepository<Site> _siteRepository;
        private readonly IRepository<Company> _companyRepository;
        private readonly DieselPriceService _fuelPrices;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public SubmitWorkLogCommandHandler(IWorkLogRepository workLogRepository, IDriverRepository driverRepository,
            IRepository<Machine> machineRepository, IRepository<Site> siteRepository, IRepository<Company> companyRepository,
            DieselPriceService fuelPrices, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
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

        public async Task<Guid> Handle(SubmitWorkLogCommand request, CancellationToken cancellationToken)
        {
            var companyId = _currentUser.RequireCompanyId();
            var driverId = _currentUser.IsManager()
                ? request.DriverId ?? throw new BusinessRuleException("Operatör seçilmelidir.")
                : _currentUser.RequireDriverId();

            var driver = await _driverRepository.GetWithRatesAsync(driverId, cancellationToken) ?? throw new NotFoundException(nameof(Driver), driverId);
            if (!driver.IsActive) throw new BusinessRuleException("Pasif operatör adına puantaj girilemez.");
            driver.EnsureCanUseExternalMachine(request.ExternalMachine);

            Machine? machine = null;
            if (request.MachineId is { } mid)
                machine = await _machineRepository.GetByIdAsync(mid, cancellationToken) ?? throw new NotFoundException(nameof(Machine), mid);
            Site? site = null;
            if (request.SiteId is { } sid)
                site = await _siteRepository.GetByIdAsync(sid, cancellationToken) ?? throw new NotFoundException(nameof(Site), sid);

            var company = await _companyRepository.GetByIdAsync(companyId, cancellationToken) ?? throw new NotFoundException(nameof(Company), companyId);

            // Ücret ve fatura ücreti KAYIT ANINDA kopyalanır: sonradan yapılan ücret değişiklikleri bu kaydı etkilemez.
            var pay = PaySnapshotFactory.Create(driver.GetRateAt(request.WorkDate), company);
            if (request.BillingUnit is { } unit) machine?.EnsureCanBill(unit);
            var log = WorkLog.Submit(companyId, driverId, request.ToDetails(), pay, BillingTermsFactory.Create(machine, site, request.TripCount, request.BillingUnit),
                _currentUser.IsManager() ? ((ICustomAmountsInput)request).ToCustomAmounts() : null);
            await _fuelPrices.ApplyAsync(log, company.FuelPriceProvinceCode, cancellationToken);

            // Patron/yöneticinin kendi girdiği kayıt onay beklemez.
            if (_currentUser.IsManager()) log.Approve(_currentUser.UserId);
            _workLogRepository.Add(log);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return log.Id;
        }
    }
}
