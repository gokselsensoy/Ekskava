using Application.Abstractions.Messaging;

namespace Application.Features.AlertRules.Commands.DeleteAlertRule
{
    public class DeleteAlertRuleCommand : ICommand
    {
        public Guid Id { get; set; }
    }
}
