using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Reports.DTOs;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Enums;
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
            var dto = await _reportRepository.GetStatementHeaderAsync(request.CustomerId, request.SiteId, ct)
                      ?? throw new NotFoundException(request.SiteId.HasValue ? nameof(Site) : nameof(Customer), (request.SiteId ?? request.CustomerId)!);
            var lines = (await _reportRepository.GetWorkLinesAsync(new WorkLineFilter
            {
                From = request.From, To = request.To, SiteId = request.SiteId, CustomerId = request.SiteId.HasValue ? null : request.CustomerId, OnlyApproved = request.OnlyApproved
            }, ct)).Select(w => new SiteStatementLineDto
            {
                Date = w.Date, SiteName = w.SiteName, MachineName = w.MachineName, MachineType = w.MachineType, DriverName = w.DriverName,
                StartTime = w.StartTime, EndTime = w.EndTime, Hours = w.Hours, TripCount = w.TripCount, VolumeM3 = w.VolumeM3, WeightKg = w.WeightKg,
                BillingUnit = w.BillingUnit, Quantity = w.Quantity, BillingHourlyRate = w.NormalBillingAmount.HasValue ? null : w.UnitPrice, DieselPrice = w.DieselPrice,
                BillingAmount = w.BillingAmount, IsCustomAmount = w.NormalBillingAmount.HasValue, Status = w.Status
            }).ToList();

            dto.From = request.From;
            dto.To = request.To;
            dto.Lines = lines;
            dto.MachineTotals = lines.GroupBy(l => l.MachineName ?? "Makine belirtilmemiş")
                .Select(g => new SiteStatementMachineTotalDto
                {
                    MachineName = g.Key,
                    Hours = g.Sum(x => x.Hours),
                    Trips = g.Sum(x => x.TripCount ?? 0),
                    VolumeM3 = g.Sum(x => x.VolumeM3 ?? 0),
                    WeightKg = g.Sum(x => x.WeightKg ?? 0),
                    BillingAmount = g.Sum(x => x.BillingAmount)
                }).OrderBy(x => x.MachineName).ToList();
            dto.SiteTotals = lines.GroupBy(l => l.SiteName ?? "—")
                .Select(g => new StatementSiteTotalDto
                {
                    SiteName = g.Key,
                    Hours = g.Sum(x => x.Hours),
                    Trips = g.Sum(x => x.TripCount ?? 0),
                    VolumeM3 = g.Sum(x => x.VolumeM3 ?? 0),
                    WeightKg = g.Sum(x => x.WeightKg ?? 0),
                    BillingAmount = g.Sum(x => x.BillingAmount)
                }).OrderBy(x => x.SiteName).ToList();
            dto.TotalHours = lines.Sum(x => x.Hours);
            dto.TotalTrips = lines.Sum(x => x.TripCount ?? 0);
            dto.TotalVolumeM3 = lines.Sum(x => x.VolumeM3 ?? 0);
            dto.TotalWeightKg = lines.Sum(x => x.WeightKg ?? 0);
            dto.TotalBilling = lines.Sum(x => x.BillingAmount);
            dto.HourlyBilling = lines.Where(x => x.BillingUnit == nameof(BillingUnit.Hour)).Sum(x => x.BillingAmount);
            dto.TripBilling = dto.TotalBilling - dto.HourlyBilling;
            dto.PendingRecords = lines.Count(x => x.Status == nameof(RecordStatus.Pending));

            // Ödeme durumu: şantiye dökümünde yalnızca o şantiyeye girilmiş ödemeler sayılır.
            bool Mine(CustomerMoneyRow r) => request.SiteId.HasValue ? r.SiteId == request.SiteId : r.CustomerId == request.CustomerId;
            var before = request.From.AddDays(-1);
            var billedBefore = (await _reportRepository.GetBillingTotalsAsync(null, before, request.OnlyApproved, ct)).Where(Mine).Sum(x => x.Amount);
            var paidBefore = (await _reportRepository.GetCustomerPaymentTotalsAsync(null, before, ct)).Where(Mine).Sum(x => x.Amount);
            dto.Payments = await _reportRepository.GetCustomerPaymentLinesAsync(request.From, request.To, request.SiteId.HasValue ? null : request.CustomerId, request.SiteId, ct);
            dto.AdvanceReceived = dto.Payments.Where(p => p.Type == nameof(CustomerPaymentType.Advance)).Sum(p => p.Amount);
            dto.PaymentReceived = dto.Payments.Sum(p => p.Amount) - dto.AdvanceReceived;
            dto.OpeningBalance = billedBefore - paidBefore;
            dto.ClosingBalance = dto.OpeningBalance + dto.TotalBilling - dto.AdvanceReceived - dto.PaymentReceived;
            if (request.SiteId.HasValue && dto.CustomerId is { } customerId)
                dto.UnassignedPayments = (await _reportRepository.GetCustomerPaymentTotalsAsync(null, request.To, ct)).Where(x => x.CustomerId == customerId && x.SiteId is null).Sum(x => x.Amount);
            return dto;
        }
    }
}
