using FluentValidation;

namespace Application.Features.WorkLogs.DTOs
{
    public class WorkLogInputValidator<T> : AbstractValidator<T> where T : WorkLogInput
    {
        public WorkLogInputValidator()
        {
            RuleFor(x => x.WorkDate).NotEmpty().WithMessage("Tarih gereklidir.");
            // Saatin zorunlu olup olmadığı fatura birimine bağlıdır (kamyonda sefer/m³/kg yeterli); WorkLog içinde denetlenir.
            RuleFor(x => x.WorkedHours).InclusiveBetween(0.25m, 24).When(x => x.WorkedHours.HasValue).WithMessage("Çalışma saati 0,25 ile 24 arasında olmalıdır.");
            RuleFor(x => x.BreakMinutes).InclusiveBetween(0, 600);
            RuleFor(x => x.TripCount).InclusiveBetween(0, 500).When(x => x.TripCount.HasValue);
            RuleFor(x => x.VolumeM3).GreaterThanOrEqualTo(0).When(x => x.VolumeM3.HasValue);
            RuleFor(x => x.WeightKg).InclusiveBetween(0, 10_000_000).When(x => x.WeightKg.HasValue).WithMessage("Ağırlık geçersiz.");
            RuleFor(x => x.MeterEnd).GreaterThanOrEqualTo(x => x.MeterStart).When(x => x.MeterStart.HasValue && x.MeterEnd.HasValue)
                .WithMessage("Saatmetre bitiş değeri başlangıçtan küçük olamaz.");
            RuleFor(x => x.BillingUnit).IsInEnum().When(x => x.BillingUnit.HasValue);
            When(x => x is ICustomAmountsInput { UseCustomAmounts: true }, () =>
            {
                RuleFor(x => x).Must(x => x is ICustomAmountsInput c && (c.CustomBillingAmount.HasValue || c.CustomDriverCost.HasValue))
                    .WithName("CustomAmounts").WithMessage("Farklı tutarı müşteri veya operatör için yazın.");
                RuleFor(x => x).Must(x => x is ICustomAmountsInput c && c.CustomBillingAmount is null or (>= 0 and < 1_000_000_000) && c.CustomDriverCost is null or (>= 0 and < 1_000_000_000))
                    .WithName("CustomAmounts").WithMessage("Farklı tutar geçersiz.");
            });
            RuleFor(x => x.Notes).MaximumLength(1000);
            RuleFor(x => x.ExternalMachine).MaximumLength(150);
            RuleFor(x => x).Must(x => !(x.MachineId.HasValue && !string.IsNullOrWhiteSpace(x.ExternalMachine)))
                .WithName("ExternalMachine").WithMessage("Şirket makinesi ve dış makine aynı anda seçilemez.");
        }
    }
}
