using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Pay;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using Domain.Services;
using MediatR;

namespace Application.Features.WorkLogs.Queries.GetPayPreview
{
    /// <summary>Puantaj kaydedilmeden önce operatörün normal ücretini gösterir (yönetici formu).</summary>
    public class GetPayPreviewQuery : IRequest<PayPreviewDto>
    {
        public Guid DriverId { get; set; }
        public DateOnly WorkDate { get; set; }
        public decimal Hours { get; set; }
        /// <summary>Düzeltmede: operatör ve tarih aynıysa kayıttaki tarife kullanılır.</summary>
        public Guid? WorkLogId { get; set; }
    }

    public record PayPreviewDto(string PayType, decimal PayRate, decimal Cost);

    public class GetPayPreviewQueryHandler : IRequestHandler<GetPayPreviewQuery, PayPreviewDto>
    {
        private readonly IDriverRepository _driverRepository;
        private readonly IWorkLogRepository _workLogRepository;
        private readonly IRepository<Company> _companyRepository;
        private readonly ICurrentUserService _currentUser;

        public GetPayPreviewQueryHandler(IDriverRepository driverRepository, IWorkLogRepository workLogRepository, IRepository<Company> companyRepository, ICurrentUserService currentUser)
        {
            _driverRepository = driverRepository;
            _workLogRepository = workLogRepository;
            _companyRepository = companyRepository;
            _currentUser = currentUser;
        }

        public async Task<PayPreviewDto> Handle(GetPayPreviewQuery r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var driver = await _driverRepository.GetWithRatesAsync(r.DriverId, ct) ?? throw new NotFoundException(nameof(Driver), r.DriverId);
            var log = r.WorkLogId is { } id ? await _workLogRepository.GetByIdAsync(id, ct) : null;
            var pay = log is not null && log.DriverId == r.DriverId && log.WorkDate == r.WorkDate ? log.Pay : null;
            if (pay is null)
            {
                var company = await _companyRepository.GetByIdAsync(driver.CompanyId, ct) ?? throw new NotFoundException(nameof(Company), driver.CompanyId);
                pay = PaySnapshotFactory.Create(driver.GetRateAt(r.WorkDate), company);
            }
            return new PayPreviewDto(pay.PayType.ToString(), pay.Rate, WorkPayCalculator.Calculate(Math.Clamp(r.Hours, 0, 24), pay, worked: true).Cost);
        }
    }
}
