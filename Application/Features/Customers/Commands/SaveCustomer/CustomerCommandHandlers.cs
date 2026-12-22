using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Customers.Commands.SaveCustomer
{
    public class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, Guid>
    {
        private readonly IRepository<Customer> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CreateCustomerCommandHandler(IRepository<Customer> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateCustomerCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var customer = Customer.Create(_currentUser.RequireCompanyId(), r.Name, r.ContactName, r.Phone, r.TaxNumber, r.Notes);
            _repository.Add(customer);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return customer.Id;
        }
    }

    public class UpdateCustomerCommandHandler : IRequestHandler<UpdateCustomerCommand>
    {
        private readonly IRepository<Customer> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateCustomerCommandHandler(IRepository<Customer> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateCustomerCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var customer = await _repository.GetByIdAsync(r.Id, cancellationToken) ?? throw new NotFoundException(nameof(Customer), r.Id);
            customer.Update(r.Name, r.ContactName, r.Phone, r.TaxNumber, r.Notes);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
