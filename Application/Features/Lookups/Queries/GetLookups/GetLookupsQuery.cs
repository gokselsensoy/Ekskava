using Application.Features.Lookups.DTOs;
using MediatR;

namespace Application.Features.Lookups.Queries.GetLookups
{
    public class GetLookupsQuery : IRequest<LookupsDto> { }
}
