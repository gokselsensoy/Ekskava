using Application.Features.Customers.DTOs;
using FluentValidation;

namespace Application.Features.Customers.Commands.SaveCustomer
{
    public class CustomerInputValidator<T> : AbstractValidator<T> where T : CustomerInput
    {
        public CustomerInputValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage("Müşteri adı gereklidir.");
        }
    }

    public class CreateCustomerCommandValidator : CustomerInputValidator<CreateCustomerCommand> { }
    public class UpdateCustomerCommandValidator : CustomerInputValidator<UpdateCustomerCommand> { }
}
