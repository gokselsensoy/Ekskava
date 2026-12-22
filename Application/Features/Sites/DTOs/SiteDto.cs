using Domain.Enums;

namespace Application.Features.Sites.DTOs
{
    public class SiteDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = default!;
        public Guid? CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public string? Address { get; set; }
        public string Status { get; set; } = default!;
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public string? DumpSite { get; set; }
        public decimal? PricePerTrip { get; set; }
        public string? Notes { get; set; }
    }

    public abstract class SiteInput
    {
        public string Name { get; set; } = default!;
        public Guid? CustomerId { get; set; }
        public string? Address { get; set; }
        public SiteStatus Status { get; set; } = SiteStatus.Active;
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public string? DumpSite { get; set; }
        public decimal? PricePerTrip { get; set; }
        public string? Notes { get; set; }
    }
}
