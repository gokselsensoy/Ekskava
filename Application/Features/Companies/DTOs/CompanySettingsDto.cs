namespace Application.Features.Companies.DTOs
{
    public class CompanySettingsDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = default!;
        public string? TaxNumber { get; set; }
        public string? Address { get; set; }
        public decimal StandardDailyHours { get; set; }
        public decimal OvertimeMultiplier { get; set; }
        public bool ShowEarningsToDrivers { get; set; }
        public int ServiceDueWarningHours { get; set; }
        public int FuelPriceProvinceCode { get; set; }
    }
}
