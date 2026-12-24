using Application.Abstractions.Messaging;

namespace Application.Features.Companies.Commands.UpdateCompanySettings
{
    public class UpdateCompanySettingsCommand : ICommand
    {
        public string Name { get; set; } = default!;
        public string? TaxNumber { get; set; }
        public string? Address { get; set; }
        public decimal StandardDailyHours { get; set; } = 9;
        public decimal OvertimeMultiplier { get; set; } = 1.5m;
        public bool ShowEarningsToDrivers { get; set; }
        public int ServiceDueWarningHours { get; set; } = 25;
        public int FuelPriceProvinceCode { get; set; } = 34;
    }
}
