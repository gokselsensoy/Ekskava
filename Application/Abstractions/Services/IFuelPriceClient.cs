namespace Application.Abstractions.Services
{
    public record DailyFuelPrice(DateOnly Date, decimal Diesel, decimal? Gasoline);

    /// <summary>Günlük akaryakıt pompa fiyatlarının dış kaynağı. Sadece il ve tarih gönderilir.</summary>
    public interface IFuelPriceClient
    {
        bool IsEnabled { get; }
        /// <summary>Kaynağa ulaşılamazsa boş liste döner; hata fırlatmaz.</summary>
        Task<List<DailyFuelPrice>> GetPricesAsync(int provinceCode, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    }
}
