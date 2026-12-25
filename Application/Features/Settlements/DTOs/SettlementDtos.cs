using Application.Features.Reports.DTOs;
using Domain.Enums;

namespace Application.Features.Settlements.DTOs
{
    public class SettlementWorkLine
    {
        public Guid Id { get; set; }
        public Guid DriverId { get; set; }
        public DateOnly Date { get; set; }
        public string? MachineName { get; set; }
        public string? SiteName { get; set; }
        public decimal Hours { get; set; }
        public decimal OvertimeHours { get; set; }
        public string PayType { get; set; } = default!;
        public decimal PayRate { get; set; }
        /// <summary>Kalan (daha önce bu puantaja yapılan kısmi ödemeler düşülmüş).</summary>
        public decimal Amount { get; set; }
        public decimal AlreadyPaid { get; set; }
        /// <summary>Doluysa ücret elle girilmiştir (özel tutar); tarifeye göre çıkan ücret.</summary>
        public decimal? NormalCost { get; set; }
        public bool IsPending { get; set; }
    }

    /// <summary>Operatörün cebinden ödediği yakıt/masraf (RecordType ile ayrılır).</summary>
    public class SettlementReimbursementLine
    {
        public Guid Id { get; set; }
        public Guid DriverId { get; set; }
        public RecordType RecordType { get; set; }
        public DateOnly Date { get; set; }
        /// <summary>Masraf kategorisi; yakıtta null.</summary>
        public string? Category { get; set; }
        public string? Description { get; set; }
        public decimal Amount { get; set; }
        public bool IsPending { get; set; }
    }

    public class SettlementPaymentLine
    {
        public Guid Id { get; set; }
        public Guid DriverId { get; set; }
        public DateOnly Date { get; set; }
        public DriverPaymentType Type { get; set; }
        public decimal Amount { get; set; }
        public string? Description { get; set; }
    }

    public class SettlementItems
    {
        public List<SettlementWorkLine> WorkLogs { get; set; } = new();
        public List<SettlementReimbursementLine> Reimbursements { get; set; } = new();
        public List<SettlementPaymentLine> Payments { get; set; } = new();
    }

    public class CompanyPaidRow
    {
        public Guid DriverId { get; set; }
        public int Count { get; set; }
        public decimal Amount { get; set; }
    }

    /// <summary>Bir operatöre seçilen dönem için ödenecek tutar ve dökümü.</summary>
    public class SettlementDueDto
    {
        public Guid DriverId { get; set; }
        public string DriverName { get; set; } = default!;
        public string EmploymentType { get; set; } = default!;
        /// <summary>Kapatılacak dönem (öncekiler dahil edilirse başlangıç geriye uzar).</summary>
        public DateOnly PeriodFrom { get; set; }
        public DateOnly PeriodTo { get; set; }

        public int WorkLogCount { get; set; }
        public int WorkDays { get; set; }
        public decimal WorkHours { get; set; }
        public decimal WorkAmount { get; set; }
        public decimal SalaryAmount { get; set; }
        public decimal ReimbursementAmount { get; set; }
        public decimal BonusAmount { get; set; }
        public decimal DeductedAmount { get; set; }
        /// <summary>Ödenecek net tutar (negatifse avans fazlası).</summary>
        public decimal NetAmount { get; set; }

        public bool HasOpenItems { get; set; }
        public int PendingCount { get; set; }
        public int MissingRateCount { get; set; }

        /// <summary>Dönemden önce kalmış, kapatılmamış kalemler var mı ve net tutarı.</summary>
        public bool HasPrevious { get; set; }
        public decimal PreviousNet { get; set; }
        public bool IncludesPrevious { get; set; }
        /// <summary>Dönemden sonra verilmiş, henüz düşülmemiş avans/ödemeler.</summary>
        public decimal LaterDeductions { get; set; }
        public bool IncludesLater { get; set; }

        /// <summary>Operatörün girdiği ama şirketin ödediği yakıt/masraf: bilgi amaçlı, hesaba katılmaz.</summary>
        public int CompanyPaidCount { get; set; }
        public decimal CompanyPaidAmount { get; set; }

        /// <summary>Bu dönemle kesişen, daha önce yapılmış hesap kapatmalar.</summary>
        public decimal AlreadyPaidAmount { get; set; }
        public DateOnly? LastPaidDate { get; set; }
        /// <summary>Dönemin puantajlarına tek tek yapılmış ödemeler (tutara dahil değildir, zaten düşülmüştür).</summary>
        public decimal DirectPaidAmount { get; set; }

        public SettlementItems Items { get; set; } = new();
    }

    public class SettlementDueListDto
    {
        public decimal TotalDue { get; set; }
        public int DueDriverCount { get; set; }
        public decimal TotalAlreadyPaid { get; set; }
        public List<SettlementDueDto> Drivers { get; set; } = new();
    }

    public class SettlementDto
    {
        public Guid Id { get; set; }
        public Guid DriverId { get; set; }
        public string DriverName { get; set; } = default!;
        public DateOnly PeriodFrom { get; set; }
        public DateOnly PeriodTo { get; set; }
        public DateOnly PaidDate { get; set; }
        public string Method { get; set; } = default!;
        public int WorkLogCount { get; set; }
        public int WorkDays { get; set; }
        public decimal WorkHours { get; set; }
        public decimal WorkAmount { get; set; }
        public decimal SalaryAmount { get; set; }
        public decimal ReimbursementAmount { get; set; }
        public decimal BonusAmount { get; set; }
        public decimal DeductedAmount { get; set; }
        public decimal ExtraAmount { get; set; }
        public string? ExtraReason { get; set; }
        public decimal PaidAmount { get; set; }
        public string? Note { get; set; }
        /// <summary>Sadece detayda dolu.</summary>
        public SettlementItems? Items { get; set; }
    }

    /// <summary>Kime ne kadar ödendi: ödeme tarihine göre operatör toplamı.</summary>
    public class DriverPaidRow
    {
        public Guid DriverId { get; set; }
        public string DriverName { get; set; } = default!;
        /// <summary>Hesap kapatmalarda ele geçen tutar (ek ödeme dahil).</summary>
        public decimal SettlementAmount { get; set; }
        /// <summary>SettlementAmount içindeki ek ödemeler.</summary>
        public decimal ExtraAmount { get; set; }
        /// <summary>Ayrıca verilen avans ve ödemeler.</summary>
        public decimal OtherAmount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class SettlementReportDto
    {
        public decimal TotalAmount { get; set; }
        public decimal SettlementAmount { get; set; }
        public decimal ExtraAmount { get; set; }
        public decimal OtherAmount { get; set; }
        public List<DriverPaidRow> Drivers { get; set; } = new();
        public List<SettlementDto> Settlements { get; set; } = new();
    }

    /// <summary>Hesaplamanın ham verisi.</summary>
    public class SettlementSource
    {
        public List<DriverInfoRow> Drivers { get; set; } = new();
        public List<DriverRateRow> Rates { get; set; } = new();
        public SettlementItems Open { get; set; } = new();
        public List<SettlementDto> Settlements { get; set; } = new();
        public List<CompanyPaidRow> CompanyPaid { get; set; } = new();
        public List<CompanyPaidRow> DirectPaid { get; set; } = new();
    }
}
