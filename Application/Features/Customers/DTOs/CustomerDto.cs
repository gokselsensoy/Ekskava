namespace Application.Features.Customers.DTOs
{
    public class CustomerDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = default!;
        public string? ContactName { get; set; }
        public string? Phone { get; set; }
        public string? TaxNumber { get; set; }
        public string? Notes { get; set; }
        public int ActiveSiteCount { get; set; }
    }

    public abstract class CustomerInput
    {
        public string Name { get; set; } = default!;
        public string? ContactName { get; set; }
        public string? Phone { get; set; }
        public string? TaxNumber { get; set; }
        public string? Notes { get; set; }
    }
}
