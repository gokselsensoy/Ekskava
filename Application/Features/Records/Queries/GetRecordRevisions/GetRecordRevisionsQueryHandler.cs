using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Records.DTOs;
using Application.Features.Records.Services;
using Application.Features.WorkLogs.DTOs;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.Records.Queries.GetRecordRevisions
{
    /// <summary>Operatör de kendi kaydında yapılan düzeltmeleri görebilir (şeffaflık).</summary>
    public class GetRecordRevisionsQueryHandler : IRequestHandler<GetRecordRevisionsQuery, List<RecordRevisionDto>>
    {
        private readonly IRecordRevisionQueryRepository _queryRepository;
        private readonly RecordLoader _loader;
        private readonly ICurrentUserService _currentUser;
        private readonly ICompanyQueryRepository _companyQueryRepository;

        public GetRecordRevisionsQueryHandler(IRecordRevisionQueryRepository queryRepository, RecordLoader loader, ICurrentUserService currentUser, ICompanyQueryRepository companyQueryRepository)
        {
            _companyQueryRepository = companyQueryRepository;
            _queryRepository = queryRepository;
            _loader = loader;
            _currentUser = currentUser;
        }

        public async Task<List<RecordRevisionDto>> Handle(GetRecordRevisionsQuery request, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsManager())
            {
                var record = await _loader.GetAsync(request.RecordType, request.RecordId, cancellationToken);
                if (record is null || record.GetOwnerDriverId() != _currentUser.RequireDriverId())
                    throw new NotFoundException(request.RecordType.ToString(), request.RecordId);
            }
            var revisions = await _queryRepository.GetRevisionsAsync(request.RecordType, request.RecordId, cancellationToken);
            if (!_currentUser.IsManager())
            {
                // Müşteri fiyatı operatöre hiç, kazanç bilgisi şirket ayarına göre gösterilir.
                var showEarnings = await _companyQueryRepository.ShowEarningsToDriversAsync(cancellationToken);
                foreach (var revision in revisions) revision.Changes = revision.Changes.Where(c => WorkLogVisibility.IsFieldVisibleToDriver(c.Field, showEarnings)).ToList();
            }
            return revisions;
        }
    }
}
