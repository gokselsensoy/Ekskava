using Application.Features.Dashboard.DTOs;
using MediatR;

namespace Application.Features.Dashboard.Queries.GetDriverDashboard
{
    public class GetDriverDashboardQuery : IRequest<DriverDashboardDto> { }
}
