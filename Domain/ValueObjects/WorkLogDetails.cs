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
        string? ExternalMachine = null);
}
