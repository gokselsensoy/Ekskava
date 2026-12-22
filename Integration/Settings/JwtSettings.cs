namespace Integration.Settings
{
    public class JwtSettings
    {
        public const string SectionName = "Jwt";
        public string Issuer { get; set; } = "Ekskava";
        public string Audience { get; set; } = "Ekskava";
        /// <summary>En az 32 karakter. Production'da ortam değişkeni / secret store'dan verilmeli.</summary>
        public string Secret { get; set; } = default!;
        /// <summary>Operatörler sahada her gün tekrar giriş yapmasın diye uzun tutuldu.</summary>
        public int ExpiryDays { get; set; } = 30;
    }
}
