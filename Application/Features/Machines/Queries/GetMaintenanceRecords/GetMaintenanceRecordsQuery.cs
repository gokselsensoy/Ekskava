using Application.Features.Machines.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Machines.Queries.GetMaintenanceRecords
{
    public class GetMaintenanceRecordsQuery : PaginatedRequest, IRequest<PaginatedResponse<MaintenanceRecordDto>>
    {
        public Guid? MachineId { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
    }
}
