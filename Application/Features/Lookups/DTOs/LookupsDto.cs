namespace Application.Features.Lookups.DTOs
{
    public record LookupItem(Guid Id, string Name);

    /// <summary>Operatör listesi; EmploymentType "Subcontractor" ise puantajda dış makine seçilebilir.</summary>
    public record DriverLookupItem(Guid Id, string Name, string EmploymentType);

    public record MachineLookupItem(Guid Id, string Name, string Type, string MeterType, decimal CurrentMeterReading, string? PlateNumber);

    /// <summary>Formlardaki açılır listeler için tek seferde gelen veriler.</summary>
    public class LookupsDto
    {
        public List<DriverLookupItem> Drivers { get; set; } = new();
        public List<MachineLookupItem> Machines { get; set; } = new();
        public List<LookupItem> Sites { get; set; } = new();
        public List<LookupItem> Customers { get; set; } = new();
    }
}
