namespace Application.Features.Alerts.DTOs
{
    public class AlertDto
    {
        public Guid Id { get; set; }
        public string Source { get; set; } = default!;
        public string Severity { get; set; } = default!;
        public string Title { get; set; } = default!;
        public string Message { get; set; } = default!;
        public string? RecordType { get; set; }
        public Guid? RecordId { get; set; }
        public Guid? DriverId { get; set; }
        public string? DriverName { get; set; }
        public Guid? MachineId { get; set; }
        public string? MachineName { get; set; }
        public string Status { get; set; } = default!;
        public DateTime CreatedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string? ResolvedByName { get; set; }
        public string? ResolutionNote { get; set; }
    }
}
