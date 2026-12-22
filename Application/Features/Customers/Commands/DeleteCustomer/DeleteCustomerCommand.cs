using Application.Abstractions.Messaging;

namespace Application.Features.Customers.Commands.DeleteCustomer
{
    public class DeleteCustomerCommand : ICommand
    {
        public Guid Id { get; set; }
    }
}
