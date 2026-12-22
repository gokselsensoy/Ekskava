using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Settlements.DTOs;
using Application.Features.Settlements.Services;
using Application.Shared.Security;
using Domain.Entities;
using MediatR;

namespace Application.Features.Settlements.Queries.GetSettlementDue
{
    public class GetSettlementDueListQueryHandler : IRequestHandler<GetSettlementDueListQuery, SettlementDueListDto>
    {
        private readonly ISettlementQueryRepository _repository;
        private readonly ICurrentUserService _currentUser;

        public GetSettlementDueListQueryHandler(ISettlementQueryRepository repository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public async Task<SettlementDueListDto> Handle(GetSettlementDueListQuery request, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var source = await _repository.GetSourceAsync(null, request.From, request.To, ct);
            var active = source.Drivers.Where(d => d.IsActive).Select(d => d.Id).ToHashSet();
            var rows = SettlementCalculator.BuildAll(source, request.From, request.To)
                .Where(r => active.Contains(r.DriverId) || r.HasOpenItems || r.HasPrevious || r.LastPaidDate.HasValue)
                .OrderByDescending(r => r.NetAmount).ThenBy(r => r.DriverName).ToList();
            foreach (var r in rows) r.Items = new SettlementItems(); // liste için döküm gönderilmez
            return new SettlementDueListDto
            {
                TotalDue = rows.Where(r => r.NetAmount > 0).Sum(r => r.NetAmount),
                DueDriverCount = rows.Count(r => r.NetAmount > 0),
                TotalAlreadyPaid = rows.Sum(r => r.AlreadyPaidAmount),
                Drivers = rows
            };
        }
    }

    public class GetSettlementDueQueryHandler : IRequestHandler<GetSettlementDueQuery, SettlementDueDto>
    {
        private readonly ISettlementQueryRepository _repository;
        private readonly ICurrentUserService _currentUser;

        public GetSettlementDueQueryHandler(ISettlementQueryRepository repository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public async Task<SettlementDueDto> Handle(GetSettlementDueQuery r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var source = await _repository.GetSourceAsync(r.DriverId, r.From, r.To, ct);
            return SettlementCalculator.BuildAll(source, r.From, r.To, r.IncludePrevious, r.IncludeLater).FirstOrDefault()
                   ?? throw new NotFoundException(nameof(Driver), r.DriverId);
        }
    }
}
