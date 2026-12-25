namespace Application.Features.Machines.DTOs
{
    public class MachineDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = default!;
        public string Type { get; set; } = default!;
        public string? PlateNumber { get; set; }
        public string? Brand { get; set; }
        public string? Model { get; set; }
        public int? Year { get; set; }
        public string? SerialNumber { get; set; }
        public string Ownership { get; set; } = default!;
        public string? RentalSupplier { get; set; }
        public decimal? RentalCostPerHour { get; set; }
        public string BillingUnit { get; set; } = default!;
        /// <summary>Müşteriye saat fiyatı.</summary>
        public decimal? DefaultHourlyBillingRate { get; set; }
        public decimal? PricePerTrip { get; set; }
        public decimal? PricePerM3 { get; set; }
        public decimal? PricePerKg { get; set; }
        public string MeterType { get; set; } = default!;
        public decimal CurrentMeterReading { get; set; }
        public decimal? ServiceInterval { get; set; }
        public decimal? LastServiceMeterReading { get; set; }
        public decimal? NextServiceAt { get; set; }
        public decimal? RemainingToService { get; set; }
        public DateOnly? InspectionExpiryDate { get; set; }
        public DateOnly? InsuranceExpiryDate { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; }
    }

    public class MaintenanceRecordDto
    {
        public Guid Id { get; set; }
        public Guid MachineId { get; set; }
        public string MachineName { get; set; } = default!;
        public DateOnly Date { get; set; }
        public string Type { get; set; } = default!;
        public decimal? MeterReading { get; set; }
        public decimal Cost { get; set; }
        public string? PerformedBy { get; set; }
        public string? Description { get; set; }
        public bool ResetsServiceCounter { get; set; }
    }
}
