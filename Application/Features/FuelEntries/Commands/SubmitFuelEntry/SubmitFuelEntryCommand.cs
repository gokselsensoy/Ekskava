using Application.Abstractions.Messaging;
using Application.Features.FuelEntries.DTOs;

namespace Application.Features.FuelEntries.Commands.SubmitFuelEntry
{
    public class SubmitFuelEntryCommand : FuelEntryInput, ICommand<Guid>
    {
        /// <summary>Sadece yönetici için: hangi operatör adına (boş bırakılabilir).</summary>
        public Guid? DriverId { get; set; }
    }

    public class SubmitFuelEntryCommandValidator : FuelEntryInputValidator<SubmitFuelEntryCommand> { }
}
