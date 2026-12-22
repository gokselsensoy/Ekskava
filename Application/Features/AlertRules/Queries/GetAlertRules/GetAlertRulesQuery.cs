using Application.Features.AlertRules.DTOs;
using MediatR;

namespace Application.Features.AlertRules.Queries.GetAlertRules
{
    public class GetAlertRulesQuery : IRequest<List<AlertRuleDto>> { }
}
