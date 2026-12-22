using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Reports.DTOs;
using Application.Shared.Security;
using Domain.Services;
using MediatR;

namespace Application.Features.Reports.Queries.GetSiteReport
{
    public class GetSiteReportQueryHandler : IRequestHandler<GetSiteReportQuery, SiteReportDto>
    {
        private readonly IReportQueryRepository _reportRepository;
        private readonly ICurrentUserService _currentUser;

        public GetSiteReportQueryHandler(IReportQueryRepository reportRepository, ICurrentUserService currentUser)
        {
            _reportRepository = reportRepository;
            _currentUser = currentUser;
        }

        public async Task<SiteReportDto> Handle(GetSiteReportQuery request, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var rows = await _reportRepository.GetSiteRowsAsync(request.From, request.To, ct);
            var items = rows.Select(r =>
            {
                var tripBilling = WorkPayCalculator.Round(r.Trips * (r.PricePerTrip ?? 0));
                var totalBilling = r.HourlyBilling + tripBilling;
                var totalCost = WorkPayCalculator.Round(r.DriverCost + r.FuelAmount + r.ExpenseAmount);
                return new SiteReportItemDto
                {
                    SiteId = r.SiteId, SiteName = r.SiteName, CustomerName = r.CustomerName, Status = r.Status, PricePerTrip = r.PricePerTrip,
                    WorkDays = r.WorkDays, Hours = r.Hours, Trips = r.Trips, VolumeM3 = r.VolumeM3, HourlyBilling = r.HourlyBilling,
                    DriverCost = r.DriverCost, FuelAmount = r.FuelAmount, ExpenseAmount = r.ExpenseAmount,
                    TripBilling = tripBilling, TotalBilling = totalBilling, TotalCost = totalCost,
                    Profit = WorkPayCalculator.Round(totalBilling - totalCost)
                };
            }).OrderByDescending(x => x.TotalBilling).ToList();

            return new SiteReportDto { From = request.From, To = request.To, Sites = items };
        }
    }
}
