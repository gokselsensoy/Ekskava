using Application.Features.Drivers.DTOs;
using Application.Shared.Pagination;
using MediatR;

namespace Application.Features.Drivers.Queries.GetDrivers
{
    public class GetDriversQuery : PaginatedRequest, IRequest<PaginatedResponse<DriverListItemDto>>
    {
        public string? Search { get; set; }
        public bool IncludeInactive { get; set; }
    }
}
