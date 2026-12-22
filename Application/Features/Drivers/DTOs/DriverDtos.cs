namespace Application.Features.Drivers.DTOs
{
    public class DriverListItemDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = default!;
        public string EmploymentType { get; set; } = default!;
        public string? SubcontractorName { get; set; }
        public bool IsActive { get; set; }
        public bool HasAccount { get; set; }
        public Domain.Enums.PayType? CurrentPayType { get; set; }
        public decimal? CurrentRate { get; set; }
        public DateOnly? LicenseExpiryDate { get; set; }
    }

    public class DriverRateDto
    {
        public Guid Id { get; set; }
        public DateOnly EffectiveFrom { get; set; }
        public DateOnly? ValidUntil { get; set; }
        public string PayType { get; set; } = default!;
        public decimal Amount { get; set; }
        public bool OvertimeEnabled { get; set; }
        public decimal? StandardDailyHours { get; set; }
        public decimal? OvertimeHourlyRate { get; set; }
        public string? Note { get; set; }
    }

    public class DriverDetailDto : DriverListItemDto
    {
        public string? LicenseInfo { get; set; }
        public string? Notes { get; set; }
        public Guid? UserId { get; set; }
        /// <summary>Operatörün giriş adı ve e-postası (hesabı varsa).</summary>
        public string? Username { get; set; }
        public string? Email { get; set; }
        public List<DriverRateDto> Rates { get; set; } = new();
    }

    public class DriverRateInput
    {
        public DateOnly EffectiveFrom { get; set; }
        public Domain.Enums.PayType PayType { get; set; }
        public decimal Amount { get; set; }
        /// <summary>Fazla mesai ödenir mi (varsayılan evet).</summary>
        public bool OvertimeEnabled { get; set; } = true;
        /// <summary>Günlük normal çalışma; boşsa şirket ayarı.</summary>
        public decimal? StandardDailyHours { get; set; }
        public decimal? OvertimeHourlyRate { get; set; }
    }
}
