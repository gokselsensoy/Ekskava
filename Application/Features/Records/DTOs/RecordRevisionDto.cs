using Domain.ValueObjects;

namespace Application.Features.Records.DTOs
{
    public class RecordRevisionDto
    {
        public Guid Id { get; set; }
        public DateTime ChangedAt { get; set; }
        public string? ChangedByName { get; set; }
        public string Reason { get; set; } = default!;
        public List<FieldChange> Changes { get; set; } = new();
    }
}
