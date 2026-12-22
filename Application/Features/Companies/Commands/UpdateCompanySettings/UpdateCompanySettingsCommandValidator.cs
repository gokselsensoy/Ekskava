using FluentValidation;

namespace Application.Features.Companies.Commands.UpdateCompanySettings
{
    public class UpdateCompanySettingsCommandValidator : AbstractValidator<UpdateCompanySettingsCommand>
    {
        public UpdateCompanySettingsCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
            RuleFor(x => x.StandardDailyHours).InclusiveBetween(1, 24).WithMessage("Günlük normal saat 1-24 arasında olmalıdır.");
            RuleFor(x => x.OvertimeMultiplier).InclusiveBetween(1, 5).WithMessage("Fazla mesai çarpanı 1-5 arasında olmalıdır.");
            RuleFor(x => x.ServiceDueWarningHours).InclusiveBetween(0, 1000);
        }
    }
}
