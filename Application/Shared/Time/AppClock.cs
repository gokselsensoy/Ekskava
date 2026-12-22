namespace Application.Shared.Time
{
    /// <summary>Uygulama Türkiye saatiyle çalışır.</summary>
    public static class AppClock
    {
        private static readonly TimeZoneInfo Tz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

        public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Tz);
        public static DateOnly Today => DateOnly.FromDateTime(Now);
        public static DateOnly FirstDayOfMonth => new(Today.Year, Today.Month, 1);
    }
}
