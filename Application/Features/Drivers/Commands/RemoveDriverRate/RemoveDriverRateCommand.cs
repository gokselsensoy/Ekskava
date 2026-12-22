using Application.Abstractions.Messaging;

namespace Application.Features.Drivers.Commands.RemoveDriverRate
{
    /// <summary>Hatalı girilmiş ücret tanımını siler. Mevcut puantajların snapshot'ları değişmez.</summary>
    public class RemoveDriverRateCommand : ICommand
    {
        public Guid DriverId { get; set; }
        public Guid RateId { get; set; }
    }
}
