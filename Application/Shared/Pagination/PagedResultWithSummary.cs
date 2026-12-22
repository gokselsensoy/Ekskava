namespace Application.Shared.Pagination
{
    /// <summary>Sayfalı liste + filtreye uyan TÜM kayıtların toplamları (sadece görünen sayfanın değil).</summary>
    public class PagedResultWithSummary<T, TSummary>
    {
        public PaginatedResponse<T> Page { get; set; } = default!;
        public TSummary Summary { get; set; } = default!;
    }
}
