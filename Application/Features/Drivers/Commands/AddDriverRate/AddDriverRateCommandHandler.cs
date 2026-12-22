using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Pay;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Drivers.Commands.AddDriverRate
{
    /// <summary>Yeni ücret ekler; isteğe bağlı olarak etkilenen puantajları yeniden hesaplar. Etkilenen kayıt sayısını döner.</summary>
    public class AddDriverRateCommandHandler : IRequestHandler<AddDriverRateCommand, int>
    {
        private readonly IDriverRepository _driverRepository;
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IRepository<Company> _companyRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public AddDriverRateCommandHandler(IDriverRepository driverRepository, IWorkLogRepository workLogRepository,
            IRepository<Company> companyRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _driverRepository = driverRepository;
            _workLogRepository = workLogRepository;
            _companyRepository = companyRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<int> Handle(AddDriverRateCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var driver = await _driverRepository.GetWithRatesAsync(request.DriverId, cancellationToken)
                         ?? throw new NotFoundException(nameof(Driver), request.DriverId);

            var rate = driver.SetRate(request.EffectiveFrom, request.PayType, request.Amount, request.OvertimeEnabled,
                request.StandardDailyHours, request.OvertimeHourlyRate, request.Note);

            var affected = 0;
            if (request.ApplyToExistingRecords)
            {
                var company = await _companyRepository.GetByIdAsync(driver.CompanyId, cancellationToken)
                              ?? throw new NotFoundException(nameof(Company), driver.CompanyId);
                var snapshot = PaySnapshotFactory.Create(rate, company);
                var logs = await _workLogRepository.GetByDriverAndDateRangeAsync(driver.Id, rate.EffectiveFrom, driver.GetRateValidUntil(rate), cancellationToken);
                foreach (var log in logs)
                {
                    if (log.ReapplyPay(snapshot, $"Geriye dönük ücret tanımı ({rate.EffectiveFrom:dd.MM.yyyy} itibarıyla)"))
                        affected++;
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return affected;
        }
    }
}
