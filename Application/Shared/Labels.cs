using Domain.Enums;

namespace Application.Shared
{
    /// <summary>Bildirim ve uyarı mesajlarında kullanılan Türkçe etiketler.</summary>
    public static class Labels
    {
        public static string Of(AlertMetric m) => m switch
        {
            AlertMetric.WorkLogHours => "Çalışma saati",
            AlertMetric.WorkLogMeterDifference => "Saatmetre sapması",
            AlertMetric.WorkLogTripCount => "Sefer sayısı",
            AlertMetric.FuelLiters => "Yakıt litresi",
            AlertMetric.FuelAmount => "Yakıt tutarı",
            AlertMetric.FuelUnitPrice => "Yakıt birim fiyatı",
            AlertMetric.ExpenseAmount => "Masraf tutarı",
            _ => m.ToString()
        };

        public static string Unit(AlertMetric m) => m switch
        {
            AlertMetric.WorkLogHours or AlertMetric.WorkLogMeterDifference => "saat",
            AlertMetric.WorkLogTripCount => "sefer",
            AlertMetric.FuelLiters => "L",
            _ => "TL"
        };

        public static string Of(RecordType t) => t switch
        {
            RecordType.WorkLog => "Puantaj",
            RecordType.FuelEntry => "Yakıt",
            RecordType.Expense => "Masraf",
            _ => t.ToString()
        };
    }
}
