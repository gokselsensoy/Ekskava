using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.WorkLogs.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.WorkLogs.Queries.GetWorkLogs
{
    public class GetWorkLogsQueryHandler : IRequestHandler<GetWorkLogsQuery, PagedResultWithSummary<WorkLogDto, WorkLogSummaryDto>>
    {
        private readonly IWorkLogQueryRepository _queryRepository;
        private readonly ICompanyQueryRepository _companyQueryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetWorkLogsQueryHandler(IWorkLogQueryRepository queryRepository, ICompanyQueryRepository companyQueryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _companyQueryRepository = companyQueryRepository;
            _currentUser = currentUser;
        }

        public async Task<PagedResultWithSummary<WorkLogDto, WorkLogSummaryDto>> Handle(GetWorkLogsQuery request, CancellationToken cancellationToken)
        {
            request.DriverId = _currentUser.ScopeDriverFilter(request.DriverId);
            if (!_currentUser.IsManager()) request.OnlyUnpriced = false;
            var result = await _queryRepository.GetWorkLogsAsync(request, cancellationToken);

            if (!_currentUser.IsManager())
            {
                var showEarnings = await _companyQueryRepository.ShowEarningsToDriversAsync(cancellationToken);
                foreach (var item in result.Page.Items) WorkLogVisibility.HideForDriver(item, showEarnings);
                WorkLogVisibility.HideForDriver(result.Summary, showEarnings);
            }
            return result;
        }
    }
}
