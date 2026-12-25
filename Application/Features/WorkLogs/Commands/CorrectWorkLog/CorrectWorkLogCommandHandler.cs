using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Pay;
using Application.Shared.Security;
using Application.Features.FuelPrices;
using Application.Features.WorkLogs.DTOs;
using Application.Features.WorkLogs.Services;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using Domain.ValueObjects;
using MediatR;

namespace Application.Features.WorkLogs.Commands.CorrectWorkLog
{
    public class CorrectWorkLogCommandHandler : IRequestHandler<CorrectWorkLogCommand>
    {
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IDriverRepository _driverRepository;
        private readonly IRepository<Machine> _machineRepository;
        private readonly IRepository<Site> _siteRepository;
        private readonly IRepository<Company> _companyRepository;
        private readonly DieselPriceService _fuelPrices;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CorrectWorkLogCommandHandler(IWorkLogRepository workLogRepository, IDriverRepository driverRepository,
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

        public async Task Handle(CorrectWorkLogCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var log = await _workLogRepository.GetByIdAsync(r.Id, cancellationToken) ?? throw new NotFoundException(nameof(WorkLog), r.Id);
            var driver = await _driverRepository.GetWithRatesAsync(r.DriverId, cancellationToken) ?? throw new NotFoundException(nameof(Driver), r.DriverId);
            driver.EnsureCanUseExternalMachine(r.ExternalMachine);
            Machine? machine = null;
            if (r.MachineId is { } mid)
                machine = await _machineRepository.GetByIdAsync(mid, cancellationToken) ?? throw new NotFoundException(nameof(Machine), mid);
            Site? site = null;
            if (r.SiteId is { } sid)
                site = await _siteRepository.GetByIdAsync(sid, cancellationToken) ?? throw new NotFoundException(nameof(Site), sid);

            var company = await _companyRepository.GetByIdAsync(log.CompanyId, cancellationToken) ?? throw new NotFoundException(nameof(Company), log.CompanyId);

            PaySnapshot? pay = null;
            if (r.OverridePay)
                pay = new PaySnapshot(r.PayType!.Value, r.PayRate!.Value, r.OvertimeHourlyRate, log.Pay.StandardDailyHours, log.Pay.OvertimeMultiplier);
            else if (r.RecalculatePayFromRates || driver.Id != log.DriverId || r.WorkDate != log.WorkDate)
                pay = PaySnapshotFactory.Create(driver.GetRateAt(r.WorkDate), company);

            var sameMachine = r.MachineId == log.MachineId;
            var billing = !sameMachine || r.SiteId != log.SiteId || (r.BillingUnit ?? log.BillingUnit) != log.BillingUnit
                ? BillingTermsFactory.Create(machine, site, r.TripCount, r.BillingUnit ?? (sameMachine ? log.BillingUnit : null)) : new BillingTerms(log.BillingUnit, log.BillingHourlyRate);
            var unit = r.BillingUnit ?? billing.Unit;
            var definedPrice = unit == billing.Unit ? billing.UnitPrice : null;
            billing = new BillingTerms(unit, r.ClearBillingRate ? null : r.BillingHourlyRate ?? definedPrice);

            log.Correct(driver.Id, r.ToDetails(), pay, billing, r.Reason, payIsManual: r.OverridePay, dieselPrice: r.DieselPrice, custom: ((ICustomAmountsInput)r).ToCustomAmounts());
            await _fuelPrices.ApplyAsync(log, company.FuelPriceProvinceCode, cancellationToken);
            if (r.Approve) log.Approve(_currentUser.UserId);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
