using Application.Features.CustomerPayments.DTOs;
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
        public decimal? VolumeM3 { get; set; }
        public decimal? WeightKg { get; set; }
        public string PayType { get; set; } = default!;
        public decimal PayRate { get; set; }
        public decimal Cost { get; set; }
        /// <summary>Doluysa ücret elle girilmiştir (özel tutar); tarifeye göre çıkan ücret.</summary>
        public decimal? NormalCost { get; set; }
        /// <summary>Bu puantaj için ödenen (hesap kapatma dahil).</summary>
        public decimal PaidAmount { get; set; }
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

    /// <summary>Puantaj dökümü: makine, şantiye, müşteri, ücret, fatura ve ödeme bilgisi bir arada (yalnızca yönetici).</summary>
    public class WorkLineDto
    {
        public Guid Id { get; set; }
        public DateOnly Date { get; set; }
        public Guid DriverId { get; set; }
        public string DriverName { get; set; } = default!;
        public Guid? MachineId { get; set; }
        public string? MachineName { get; set; }
        public string? MachineType { get; set; }
        public Guid? SiteId { get; set; }
        public string? SiteName { get; set; }
        public Guid? CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
        public decimal Hours { get; set; }
        public decimal OvertimeHours { get; set; }
        public int? TripCount { get; set; }
        public decimal? VolumeM3 { get; set; }
        public decimal? WeightKg { get; set; }
        public string BillingUnit { get; set; } = default!;
        public decimal? UnitPrice { get; set; }
        public decimal BillingAmount { get; set; }
        /// <summary>Doluysa tutar elle girilmiştir (özel tutar); birim fiyata göre çıkan tutar.</summary>
        public decimal? NormalBillingAmount { get; set; }
        public decimal? DieselPrice { get; set; }
        public string PayType { get; set; } = default!;
        public decimal PayRate { get; set; }
        public decimal Cost { get; set; }
        /// <summary>Doluysa ücret elle girilmiştir (özel tutar); tarifeye göre çıkan ücret.</summary>
        public decimal? NormalCost { get; set; }
        public decimal PaidAmount { get; set; }
        public string Status { get; set; } = default!;
        public string? Notes { get; set; }
        public decimal Quantity => BillingUnit switch
        {
            "Trip" => TripCount ?? 0, "CubicMeter" => VolumeM3 ?? 0, "Kilogram" => WeightKg ?? 0, _ => Hours
        };
    }

    public class WorkLineFilter
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public Guid? DriverId { get; set; }
        public Guid? MachineId { get; set; }
        public Guid? SiteId { get; set; }
        public Guid? CustomerId { get; set; }
        public bool OnlyApproved { get; set; }
    }

    public class FuelLineDto
    {
        public DateOnly Date { get; set; }
        public string MachineName { get; set; } = default!;
        public string? DriverName { get; set; }
        public string? SiteName { get; set; }
        public string FuelType { get; set; } = default!;
        public decimal Liters { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = default!;
        public string? Station { get; set; }
        public string Status { get; set; } = default!;
    }

    public class ExpenseLineDto
    {
        public DateOnly Date { get; set; }
        public string Category { get; set; } = default!;
        public string? DriverName { get; set; }
        public string? MachineName { get; set; }
        public string? SiteName { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = default!;
        public string? Description { get; set; }
        public string Status { get; set; } = default!;
    }

    public class MaintenanceLineDto
    {
        public DateOnly Date { get; set; }
        public string MachineName { get; set; } = default!;
        public string Type { get; set; } = default!;
        public decimal Cost { get; set; }
        public string? PerformedBy { get; set; }
        public string? Description { get; set; }
    }

    public class CustomerMoneyRow
    {
        /// <summary>null: şantiyesi/müşterisi belirtilmemiş işler.</summary>
        public Guid? CustomerId { get; set; }
        public Guid? SiteId { get; set; }
        public decimal Amount { get; set; }
        /// <summary>Ödemelerde: Amount içindeki peşinat.</summary>
        public decimal AdvanceAmount { get; set; }
    }

    public class CustomerBalanceDto
    {
        public Guid? CustomerId { get; set; }
        public string CustomerName { get; set; } = default!;
        public decimal OpeningBalance { get; set; }
        public decimal Billed { get; set; }
        public decimal AdvanceReceived { get; set; }
        public decimal PaymentReceived { get; set; }
        public decimal ClosingBalance { get; set; }
    }

    public class CustomerBalancesDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public List<CustomerBalanceDto> Customers { get; set; } = new();
        public CustomerBalanceDto Total { get; set; } = default!;
        /// <summary>Borçlu müşterilerin toplam borcu.</summary>
        public decimal Receivable { get; set; }
        /// <summary>İşi peşinatını geçmemiş müşterilerin şirketteki parası.</summary>
        public decimal Prepaid { get; set; }
    }

    public class AmountByKeyDto
    {
        public string Key { get; set; } = default!;
        public int Count { get; set; }
        public decimal Amount { get; set; }
    }

    /// <summary>Şirket geneli: ciro, giderler, kâr, kasa ve alacak/borç.</summary>
    public class OverviewDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }

        // Ciro (yapılan işin müşteri tutarı)
        public decimal Billing { get; set; }
        public decimal HourlyBilling { get; set; }
        public decimal TripBilling { get; set; }
        public decimal VolumeBilling { get; set; }
        public decimal WeightBilling { get; set; }
        public int WorkLogCount { get; set; }
        public decimal Hours { get; set; }

        // Giderler
        public decimal DriverWork { get; set; }
        public decimal DriverSalary { get; set; }
        public decimal DriverBonus { get; set; }
        public decimal DriverDeduction { get; set; }
        public decimal DriverCost { get; set; }
        public decimal FuelLiters { get; set; }
        public decimal FuelAmount { get; set; }
        public List<AmountByKeyDto> FuelByMethod { get; set; } = new();
        public decimal ExpenseAmount { get; set; }
        public List<AmountByKeyDto> ExpensesByCategory { get; set; } = new();
        public List<AmountByKeyDto> ExpensesByMethod { get; set; } = new();
        public decimal MaintenanceCost { get; set; }
        public decimal RentalCost { get; set; }
        public decimal TotalCost { get; set; }
        public decimal NetProfit { get; set; }

        // Kasa (gerçekten giren/çıkan para)
        public decimal CustomerReceived { get; set; }
        public decimal CustomerAdvance { get; set; }
        public decimal DriverPaid { get; set; }
        public decimal CompanyPaidFuel { get; set; }
        public decimal CompanyPaidExpense { get; set; }
        public decimal CashOut { get; set; }
        public decimal NetCash { get; set; }

        // Dönem sonu itibarıyla
        public decimal CustomerReceivable { get; set; }
        public decimal CustomerPrepaid { get; set; }
        public decimal DriverOwed { get; set; }

        // Eksik kalmış olabilecekler
        public int UnpricedWorkLogs { get; set; }
        public int WorkLogsWithoutCustomer { get; set; }
        public int PendingWorkLogs { get; set; }
        public List<CustomerBalanceDto> Customers { get; set; } = new();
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
        public string? SiteName { get; set; }
        public string? MachineName { get; set; }
        public string? MachineType { get; set; }
        public string DriverName { get; set; } = default!;
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
        public decimal Hours { get; set; }
        public int? TripCount { get; set; }
        public decimal? VolumeM3 { get; set; }
        public decimal? WeightKg { get; set; }
        public string BillingUnit { get; set; } = default!;
        /// <summary>Faturaya esas miktar (saat / sefer / m³ / kg).</summary>
        public decimal Quantity { get; set; }
        /// <summary>Birim fiyat.</summary>
        public decimal? BillingHourlyRate { get; set; }
        public decimal? DieselPrice { get; set; }
        public decimal BillingAmount { get; set; }
        /// <summary>Tutar bu işe özel girildi. Döküm müşteriye verildiği için normal tutar ve onu ele veren birim fiyat bilerek dönmez.</summary>
        public bool IsCustomAmount { get; set; }
        public string Status { get; set; } = default!;
    }

    public class SiteStatementMachineTotalDto
    {
        public string MachineName { get; set; } = default!;
        public decimal Hours { get; set; }
        public int Trips { get; set; }
        public decimal VolumeM3 { get; set; }
        public decimal WeightKg { get; set; }
        public decimal BillingAmount { get; set; }
    }

    public class StatementSiteTotalDto
    {
        public string SiteName { get; set; } = default!;
        public decimal Hours { get; set; }
        public int Trips { get; set; }
        public decimal VolumeM3 { get; set; }
        public decimal WeightKg { get; set; }
        public decimal BillingAmount { get; set; }
    }

    /// <summary>Müşteriye sunulacak hakediş: tek şantiye (SiteId dolu) veya müşterinin tüm şantiyeleri.</summary>
    public class SiteStatementDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public Guid? SiteId { get; set; }
        public string? SiteName { get; set; }
        public Guid? CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public decimal? PricePerTrip { get; set; }
        public List<SiteStatementLineDto> Lines { get; set; } = new();
        public List<SiteStatementMachineTotalDto> MachineTotals { get; set; } = new();
        public decimal TotalHours { get; set; }
        public int TotalTrips { get; set; }
        public decimal HourlyBilling { get; set; }
        public decimal TripBilling { get; set; }
        public decimal TotalVolumeM3 { get; set; }
        public decimal TotalWeightKg { get; set; }
        public decimal TotalBilling { get; set; }
        public int PendingRecords { get; set; }
        public List<StatementSiteTotalDto> SiteTotals { get; set; } = new();

        // --- Ödeme durumu ---
        public List<CustomerPaymentDto> Payments { get; set; } = new();
        /// <summary>Dönem öncesinden kalan (+ müşteri borçlu, - müşterinin önden verdiği para).</summary>
        public decimal OpeningBalance { get; set; }
        /// <summary>Dönemde alınan peşinat.</summary>
        public decimal AdvanceReceived { get; set; }
        /// <summary>Dönemde alınan diğer ödemeler.</summary>
        public decimal PaymentReceived { get; set; }
        /// <summary>Dönem sonunda kalan (+ müşteri borçlu, - müşteri alacaklı).</summary>
        public decimal ClosingBalance { get; set; }
        /// <summary>Tek şantiye dökümünde: müşterinin şantiye belirtmeden yaptığı, bu hesaba katılmayan ödemeler (dönem sonuna kadar).</summary>
        public decimal UnassignedPayments { get; set; }
    }
}
