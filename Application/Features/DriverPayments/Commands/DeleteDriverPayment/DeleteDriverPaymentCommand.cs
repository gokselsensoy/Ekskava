using Application.Abstractions.Messaging;

namespace Application.Features.DriverPayments.Commands.DeleteDriverPayment
{
    public class DeleteDriverPaymentCommand : ICommand
    {
        public Guid Id { get; set; }
    }
}
