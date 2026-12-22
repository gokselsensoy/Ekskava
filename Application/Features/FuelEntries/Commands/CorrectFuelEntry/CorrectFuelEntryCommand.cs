using Application.Abstractions.Messaging;
using Application.Features.FuelEntries.DTOs;
using FluentValidation;

namespace Application.Features.FuelEntries.Commands.CorrectFuelEntry
{
    public class CorrectFuelEntryCommand : FuelEntryInput, ICommand
    {
        public Guid Id { get; set; }
        public Guid? DriverId { get; set; }
        public string Reason { get; set; } = default!;
        public bool Approve { get; set; }
    }

    public class CorrectFuelEntryCommandValidator : FuelEntryInputValidator<CorrectFuelEntryCommand>
    {
        public CorrectFuelEntryCommandValidator()
        {
            RuleFor(x => x.Reason).NotEmpty().MaximumLength(500).WithMessage("Düzeltme gerekçesi yazılmalıdır.");
        }
    }
}
