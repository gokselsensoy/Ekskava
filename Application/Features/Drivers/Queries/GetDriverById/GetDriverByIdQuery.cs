using Application.Features.Drivers.DTOs;
using MediatR;

namespace Application.Features.Drivers.Queries.GetDriverById
{
    public class GetDriverByIdQuery : IRequest<DriverDetailDto>
    {
        public Guid Id { get; set; }
    }
}
