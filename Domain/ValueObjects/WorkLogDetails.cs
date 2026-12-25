namespace Domain.ValueObjects
{
    /// <summary>Puantaj girişinde/düzeltmesinde kullanılan alanlar.</summary>
    public record WorkLogDetails(
        Guid? MachineId,
        Guid? SiteId,
        DateOnly WorkDate,
        TimeOnly? StartTime,
        TimeOnly? EndTime,
        int BreakMinutes,
        decimal? WorkedHours,
        decimal? MeterStart,
        decimal? MeterEnd,
        int? TripCount,
        decimal? VolumeM3,
        string? Notes,
        /// <summary>Dışarıdan operatörün kendi getirdiği makine (şirket makinesi değil). MachineId ile birlikte verilemez.</summary>
        string? ExternalMachine = null,
        decimal? WeightKg = null);

    /// <summary>Müşteriye fatura koşulu: birim ve birim fiyat (kayıt anında puantaja kopyalanır).</summary>
    public record BillingTerms(Domain.Enums.BillingUnit Unit, decimal? UnitPrice);

    /// <summary>Patronun bu iş için elle belirlediği TOPLAM tutarlar. Null olan taraf normal hesaplanır.</summary>
    public record CustomAmounts(decimal? Billing, decimal? DriverCost)
    {
        public static readonly CustomAmounts None = new(null, null);
    }
}
