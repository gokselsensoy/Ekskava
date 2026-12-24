using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Reports.DTOs;
using Application.Shared.Security;
using Domain.Services;
using MediatR;

namespace Application.Features.Reports.Queries.GetMachineReport
{
    public class GetMachineReportQueryHandler : IRequestHandler<GetMachineReportQuery, MachineReportDto>
    {
        private readonly IReportQueryRepository _reportRepository;
        private readonly ICurrentUserService _currentUser;

        public GetMachineReportQueryHandler(IReportQueryRepository reportRepository, ICurrentUserService currentUser)
        {
            _reportRepository = reportRepository;
            _currentUser = currentUser;
        }

        public async Task<MachineReportDto> Handle(GetMachineReportQuery request, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var rows = await _reportRepository.GetMachineRowsAsync(request.From, request.To, ct);
            var items = rows.Select(r =>
            {
                var item = new MachineReportItemDto
                {
                    MachineId = r.MachineId, MachineName = r.MachineName, Type = r.Type, Ownership = r.Ownership, MeterType = r.MeterType,
                    RentalCostPerHour = r.RentalCostPerHour, CurrentMeterReading = r.CurrentMeterReading, NextServiceAt = r.NextServiceAt,
                    WorkDays = r.WorkDays, WorkedHours = r.WorkedHours, MeterHours = r.MeterHours, Trips = r.Trips,
                    VolumeM3 = r.VolumeM3, WeightKg = r.WeightKg, BillingUnit = r.BillingUnit,
                    FuelLiters = r.FuelLiters, FuelAmount = r.FuelAmount, MaintenanceCost = r.MaintenanceCost,
                    ExpenseAmount = r.ExpenseAmount, DriverCost = r.DriverCost, BillingAmount = r.BillingAmount
                };
                item.RentalCost = WorkPayCalculator.Round(r.WorkedHours * (r.RentalCostPerHour ?? 0));
                var hoursBase = r.MeterType == "HourMeter" && r.MeterHours > 0 ? r.MeterHours : r.WorkedHours;
                item.LitersPerHour = hoursBase > 0 && r.FuelLiters > 0 ? Math.Round(r.FuelLiters / hoursBase, 2) : null;
                item.TotalCost = WorkPayCalculator.Round(r.FuelAmount + r.MaintenanceCost + r.ExpenseAmount + r.DriverCost + item.RentalCost);
                item.Profit = WorkPayCalculator.Round(r.BillingAmount - item.TotalCost);
                item.RemainingToService = r.NextServiceAt.HasValue ? r.NextServiceAt - r.CurrentMeterReading : null;
                return item;
            }).OrderBy(x => x.MachineName).ToList();

            return new MachineReportDto { From = request.From, To = request.To, Machines = items };
        }
    }
}
