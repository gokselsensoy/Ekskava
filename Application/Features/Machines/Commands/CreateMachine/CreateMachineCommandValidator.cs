using Application.Features.Machines.DTOs;
using FluentValidation;

namespace Application.Features.Machines.Commands.CreateMachine
{
    public class MachineInputValidator<T> : AbstractValidator<T> where T : MachineInput
    {
        public MachineInputValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithMessage("Makine adı gereklidir.");
            RuleFor(x => x.Type).IsInEnum();
            RuleFor(x => x.MeterType).IsInEnum();
            RuleFor(x => x.Ownership).IsInEnum();
            RuleFor(x => x.BillingUnit).IsInEnum();
            RuleFor(x => x.CurrentMeterReading).GreaterThanOrEqualTo(0);
            RuleFor(x => x.Year).InclusiveBetween(1950, 2100).When(x => x.Year.HasValue);
        }
    }

    public class CreateMachineCommandValidator : MachineInputValidator<CreateMachineCommand> { }

    public class UpdateMachineCommandValidator : MachineInputValidator<UpdateMachine.UpdateMachineCommand> { }
}
