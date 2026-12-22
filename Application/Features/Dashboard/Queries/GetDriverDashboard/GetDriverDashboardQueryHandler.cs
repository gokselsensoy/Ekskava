using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Dashboard.DTOs;
using Application.Features.Reports.Services;
using Application.Features.WorkLogs.DTOs;
using Application.Shared.Security;
using Application.Shared.Time;
using MediatR;

namespace Application.Features.Dashboard.Queries.GetDriverDashboard
{
    public class GetDriverDashboardQueryHandler : IRequestHandler<GetDriverDashboardQuery, DriverDashboardDto>
    {
        private readonly IDashboardQueryRepository _repository;
        private readonly IReportQueryRepository _reportRepository;
        private readonly ICompanyQueryRepository _companyQueryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetDriverDashboardQueryHandler(IDashboardQueryRepository repository, IReportQueryRepository reportRepository,
            ICompanyQueryRepository companyQueryRepository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _reportRepository = reportRepository;
            _companyQueryRepository = companyQueryRepository;
            _currentUser = currentUser;
        }

        public async Task<DriverDashboardDto> Handle(GetDriverDashboardQuery request, CancellationToken ct)
        {
            var driverId = _currentUser.RequireDriverId();
            var today = AppClock.Today;
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var dto = await _repository.GetDriverDashboardAsync(driverId, today, ct);
            dto.ShowEarnings = await _companyQueryRepository.ShowEarningsToDriversAsync(ct);

            foreach (var log in dto.TodayLogs) WorkLogVisibility.HideForDriver(log, dto.ShowEarnings);

            if (dto.ShowEarnings)
            {
                var driver = (await _reportRepository.GetDriversAsync(driverId, ct)).First();
                var rates = await _reportRepository.GetDriverRatesAsync(driverId, ct);
                var period = (await _reportRepository.GetDriverMoneyAsync(monthStart, today, driverId, ct)).FirstOrDefault();
                var before = (await _reportRepository.GetDriverMoneyAsync(null, monthStart.AddDays(-1), driverId, ct)).FirstOrDefault();
                var balance = DriverBalanceCalculator.Build(driver, period, before, rates, monthStart, today);
                dto.MonthEarnings = balance.TotalEarned;
                dto.CurrentBalance = balance.ClosingBalance;
            }
            return dto;
        }
    }
}
