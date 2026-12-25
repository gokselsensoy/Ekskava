using Application.Abstractions.Messaging;
using Application.Features.WorkLogs.DTOs;

namespace Application.Features.WorkLogs.Commands.SubmitWorkLog
{
    /// <summary>
    /// Puantaj girişi. Operatör kendi adına girer (DriverId yok sayılır);
    /// yönetici hesabı olmayan / kiralık operatörler adına DriverId ile girer.
    /// </summary>
    public class SubmitWorkLogCommand : WorkLogInput, ICommand<Guid>, ICustomAmountsInput
    {
        public Guid? DriverId { get; set; }
        public bool? UseCustomAmounts { get; set; }
        public decimal? CustomBillingAmount { get; set; }
        public decimal? CustomDriverCost { get; set; }
    }

    public class SubmitWorkLogCommandValidator : WorkLogInputValidator<SubmitWorkLogCommand> { }
}
