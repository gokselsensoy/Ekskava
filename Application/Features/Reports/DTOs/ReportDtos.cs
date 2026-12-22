using Application.Features.DriverPayments.DTOs;

namespace Application.Features.Reports.DTOs
{
    public class DriverBalanceDto
    {
        public Guid DriverId { get; set; }
        public string DriverName { get; set; } = default!;
        public string EmploymentType { get; set; } = default!;
        public int DaysWorked { get; set; }
        public decimal Hours { get; set; }
        public decimal OvertimeHours { get; set; }
        public int Trips { get; set; }
        /// <summary>Puantajlardan gelen (saatlik/yevmiye/fazla mesai) kazanç.</summary>
        public decimal WorkEarnings { get; set; }
        /// <summary>Aylık maaşlıların döneme düşen maaş tahakkuku (gün bazında).</summary>
        public decimal SalaryAccrual { get; set; }
        /// <summary>Operatörün cebinden ödediği yakıt/masraf.</summary>
        public decimal Reimbursable { get; set; }
        public decimal Bonus { get; set; }
        public decimal TotalEarned { get; set; }
        public decimal Advance { get; set; }
        public decimal SalaryPaid { get; set; }
        public decimal ReimbursementPaid { get; set; }
        public decimal Deduction { get; set; }
        public decimal TotalPaid { get; set; }
        /// <summary>Dönem başındaki devreden bakiye (+ ise şirket operatöre borçlu).</summary>
        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }
        public int PendingRecords { get; set; }
    }

    public class DriverStatementLineDto
    {
        public Guid WorkLogId { get; set; }
        public DateOnly Date { get; set; }
        public string? MachineName { get; set; }
        public string? SiteName { get; set; }
        public decimal Hours { get; set; }
        public decimal OvertimeHours { get; set; }
        public int? TripCount { get; set; }
        public string PayType { get; set; } = default!;
        public decimal PayRate { get; set; }
        public decimal Cost { get; set; }
        public string Status { get; set; } = default!;
        public bool IsCorrected { get; set; }
    }

    public class ReimbursementLineDto
    {
        public DateOnly Date { get; set; }
        public string Kind { get; set; } = default!;
        public string? Description { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = default!;
    }

    /// <summary>Operatör hakediş ekstresi.</summary>
    public class DriverStatementDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public DriverBalanceDto Balance { get; set; } = default!;
        public List<DriverStatementLineDto> Lines { get; set; } = new();
        public List<ReimbursementLineDto> Reimbursements { get; set; } = new();
        public List<DriverPaymentDto> Payments { get; set; } = new();
    }

    public class PayrollSummaryDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public List<DriverBalanceDto> Drivers { get; set; } = new();
        public DriverBalanceDto Total { get; set; } = default!;
    }

    public class MachineReportItemDto : MachineReportRow
    {
        public decimal RentalCost { get; set; }
        /// <summary>Litre / saat (saatmetre farkı varsa onunla, yoksa girilen saatle).</summary>
        public decimal? LitersPerHour { get; set; }
        public decimal TotalCost { get; set; }
        public decimal Profit { get; set; }
        public decimal? RemainingToService { get; set; }
    }

    public class MachineReportDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public List<MachineReportItemDto> Machines { get; set; } = new();
    }

    public class SiteReportItemDto : SiteReportRow
    {
        public decimal TripBilling { get; set; }
        public decimal TotalBilling { get; set; }
        public decimal TotalCost { get; set; }
        public decimal Profit { get; set; }
    }

    public class SiteReportDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public List<SiteReportItemDto> Sites { get; set; } = new();
    }

    public class SiteStatementLineDto
    {
        public DateOnly Date { get; set; }
        public string? MachineName { get; set; }
        public Domain.Enums.MachineType? MachineType { get; set; }
        public string DriverName { get; set; } = default!;
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
        public decimal Hours { get; set; }
        public int? TripCount { get; set; }
        public decimal? VolumeM3 { get; set; }
        public decimal? BillingHourlyRate { get; set; }
        public decimal BillingAmount { get; set; }
        public string Status { get; set; } = default!;
    }

    public class SiteStatementMachineTotalDto
    {
        public string MachineName { get; set; } = default!;
        public decimal Hours { get; set; }
        public int Trips { get; set; }
        public decimal BillingAmount { get; set; }
    }

    /// <summary>Müşteriye sunulacak şantiye hakedişi (makine/gün bazında saat ve sefer).</summary>
    public class SiteStatementDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public Guid SiteId { get; set; }
        public string SiteName { get; set; } = default!;
        public string? CustomerName { get; set; }
        public decimal? PricePerTrip { get; set; }
        public List<SiteStatementLineDto> Lines { get; set; } = new();
        public List<SiteStatementMachineTotalDto> MachineTotals { get; set; } = new();
        public decimal TotalHours { get; set; }
        public int TotalTrips { get; set; }
        public decimal HourlyBilling { get; set; }
        public decimal TripBilling { get; set; }
        public decimal TotalBilling { get; set; }
        public int PendingRecords { get; set; }
    }
}
