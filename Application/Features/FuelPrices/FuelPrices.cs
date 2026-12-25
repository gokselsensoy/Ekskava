using Application.Abstractions.Services;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace Application.Features.FuelPrices
{
    /// <summary>
    /// Puantaja çalışma gününün mazot fiyatını yazar. Fiyat elde yoksa puantaj BEKLETİLMEZ:
    /// kayıt hemen tamamlanır, fiyat arka planda alınıp sonradan işlenir.
    /// </summary>
    public class DieselPriceService
    {
        private readonly IFuelPriceRepository _repository;
        private readonly IFuelPriceClient _client;
        private readonly IBackgroundJobClient _jobs;
        private readonly ILogger<DieselPriceService> _logger;

        public DieselPriceService(IFuelPriceRepository repository, IFuelPriceClient client, IBackgroundJobClient jobs, ILogger<DieselPriceService> logger)
        {
            _repository = repository;
            _client = client;
            _jobs = jobs;
            _logger = logger;
        }

        public async Task ApplyAsync(WorkLog log, int provinceCode, CancellationToken ct)
        {
            if (log.DieselPrice.HasValue) return;
            if (await _repository.GetDieselAsync(provinceCode, log.WorkDate, ct) is { } price)
            {
                log.SetDieselPrice(price);
                return;
            }
            if (!_client.IsEnabled) return;
            try
            {
                var date = log.WorkDate;
                // Kaydın transaction'ı tamamlansın diye kısa gecikmeyle çalışır.
                _jobs.Schedule<FuelPriceJob>(j => j.FillAsync(date), TimeSpan.FromSeconds(5));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Mazot fiyatı işi sıraya alınamadı; günlük iş tamamlayacak.");
            }
        }
    }

    /// <summary>Fiyatı eksik puantajların günlerini dış kaynaktan tamamlar (tüm şirketler).</summary>
    public class FuelPriceJob
    {
        private const int LookbackDays = 365, ChunkDays = 60;
        private readonly IFuelPriceRepository _repository;
        private readonly IFuelPriceClient _client;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<FuelPriceJob> _logger;

        public FuelPriceJob(IFuelPriceRepository repository, IFuelPriceClient client, IUnitOfWork unitOfWork, ILogger<FuelPriceJob> logger)
        {
            _repository = repository;
            _client = client;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        [DisableConcurrentExecution(120)]
        [AutomaticRetry(Attempts = 2)]
        public async Task FillAsync(DateOnly? onlyDate)
        {
            var ct = CancellationToken.None;
            if (_client.IsEnabled)
            {
                var today = Shared.Time.AppClock.Today;
                var missing = await _repository.GetMissingDaysAsync(onlyDate ?? today.AddDays(-LookbackDays), onlyDate ?? today, ct);
                var added = 0;
                foreach (var province in missing.GroupBy(x => x.ProvinceCode))
                {
                    var days = province.Select(x => x.Date).Distinct().OrderBy(x => x).ToList();
                    for (var i = 0; i < days.Count;)
                    {
                        var start = days[i];
                        var chunk = days.Skip(i).TakeWhile(d => d.DayNumber - start.DayNumber < ChunkDays).ToHashSet();
                        i += chunk.Count;
                        var prices = await _client.GetPricesAsync(province.Key, start, chunk.Max(), ct);
                        foreach (var p in prices.Where(p => chunk.Contains(p.Date)).DistinctBy(p => p.Date))
                        {
                            _repository.Add(FuelPrice.Create(p.Date, province.Key, p.Diesel, p.Gasoline));
                            added++;
                        }
                    }
                }
                await _unitOfWork.SaveChangesAsync(ct);
                if (onlyDate is null) added += await RefreshLatestAsync(today, ct);
                if (added > 0) _logger.LogInformation("Mazot fiyatı alınan gün: {Count}", added);
            }
            await _repository.FillWorkLogsAsync(ct);
        }

        /// <summary>
        /// Dün ve bugünün fiyatını hazır tutar: puantaj girilirken fiyat hemen yazılır.
        /// Zam/indirim kaynağa geç düştüyse kayıtlı fiyatı ve ondan yazılan puantajları düzeltir.
        /// </summary>
        private async Task<int> RefreshLatestAsync(DateOnly today, CancellationToken ct)
        {
            var from = today.AddDays(-1);
            var known = (await _repository.GetRecentAsync(from, ct)).ToDictionary(p => (p.ProvinceCode, p.Date));
            var changed = 0;
            foreach (var province in await _repository.GetProvincesAsync(ct))
                foreach (var p in (await _client.GetPricesAsync(province, from, today, ct)).DistinctBy(p => p.Date))
                {
                    if (!known.TryGetValue((province, p.Date), out var old)) _repository.Add(FuelPrice.Create(p.Date, province, p.Diesel, p.Gasoline));
                    else if (old.Diesel != p.Diesel)
                    {
                        await _repository.ReplaceInWorkLogsAsync(province, p.Date, old.Diesel, p.Diesel, ct);
                        old.Update(p.Diesel, p.Gasoline);
                    }
                    else continue;
                    changed++;
                }
            await _unitOfWork.SaveChangesAsync(ct);
            return changed;
        }
    }
}
