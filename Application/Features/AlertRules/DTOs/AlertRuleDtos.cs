using Domain.Enums;
using FluentValidation;

namespace Application.Features.AlertRules.DTOs
{
    public abstract class AlertRuleInput
    {
        public string Name { get; set; } = default!;
        public AlertMetric Metric { get; set; }
        public ComparisonOperator Operator { get; set; } = ComparisonOperator.GreaterThan;
        public decimal Threshold { get; set; }
        public AlertSeverity Severity { get; set; } = AlertSeverity.Warning;
        public MachineType? MachineType { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class AlertRuleInputValidator<T> : AbstractValidator<T> where T : AlertRuleInput
    {
        public AlertRuleInputValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(150).WithMessage("Kural adı gereklidir.");
            RuleFor(x => x.Metric).IsInEnum();
            RuleFor(x => x.Operator).IsInEnum();
            RuleFor(x => x.Severity).IsInEnum();
            RuleFor(x => x.Threshold).GreaterThanOrEqualTo(0);
            RuleFor(x => x.MachineType).IsInEnum().When(x => x.MachineType.HasValue);
        }
    }

    public class AlertRuleDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = default!;
        public string Metric { get; set; } = default!;
        public string Operator { get; set; } = default!;
        public decimal Threshold { get; set; }
        public string Severity { get; set; } = default!;
        public string? MachineType { get; set; }
        public bool IsActive { get; set; }
        public int OpenAlertCount { get; set; }
    }
}
