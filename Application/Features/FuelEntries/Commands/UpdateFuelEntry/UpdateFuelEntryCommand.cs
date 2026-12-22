using Application.Abstractions.Messaging;
using Application.Features.FuelEntries.DTOs;

namespace Application.Features.FuelEntries.Commands.UpdateFuelEntry
{
    public class UpdateFuelEntryCommand : FuelEntryInput, ICommand
    {
        public Guid Id { get; set; }
    }

    public class UpdateFuelEntryCommandValidator : FuelEntryInputValidator<UpdateFuelEntryCommand> { }
}
