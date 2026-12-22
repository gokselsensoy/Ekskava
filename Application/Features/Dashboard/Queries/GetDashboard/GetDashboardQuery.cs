using Application.Features.Dashboard.DTOs;
using MediatR;

namespace Application.Features.Dashboard.Queries.GetDashboard
{
    public class GetDashboardQuery : IRequest<DashboardDto> { }
}
