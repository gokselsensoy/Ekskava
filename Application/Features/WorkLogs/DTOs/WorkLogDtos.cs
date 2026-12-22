using Domain.ValueObjects;

namespace Application.Features.WorkLogs.DTOs
{
    public abstract class WorkLogInput
    {
        public Guid? MachineId { get; set; }
        /// <summary>Dışarıdan operatörün kendi makinesi (MachineId boş olmalı).</summary>
        public string? ExternalMachine { get; set; }
        public Guid? SiteId { get; set; }
        public DateOnly WorkDate { get; set; }
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
        public int BreakMinutes { get; set; }
        /// <summary>Başlangıç/bitiş girilmezse doğrudan saat girilebilir.</summary>
        public decimal? WorkedHours { get; set; }
        public decimal? MeterStart { get; set; }
        public decimal? MeterEnd { get; set; }
        public int? TripCount { get; set; }
        public decimal? VolumeM3 { get; set; }
        public string? Notes { get; set; }

        public WorkLogDetails ToDetails() => new(MachineId, SiteId, WorkDate, StartTime, EndTime, BreakMinutes,
            WorkedHours, MeterStart, MeterEnd, TripCount, VolumeM3, Notes, ExternalMachine);
    }

    public class WorkLogDto
    {
        public Guid Id { get; set; }
        public Guid DriverId { get; set; }
        public string DriverName { get; set; } = default!;
        public Guid? MachineId { get; set; }
        public string? MachineName { get; set; }
        public string? ExternalMachine { get; set; }
        public Guid? SiteId { get; set; }
        public string? SiteName { get; set; }
        public DateOnly WorkDate { get; set; }
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
        public int BreakMinutes { get; set; }
        public decimal WorkedHours { get; set; }
        public decimal ReportedWorkedHours { get; set; }
        public decimal? MeterStart { get; set; }
        public decimal? MeterEnd { get; set; }
        public int? TripCount { get; set; }
        public decimal? VolumeM3 { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = default!;
        public bool IsCorrected { get; set; }
        public string PayType { get; set; } = default!;
        public decimal? PayRate { get; set; }
        public decimal RegularHours { get; set; }
        public decimal OvertimeHours { get; set; }
        public decimal? DriverCost { get; set; }
        public decimal? BillingHourlyRate { get; set; }
        public decimal? BillingAmount { get; set; }
        /// <summary>Operatöre ödendi mi? (kazanç gizliyse operatöre null döner)</summary>
        public bool? IsPaid { get; set; }
        public int OpenAlertCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class WorkLogSummaryDto
    {
        public int Count { get; set; }
        public int DayCount { get; set; }
        public decimal TotalHours { get; set; }
        public decimal OvertimeHours { get; set; }
        public decimal? DriverCost { get; set; }
        /// <summary>Operatöre henüz ödenmemiş kısım.</summary>
        public decimal? UnpaidCost { get; set; }
        public decimal? BillingAmount { get; set; }
        public int Trips { get; set; }
        public decimal VolumeM3 { get; set; }
        public int PendingCount { get; set; }
    }
}
