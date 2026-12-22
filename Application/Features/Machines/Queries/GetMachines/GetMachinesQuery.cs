using Application.Features.Machines.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Machines.Queries.GetMachines
{
    public class GetMachinesQuery : PaginatedRequest, IRequest<PaginatedResponse<MachineDto>>
    {
        public string? Search { get; set; }
        public Domain.Enums.MachineType? Type { get; set; }
        public bool IncludeInactive { get; set; }
        public bool OnlyServiceDue { get; set; }
    }
}
