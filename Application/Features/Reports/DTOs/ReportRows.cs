using Domain.Enums;

namespace Application.Features.Reports.DTOs
{
    // --- Query repository'den gelen ham satırlar ---

    public class DriverInfoRow
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = default!;
        public EmploymentType EmploymentType { get; set; }
        public bool IsActive { get; set; }
    }

    public class DriverRateRow
    {
        public Guid DriverId { get; set; }
        public DateOnly EffectiveFrom { get; set; }
        public PayType PayType { get; set; }
        public decimal Amount { get; set; }
    }

    /// <summary>Bir operatörün bir tarih aralığındaki parasal hareket toplamları.</summary>
    public class DriverMoneyRow
    {
        public Guid DriverId { get; set; }
        public int DaysWorked { get; set; }
        public decimal Hours { get; set; }
        public decimal OvertimeHours { get; set; }
        public decimal WorkEarnings { get; set; }
        public int Trips { get; set; }
        public int PendingRecords { get; set; }
        public decimal Reimbursable { get; set; }
        public decimal Advance { get; set; }
        public decimal SalaryPaid { get; set; }
        public decimal Bonus { get; set; }
        public decimal Deduction { get; set; }
        public decimal ReimbursementPaid { get; set; }
    }

    public class MachineReportRow
    {
        public Guid MachineId { get; set; }
        public string MachineName { get; set; } = default!;
        public string Type { get; set; } = default!;
        public string Ownership { get; set; } = default!;
        public string MeterType { get; set; } = default!;
        public decimal? RentalCostPerHour { get; set; }
        public decimal CurrentMeterReading { get; set; }
        public decimal? NextServiceAt { get; set; }
        public int WorkDays { get; set; }
        public decimal WorkedHours { get; set; }
        public decimal MeterHours { get; set; }
        public int Trips { get; set; }
        public decimal VolumeM3 { get; set; }
        public decimal WeightKg { get; set; }
        public string BillingUnit { get; set; } = default!;
        public decimal FuelLiters { get; set; }
        public decimal FuelAmount { get; set; }
        public decimal MaintenanceCost { get; set; }
        public decimal ExpenseAmount { get; set; }
        public decimal DriverCost { get; set; }
        public decimal BillingAmount { get; set; }
    }

    public class SiteReportRow
    {
        public Guid SiteId { get; set; }
        public string SiteName { get; set; } = default!;
        public string? CustomerName { get; set; }
        public string Status { get; set; } = default!;
        public decimal? PricePerTrip { get; set; }
        public int WorkDays { get; set; }
        public decimal Hours { get; set; }
        public int Trips { get; set; }
        public decimal VolumeM3 { get; set; }
        public decimal WeightKg { get; set; }
        public decimal HourlyBilling { get; set; }
        /// <summary>Sefer, m³ ve kg ile faturalanan işler.</summary>
        public decimal TripBilling { get; set; }
        public decimal DriverCost { get; set; }
        public decimal FuelAmount { get; set; }
        public decimal ExpenseAmount { get; set; }
    }
}
