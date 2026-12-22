using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Reports.DTOs;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Services;
using MediatR;

namespace Application.Features.Reports.Queries.GetSiteStatement
{
    public class GetSiteStatementQueryHandler : IRequestHandler<GetSiteStatementQuery, SiteStatementDto>
    {
        private readonly IReportQueryRepository _reportRepository;
        private readonly ICurrentUserService _currentUser;

        public GetSiteStatementQueryHandler(IReportQueryRepository reportRepository, ICurrentUserService currentUser)
        {
            _reportRepository = reportRepository;
            _currentUser = currentUser;
        }

        public async Task<SiteStatementDto> Handle(GetSiteStatementQuery request, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var dto = await _reportRepository.GetSiteStatementHeaderAsync(request.SiteId, ct) ?? throw new NotFoundException(nameof(Site), request.SiteId);
            var lines = await _reportRepository.GetSiteStatementLinesAsync(request.SiteId, request.From, request.To, request.OnlyApproved, ct);

            dto.From = request.From;
            dto.To = request.To;
            dto.Lines = lines;
            dto.MachineTotals = lines.GroupBy(l => l.MachineName ?? "Makine belirtilmemiş")
                .Select(g => new SiteStatementMachineTotalDto
                {
                    MachineName = g.Key,
                    Hours = g.Sum(x => x.Hours),
                    Trips = g.Sum(x => x.TripCount ?? 0),
                    BillingAmount = g.Sum(x => x.BillingAmount)
                }).OrderBy(x => x.MachineName).ToList();
            dto.TotalHours = lines.Sum(x => x.Hours);
            dto.TotalTrips = lines.Sum(x => x.TripCount ?? 0);
            dto.HourlyBilling = lines.Sum(x => x.BillingAmount);
            dto.TripBilling = WorkPayCalculator.Round(dto.TotalTrips * (dto.PricePerTrip ?? 0));
            dto.TotalBilling = dto.HourlyBilling + dto.TripBilling;
            dto.PendingRecords = lines.Count(x => x.Status == "Pending");
            return dto;
        }
    }
}
