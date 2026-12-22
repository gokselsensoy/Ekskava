using Application.Features.Users.DTOs;
using Application.Features.Users.Services;
using MediatR;

namespace Application.Features.Users.Queries.CheckOperatorEmail
{
    public record CheckOperatorEmailQuery(string Email) : IRequest<OperatorEmailCheckDto>;

    public class CheckOperatorEmailQueryHandler : IRequestHandler<CheckOperatorEmailQuery, OperatorEmailCheckDto>
    {
        private readonly OperatorAccountService _accounts;
        public CheckOperatorEmailQueryHandler(OperatorAccountService accounts) => _accounts = accounts;

        public async Task<OperatorEmailCheckDto> Handle(CheckOperatorEmailQuery request, CancellationToken cancellationToken) =>
            new(await _accounts.CheckAsync(request.Email, cancellationToken));
    }
}
