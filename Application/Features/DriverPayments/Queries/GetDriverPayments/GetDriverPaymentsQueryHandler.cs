using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.DriverPayments.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.DriverPayments.Queries.GetDriverPayments
{
    public class GetDriverPaymentsQueryHandler : IRequestHandler<GetDriverPaymentsQuery, PagedResultWithSummary<DriverPaymentDto, DriverPaymentSummaryDto>>
    {
        private readonly IDriverPaymentQueryRepository _queryRepository;
        private readonly ICompanyQueryRepository _companyQueryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetDriverPaymentsQueryHandler(IDriverPaymentQueryRepository queryRepository, ICompanyQueryRepository companyQueryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _companyQueryRepository = companyQueryRepository;
            _currentUser = currentUser;
        }

        public async Task<PagedResultWithSummary<DriverPaymentDto, DriverPaymentSummaryDto>> Handle(GetDriverPaymentsQuery request, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsManager() && !await _companyQueryRepository.ShowEarningsToDriversAsync(cancellationToken))
                throw new ForbiddenAccessException("Ödeme bilgileri yöneticiniz tarafından kapatılmış.");
            request.DriverId = _currentUser.ScopeDriverFilter(request.DriverId);
            return await _queryRepository.GetPaymentsAsync(request, cancellationToken);
        }
    }
}
