using Application.Abstractions.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace Integration.Services
{
    /// <summary>
    /// Opet'in internet sitesinde kullandığı, üyelik istemeyen geçmiş fiyat servisi. Resmî bir API sözleşmesi yoktur;
    /// değişir ya da kapanırsa boş döner ve uygulama etkilenmez (fiyat puantaja elle girilebilir).
    /// İsteklerde yalnızca il kodu ve tarih bulunur.
    /// Servis yalnızca fiyatın DEĞİŞTİĞİ günleri döndürür; aradaki günlere o gün geçerli olan son fiyat yazılır.
    /// </summary>
    public class OpetFuelPriceClient : IFuelPriceClient
    {
        private const string Diesel = "A121", DieselAlternative = "A128", Gasoline = "A100";
        private const int CarryDays = 30;
        private readonly HttpClient _http;
        private readonly ILogger<OpetFuelPriceClient> _logger;

        public OpetFuelPriceClient(HttpClient http, IConfiguration configuration, ILogger<OpetFuelPriceClient> logger)
        {
            _http = http;
            _logger = logger;
            IsEnabled = configuration.GetValue("FuelPrices:Enabled", true);
        }

        public bool IsEnabled { get; }

        public async Task<List<DailyFuelPrice>> GetPricesAsync(int provinceCode, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            if (!IsEnabled) return [];
            try
            {
                // Merkez ilçe: il kodu + 001. Bitiş günü dahil olsun diye bir gün fazlası istenir.
                var url = $"api/fuelprices/prices/archive?DistrictCode={provinceCode:D3}001&StartDate={from.AddDays(-CarryDays):yyyy-MM-dd}T00:00:00.000Z&EndDate={to.AddDays(1):yyyy-MM-dd}T00:00:00.000Z&IncludeAllProducts=true";
                using var response = await _http.GetAsync(url, cancellationToken);
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return []; // aralıkta fiyat değişimi yok
                response.EnsureSuccessStatusCode();
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                if (json.RootElement.ValueKind != JsonValueKind.Array) return [];

                var changes = new List<DailyFuelPrice>();
                foreach (var day in json.RootElement.EnumerateArray())
                {
                    if (!DateOnly.TryParseExact(day.GetProperty("day").GetString()?[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) continue;
                    if (date > to) continue;
                    var prices = day.GetProperty("prices").EnumerateArray()
                        .GroupBy(p => p.GetProperty("productCode").GetString() ?? "").ToDictionary(g => g.Key, g => g.First().GetProperty("amount").GetDecimal());
                    decimal? Price(string code) => prices.TryGetValue(code, out var v) && v is > 0 and < 10000 ? v : null;
                    if ((Price(Diesel) ?? Price(DieselAlternative)) is { } diesel) changes.Add(new DailyFuelPrice(date, diesel, Price(Gasoline)));
                }
                changes.Sort((a, b) => a.Date.CompareTo(b.Date));

                // Bugünün değişikliği servise geç düşebilir: gün içinde yalnızca bugüne ait kayıt varsa yazılır, yoksa akşam işi tamamlar.
                var now = Application.Shared.Time.AppClock.Now;
                var today = DateOnly.FromDateTime(now);
                var result = new List<DailyFuelPrice>();
                for (var day = from; day <= to && day <= today; day = day.AddDays(1))
                {
                    if (changes.LastOrDefault(c => c.Date <= day) is not { } price) continue;
                    if (day == today && price.Date != today && now.Hour < 21) continue;
                    result.Add(price with { Date = day });
                }
                return result;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Mazot fiyatı alınamadı (il {Province}, {From} - {To})", provinceCode, from, to);
                return [];
            }
        }
    }
}
