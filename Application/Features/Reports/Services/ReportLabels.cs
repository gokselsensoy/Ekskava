namespace Application.Features.Reports.Services
{
    /// <summary>Excel çıktısındaki Türkçe karşılıklar (arayüzdeki etiketlerle aynı).</summary>
    internal static class ReportLabels
    {
        private static readonly System.Globalization.NumberFormatInfo Tr = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = "." };
        private static readonly Dictionary<string, string> Methods = new()
        {
            ["CompanyCard"] = "Şirket kartı", ["StationAccount"] = "İstasyon cari hesap", ["Cash"] = "Nakit (kasadan)",
            ["PaidByDriver"] = "Operatör kendi cebinden", ["BankTransfer"] = "Havale/EFT"
        };
        private static readonly Dictionary<string, string> Categories = new()
        {
            ["Repair"] = "Tamir", ["Parts"] = "Yedek parça", ["Tire"] = "Lastik", ["DumpFee"] = "Döküm sahası ücreti", ["Toll"] = "Köprü/otoyol",
            ["Transport"] = "Nakliye (lowbed)", ["Food"] = "Yemek", ["Rental"] = "Kira", ["Permit"] = "İzin/belge", ["Insurance"] = "Sigorta", ["Other"] = "Diğer"
        };
        private static readonly Dictionary<string, string> Others = new()
        {
            ["Hour"] = "Saat", ["Trip"] = "Sefer", ["CubicMeter"] = "m³", ["Kilogram"] = "kg",
            ["Undefined"] = "Tanımsız", ["Hourly"] = "Saatlik", ["Daily"] = "Günlük (yevmiye)", ["Monthly"] = "Aylık maaş",
            ["Pending"] = "Onay bekliyor", ["Approved"] = "Onaylandı",
            ["Diesel"] = "Motorin", ["Gasoline"] = "Benzin", ["AdBlue"] = "AdBlue",
            ["Employee"] = "Kadrolu", ["Subcontractor"] = "Dışarıdan", ["Fuel"] = "Yakıt", ["FuelEntry"] = "Yakıt", ["Expense"] = "Masraf"
        };
        private static readonly Dictionary<string, string> DriverPayments = new()
        {
            ["Advance"] = "Avans", ["Salary"] = "Maaş/hakediş ödemesi", ["Bonus"] = "Prim", ["Deduction"] = "Kesinti", ["Reimbursement"] = "Masraf iadesi"
        };
        private static readonly Dictionary<string, string> Maintenances = new()
        {
            ["OilChange"] = "Yağ değişimi", ["FilterChange"] = "Filtre değişimi", ["PeriodicService"] = "Periyodik bakım", ["Repair"] = "Arıza/tamir",
            ["Greasing"] = "Gresleme", ["Tire"] = "Lastik", ["Other"] = "Diğer"
        };

        public static string Method(string key) => Methods.GetValueOrDefault(key, key);
        public static string Category(string key) => Categories.GetValueOrDefault(key, key);
        public static string DriverPayment(string key) => DriverPayments.GetValueOrDefault(key, key);
        public static string Maintenance(string key) => Maintenances.GetValueOrDefault(key, key);
        public static string CustomerPayment(string key) => key == "Advance" ? "Peşinat" : "Ödeme";
        public static string Of(string key) => Others.GetValueOrDefault(key, key);

        /// <summary>Tutar birim fiyat/tarife yerine elle girildiyse kısa açıklama; değilse boş.</summary>
        public static string? CustomAmount(decimal? normal) =>
            normal is { } n ? $"Özel tutar (normali {n.ToString("#,##0.##", Tr)} ₺)" : null;

        public static string PaidStatus(decimal cost, decimal paid) =>
            cost <= 0 ? "" : paid >= cost ? "Ödendi" : paid > 0 ? "Kısmen ödendi" : "Ödenmedi";
    }
}
