using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.Lookups.DTOs;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Lookups.Queries.GetLookups
{
    public class GetLookupsQueryHandler : IRequestHandler<GetLookupsQuery, LookupsDto>
    {
        private readonly ILookupQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetLookupsQueryHandler(ILookupQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<LookupsDto> Handle(GetLookupsQuery request, CancellationToken cancellationToken)
            // Operatör diğer operatörleri ve müşterileri görmez; sadece makine ve şantiye listesi.
            // Operatörün kendisi de listede döner (dış makine seçeneği için çalışma şekli gerekir).
            => _queryRepository.GetLookupsAsync(includeManagerLists: _currentUser.IsManager(), selfDriverId: _currentUser.DriverId, cancellationToken);
    }
}
