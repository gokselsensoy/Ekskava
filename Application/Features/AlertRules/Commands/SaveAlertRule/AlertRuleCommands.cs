using Application.Abstractions.Messaging;
using Application.Features.AlertRules.DTOs;

namespace Application.Features.AlertRules.Commands.SaveAlertRule
{
    public class CreateAlertRuleCommand : AlertRuleInput, ICommand<Guid> { }

    public class UpdateAlertRuleCommand : AlertRuleInput, ICommand
    {
        public Guid Id { get; set; }
    }

    public class CreateAlertRuleCommandValidator : AlertRuleInputValidator<CreateAlertRuleCommand> { }
    public class UpdateAlertRuleCommandValidator : AlertRuleInputValidator<UpdateAlertRuleCommand> { }
}
