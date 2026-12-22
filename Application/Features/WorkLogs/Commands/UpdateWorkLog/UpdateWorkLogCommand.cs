using Application.Abstractions.Messaging;
using Application.Features.WorkLogs.DTOs;

namespace Application.Features.WorkLogs.Commands.UpdateWorkLog
{
    /// <summary>Operatörün onaylanmamış kendi puantajını güncellemesi.</summary>
    public class UpdateWorkLogCommand : WorkLogInput, ICommand
    {
        public Guid Id { get; set; }
    }

    public class UpdateWorkLogCommandValidator : WorkLogInputValidator<UpdateWorkLogCommand> { }
}
