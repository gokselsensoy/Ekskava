using Application.Abstractions.Messaging;
using Application.Features.DriverPayments.DTOs;

namespace Application.Features.DriverPayments.Commands.SaveDriverPayment
{
    public class CreateDriverPaymentCommand : DriverPaymentInput, ICommand<Guid> { }

    public class UpdateDriverPaymentCommand : DriverPaymentInput, ICommand
    {
        public Guid Id { get; set; }
    }

    public class CreateDriverPaymentCommandValidator : DriverPaymentInputValidator<CreateDriverPaymentCommand> { }
    public class UpdateDriverPaymentCommandValidator : DriverPaymentInputValidator<UpdateDriverPaymentCommand> { }
}
