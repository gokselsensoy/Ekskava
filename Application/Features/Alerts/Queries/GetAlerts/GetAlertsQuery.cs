using Application.Features.Alerts.DTOs;
using Application.Shared.Pagination;
using Domain.Enums;
using MediatR;

namespace Application.Features.Alerts.Queries.GetAlerts
{
    public class GetAlertsQuery : PaginatedRequest, IRequest<PaginatedResponse<AlertDto>>
    {
        public AlertStatus? Status { get; set; } = AlertStatus.Open;
        public AlertSeverity? Severity { get; set; }
        public RecordType? RecordType { get; set; }
        public Guid? RecordId { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
    }
}
