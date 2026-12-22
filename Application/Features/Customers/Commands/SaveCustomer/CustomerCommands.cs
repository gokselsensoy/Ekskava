using Application.Abstractions.Messaging;
using Application.Features.Customers.DTOs;

namespace Application.Features.Customers.Commands.SaveCustomer
{
    public class CreateCustomerCommand : CustomerInput, ICommand<Guid> { }

    public class UpdateCustomerCommand : CustomerInput, ICommand
    {
        public Guid Id { get; set; }
    }
}
