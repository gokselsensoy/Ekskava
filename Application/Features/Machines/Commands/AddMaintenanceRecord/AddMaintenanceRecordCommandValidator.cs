using FluentValidation;

namespace Application.Features.Machines.Commands.AddMaintenanceRecord
{
    public class AddMaintenanceRecordCommandValidator : AbstractValidator<AddMaintenanceRecordCommand>
    {
        public AddMaintenanceRecordCommandValidator()
        {
            RuleFor(x => x.MachineId).NotEmpty().WithMessage("Makine seçilmelidir.");
            RuleFor(x => x.Type).IsInEnum();
            RuleFor(x => x.Cost).GreaterThanOrEqualTo(0);
            RuleFor(x => x.MeterReading).NotNull().When(x => x.ResetsServiceCounter).WithMessage("Sayaç değeri girilmelidir.");
        }
    }
}
