using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Reports.Queries;
using Application.Features.Settlements.DTOs;
using Application.Shared.Security;
using Domain.Entities;
using MediatR;

namespace Application.Features.Settlements.Queries.GetSettlements
{
    /// <summary>"Kime ne kadar ödendi" raporu; tarih aralığı ödeme tarihine göredir.</summary>
    public class GetSettlementReportQuery : DateRangeQuery, IRequest<SettlementReportDto>
    {
        public Guid? DriverId { get; set; }
    }
    public class GetSettlementReportQueryValidator : DateRangeQueryValidator<GetSettlementReportQuery> { }

    public class GetSettlementByIdQuery : IRequest<SettlementDto>
    {
        public Guid Id { get; set; }
    }

    public class GetSettlementReportQueryHandler : IRequestHandler<GetSettlementReportQuery, SettlementReportDto>
    {
        private readonly ISettlementQueryRepository _repository;
        private readonly ICurrentUserService _currentUser;

        public GetSettlementReportQueryHandler(ISettlementQueryRepository repository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public Task<SettlementReportDto> Handle(GetSettlementReportQuery r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            return _repository.GetReportAsync(r.DriverId, r.From, r.To, ct);
        }
    }

    public class GetSettlementByIdQueryHandler : IRequestHandler<GetSettlementByIdQuery, SettlementDto>
    {
        private readonly ISettlementQueryRepository _repository;
        private readonly ICurrentUserService _currentUser;

        public GetSettlementByIdQueryHandler(ISettlementQueryRepository repository, ICurrentUserService currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public async Task<SettlementDto> Handle(GetSettlementByIdQuery r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            return await _repository.GetByIdAsync(r.Id, ct) ?? throw new NotFoundException(nameof(DriverSettlement), r.Id);
        }
    }
}
