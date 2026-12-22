using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Pay;
using Application.Shared.Security;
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
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CorrectWorkLogCommandHandler(IWorkLogRepository workLogRepository, IDriverRepository driverRepository,
            IRepository<Machine> machineRepository, IRepository<Site> siteRepository, IRepository<Company> companyRepository,
            ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _workLogRepository = workLogRepository;
            _driverRepository = driverRepository;
            _machineRepository = machineRepository;
            _siteRepository = siteRepository;
            _companyRepository = companyRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(CorrectWorkLogCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var log = await _workLogRepository.GetByIdAsync(r.Id, cancellationToken) ?? throw new NotFoundException(nameof(WorkLog), r.Id);
            var driver = await _driverRepository.GetWithRatesAsync(r.DriverId, cancellationToken) ?? throw new NotFoundException(nameof(Driver), r.DriverId);
            driver.EnsureCanUseExternalMachine(r.ExternalMachine);
            if (r.MachineId is { } mid && await _machineRepository.GetByIdAsync(mid, cancellationToken) is null)
                throw new NotFoundException(nameof(Machine), mid);
            if (r.SiteId is { } sid && await _siteRepository.GetByIdAsync(sid, cancellationToken) is null)
                throw new NotFoundException(nameof(Site), sid);

            var company = await _companyRepository.GetByIdAsync(log.CompanyId, cancellationToken) ?? throw new NotFoundException(nameof(Company), log.CompanyId);

            PaySnapshot? pay = null;
            if (r.OverridePay)
                pay = new PaySnapshot(r.PayType!.Value, r.PayRate!.Value, r.OvertimeHourlyRate, log.Pay.StandardDailyHours, log.Pay.OvertimeMultiplier);
            else if (r.RecalculatePayFromRates || driver.Id != log.DriverId || r.WorkDate != log.WorkDate)
                pay = PaySnapshotFactory.Create(driver.GetRateAt(r.WorkDate), company);

            log.Correct(driver.Id, r.ToDetails(), pay, r.BillingHourlyRate, r.ClearBillingRate, r.Reason, payIsManual: r.OverridePay);
            if (r.Approve) log.Approve(_currentUser.UserId);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
