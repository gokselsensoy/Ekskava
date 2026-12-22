using FluentValidation;

namespace Application.Features.Drivers.Commands.AddDriverRate
{
    public class AddDriverRateCommandValidator : AbstractValidator<AddDriverRateCommand>
    {
        public AddDriverRateCommandValidator()
        {
            RuleFor(x => x.DriverId).NotEmpty();
            RuleFor(x => x.PayType).IsInEnum().NotEqual(Domain.Enums.PayType.Undefined).WithMessage("Ücret tipi seçilmelidir.");
            RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Ücret 0'dan büyük olmalıdır.");
            RuleFor(x => x.OvertimeHourlyRate).GreaterThanOrEqualTo(0).When(x => x.OvertimeHourlyRate.HasValue);
            RuleFor(x => x.StandardDailyHours).GreaterThan(0).LessThanOrEqualTo(24).When(x => x.StandardDailyHours.HasValue)
                .WithMessage("Günlük normal çalışma süresi 0-24 saat arasında olmalıdır.");
        }
    }
}
