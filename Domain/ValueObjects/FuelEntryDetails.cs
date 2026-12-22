using Domain.Enums;

namespace Domain.ValueObjects
{
    public record FuelEntryDetails(
        Guid MachineId,
        Guid? SiteId,
        DateOnly Date,
        FuelType FuelType,
        decimal Liters,
        decimal? UnitPrice,
        decimal? TotalAmount,
        decimal? MeterReading,
        string? Station,
        PaymentMethod PaymentMethod,
        string? ReceiptNumber,
        string? Notes);
}
