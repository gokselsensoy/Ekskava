using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.AlertRules.DTOs;
using Application.Shared.Security;
using MediatR;

namespace Application.Features.AlertRules.Queries.GetAlertRules
{
    public class GetAlertRulesQueryHandler : IRequestHandler<GetAlertRulesQuery, List<AlertRuleDto>>
    {
        private readonly IAlertQueryRepository _queryRepository;
        private readonly ICurrentUserService _currentUser;

        public GetAlertRulesQueryHandler(IAlertQueryRepository queryRepository, ICurrentUserService currentUser)
        {
            _queryRepository = queryRepository;
            _currentUser = currentUser;
        }

        public Task<List<AlertRuleDto>> Handle(GetAlertRulesQuery request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            return _queryRepository.GetRulesAsync(cancellationToken);
        }
    }
}
