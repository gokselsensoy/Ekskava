using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.Features.Drivers.Commands.AddDriverRate
{
    public class AddDriverRateCommand : ICommand<int>
    {
        public Guid DriverId { get; set; }
        public DateOnly EffectiveFrom { get; set; }
        public PayType PayType { get; set; }
        public decimal Amount { get; set; }
        public bool OvertimeEnabled { get; set; } = true;
        public decimal? StandardDailyHours { get; set; }
        public decimal? OvertimeHourlyRate { get; set; }
        public string? Note { get; set; }
        /// <summary>
        /// Varsayılan false: geçmiş kayıtlar ESKİ ücretle kalır.
        /// true ise yürürlük tarihinden itibaren (bir sonraki ücrete kadar) olan puantajlar yeni ücretle yeniden hesaplanır
        /// ve her biri için değişiklik geçmişi yazılır.
        /// </summary>
        public bool ApplyToExistingRecords { get; set; }
    }
}
