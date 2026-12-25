using Application.Abstractions.Messaging;
using Application.Features.WorkLogs.DTOs;
using Domain.Enums;
using FluentValidation;

namespace Application.Features.WorkLogs.Commands.CorrectWorkLog
{
    /// <summary>
    /// Sahibi/yöneticinin puantajı düzeltmesi (ör. 2 saat çalışmış ama 10 saat girmiş).
    /// Her düzeltme gerekçesiyle birlikte değişiklik geçmişine yazılır; operatörün ilk beyanı saklanır.
    /// </summary>
    public class CorrectWorkLogCommand : WorkLogInput, ICommand, ICustomAmountsInput
    {
        public Guid Id { get; set; }
        public Guid DriverId { get; set; }
        public string Reason { get; set; } = default!;

        /// <summary>Bu kayıt için ücreti elle belirle.</summary>
        public bool OverridePay { get; set; }
        public PayType? PayType { get; set; }
        public decimal? PayRate { get; set; }
        public decimal? OvertimeHourlyRate { get; set; }

        /// <summary>Ücreti, kaydın (yeni) tarihindeki ücret tablosundan yeniden al.</summary>
        public bool RecalculatePayFromRates { get; set; }

        /// <summary>Verilmezse kayıttaki birim fiyat korunur (makine, şantiye veya birim değiştiyse tanımlı fiyat alınır).</summary>
        public decimal? BillingHourlyRate { get; set; }
        public bool ClearBillingRate { get; set; }
        public bool? UseCustomAmounts { get; set; }
        public decimal? CustomBillingAmount { get; set; }
        public decimal? CustomDriverCost { get; set; }
        /// <summary>O günün mazot fiyatını elle gir (otomatik fiyat alınamadıysa).</summary>
        public decimal? DieselPrice { get; set; }
        /// <summary>Düzeltmeyle birlikte onayla.</summary>
        public bool Approve { get; set; }
    }

    public class CorrectWorkLogCommandValidator : WorkLogInputValidator<CorrectWorkLogCommand>
    {
        public CorrectWorkLogCommandValidator()
        {
            RuleFor(x => x.DriverId).NotEmpty().WithMessage("Operatör seçilmelidir.");
            RuleFor(x => x.Reason).NotEmpty().MaximumLength(500).WithMessage("Düzeltme gerekçesi yazılmalıdır.");
            RuleFor(x => x.PayType).NotNull().When(x => x.OverridePay).WithMessage("Ücret tipi seçilmelidir.");
            RuleFor(x => x.PayRate).NotNull().GreaterThanOrEqualTo(0).When(x => x.OverridePay).WithMessage("Ücret girilmelidir.");
            RuleFor(x => x.DieselPrice).InclusiveBetween(0.01m, 10000).When(x => x.DieselPrice.HasValue).WithMessage("Mazot fiyatı geçersiz.");
            RuleFor(x => x.BillingHourlyRate).GreaterThanOrEqualTo(0).When(x => x.BillingHourlyRate.HasValue);
        }
    }
}
