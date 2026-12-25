namespace Application.Features.Lookups.DTOs
{
    public record LookupItem(Guid Id, string Name);

    /// <summary>Operatör listesi; EmploymentType "Subcontractor" ise puantajda dış makine seçilebilir.</summary>
    public record DriverLookupItem(Guid Id, string Name, string EmploymentType, bool PaidHourly);

    /// <summary>Müşteri ve fiyat bilgisi yalnızca yöneticiye döner.</summary>
    public record SiteLookupItem(Guid Id, string Name, Guid? CustomerId, string? CustomerName, decimal? PricePerTrip, bool IsActive);

    /// <summary>Units: puantajda seçilebilecek birimler. UnitPrices (birim → fiyat) yalnızca yöneticiye döner.</summary>
    public record MachineLookupItem(Guid Id, string Name, string Type, string MeterType, decimal CurrentMeterReading, string? PlateNumber, string BillingUnit, List<string> Units, Dictionary<string, decimal>? UnitPrices);

    /// <summary>Formlardaki açılır listeler için tek seferde gelen veriler.</summary>
    public class LookupsDto
    {
        public List<DriverLookupItem> Drivers { get; set; } = new();
        public List<MachineLookupItem> Machines { get; set; } = new();
        public List<SiteLookupItem> Sites { get; set; } = new();
        /// <summary>Tamamlanan şantiyeler dahil (raporlar için); yalnızca yöneticiye.</summary>
        public List<SiteLookupItem> AllSites { get; set; } = new();
        public List<LookupItem> Customers { get; set; } = new();
    }
}
