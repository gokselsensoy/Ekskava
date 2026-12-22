using Application.Features.Auth.DTOs;
using MediatR;

namespace Application.Features.Auth.Queries.GetMe
{
    public class GetMeQuery : IRequest<CurrentUserDto> { }
}
