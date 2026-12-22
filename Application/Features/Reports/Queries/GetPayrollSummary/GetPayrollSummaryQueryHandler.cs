using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Reports.DTOs;
using Application.Features.Reports.Services;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Reports.Queries.GetPayrollSummary
{
    public class GetPayrollSummaryQueryHandler : IRequestHandler<GetPayrollSummaryQuery, PayrollSummaryDto>
    {
        private readonly IReportQueryRepository _reportRepository;
        private readonly ICurrentUserService _currentUser;

        public GetPayrollSummaryQueryHandler(IReportQueryRepository reportRepository, ICurrentUserService currentUser)
        {
            _reportRepository = reportRepository;
            _currentUser = currentUser;
        }

        public async Task<PayrollSummaryDto> Handle(GetPayrollSummaryQuery request, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var drivers = await _reportRepository.GetDriversAsync(null, ct);
            var rates = (await _reportRepository.GetDriverRatesAsync(null, ct)).ToLookup(r => r.DriverId);
            var period = (await _reportRepository.GetDriverMoneyAsync(request.From, request.To, null, ct)).ToDictionary(r => r.DriverId);
            var before = (await _reportRepository.GetDriverMoneyAsync(null, request.From.AddDays(-1), null, ct)).ToDictionary(r => r.DriverId);

            var rows = drivers
                .Select(d => DriverBalanceCalculator.Build(d, period.GetValueOrDefault(d.Id), before.GetValueOrDefault(d.Id),
                    rates[d.Id].ToList(), request.From, request.To))
                .Where(r => request.IncludeInactive
                            || drivers.First(d => d.Id == r.DriverId).IsActive
                            || r.TotalEarned != 0 || r.TotalPaid != 0 || r.ClosingBalance != 0)
                .OrderBy(r => r.DriverName)
                .ToList();

            return new PayrollSummaryDto { From = request.From, To = request.To, Drivers = rows, Total = DriverBalanceCalculator.Sum(rows) };
        }
    }
}
