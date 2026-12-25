using Domain.Enums;

namespace Application.Features.Machines.DTOs
{
    /// <summary>Makine oluşturma/güncelleme ortak alanları.</summary>
    public abstract class MachineInput
    {
        public string Name { get; set; } = default!;
        public MachineType Type { get; set; }
        public string? PlateNumber { get; set; }
        public string? Brand { get; set; }
        public string? Model { get; set; }
        public int? Year { get; set; }
        public string? SerialNumber { get; set; }
        public MachineOwnership Ownership { get; set; } = MachineOwnership.Owned;
        public string? RentalSupplier { get; set; }
        public decimal? RentalCostPerHour { get; set; }
        /// <summary>Müşteriye saat fiyatı (kamyon dışındaki makineler).</summary>
        public decimal? DefaultHourlyBillingRate { get; set; }
        /// <summary>Kamyonun müşteriye fiyatları; biri, ikisi veya üçü birden girilebilir.</summary>
        public decimal? PricePerTrip { get; set; }
        public decimal? PricePerM3 { get; set; }
        public decimal? PricePerKg { get; set; }
        public MeterType MeterType { get; set; } = MeterType.HourMeter;
        public decimal CurrentMeterReading { get; set; }
        public decimal? ServiceInterval { get; set; }
        public decimal? LastServiceMeterReading { get; set; }
        public DateOnly? InspectionExpiryDate { get; set; }
        public DateOnly? InsuranceExpiryDate { get; set; }
        public string? Notes { get; set; }
    }
}
