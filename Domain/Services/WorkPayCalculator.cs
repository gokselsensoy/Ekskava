using Domain.Enums;
using Domain.ValueObjects;

namespace Domain.Services
{
    public record WorkPayResult(decimal RegularHours, decimal OvertimeHours, decimal Cost);

    /// <summary>
    /// Bir günlük puantajın operatöre maliyetini hesaplayan domain servisi.
    /// </summary>
    public static class WorkPayCalculator
    {
        /// <summary>4857 sayılı İş Kanunu'na göre aylık maaştan saatlik ücrete geçişte kullanılan saat (30 gün x 7,5 saat).</summary>
        public const decimal MonthlyHourDivisor = 225m;

        /// <param name="worked">Saat girilmese de (sefer/m³/kg ile çalışan kamyon) o gün çalışılmış sayılır; yevmiye ödenir.</param>
        public static WorkPayResult Calculate(decimal workedHours, PaySnapshot pay, bool worked = false)
        {
            var regular = Math.Min(workedHours, pay.StandardDailyHours);
            var overtime = Math.Max(0, workedHours - pay.StandardDailyHours);

            decimal cost = pay.PayType switch
            {
                PayType.Hourly => regular * pay.Rate
                                  + overtime * (pay.OvertimeHourlyRate ?? pay.Rate * pay.OvertimeMultiplier),
                PayType.Daily => (worked || workedHours > 0 ? pay.Rate : 0)
                                  + overtime * (pay.OvertimeHourlyRate ?? pay.Rate / pay.StandardDailyHours * pay.OvertimeMultiplier),
                // Aylık maaşın kendisi dönem raporunda eklenir; burada sadece fazla mesai.
                PayType.Monthly => overtime * (pay.OvertimeHourlyRate ?? pay.Rate / MonthlyHourDivisor * pay.OvertimeMultiplier),
                _ => 0
            };

            return new WorkPayResult(Round(regular), Round(overtime), Round(cost));
        }

        public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
