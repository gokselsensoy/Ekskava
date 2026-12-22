using Application.Abstractions.Messaging;
using Domain.Enums;
using FluentValidation;

namespace Application.Features.Settlements.Commands.CreateSettlement
{
    public class CreateSettlementCommand : ICommand<Guid>
    {
        public Guid DriverId { get; set; }
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public bool? IncludePrevious { get; set; }
        public bool IncludeLater { get; set; }
        /// <summary>Ekranda görülen net tutar. Bu sırada kayıtlar değiştiyse ödeme reddedilir.</summary>
        public decimal ExpectedNetAmount { get; set; }
        public decimal ExtraAmount { get; set; }
        public string? ExtraReason { get; set; }
        public DateOnly PaidDate { get; set; }
        public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
        public string? Note { get; set; }
    }

    public class CreateSettlementCommandValidator : AbstractValidator<CreateSettlementCommand>
    {
        public CreateSettlementCommandValidator()
        {
            RuleFor(x => x.DriverId).NotEmpty().WithMessage("Operatör seçilmelidir.");
            RuleFor(x => x.From).NotEmpty();
            RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
            RuleFor(x => x).Must(x => x.To.DayNumber - x.From.DayNumber <= 3660).WithName("To").WithMessage("Tarih aralığı en fazla 10 yıl olabilir.");
            RuleFor(x => x.PaidDate).NotEmpty().WithMessage("Ödeme tarihi gereklidir.");
            RuleFor(x => x.Method).IsInEnum();
            RuleFor(x => x.ExtraAmount).GreaterThanOrEqualTo(0).WithMessage("Ek ödeme negatif olamaz.");
            RuleFor(x => x.ExtraReason).NotEmpty().When(x => x.ExtraAmount > 0).WithMessage("Ek ödemenin sebebini yazın.");
            RuleFor(x => x.ExtraReason).MaximumLength(300);
            RuleFor(x => x.Note).MaximumLength(500);
        }
    }
}
