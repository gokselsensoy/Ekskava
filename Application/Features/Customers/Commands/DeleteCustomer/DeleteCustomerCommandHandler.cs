using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Customers.Commands.DeleteCustomer
{
    public class DeleteCustomerCommandHandler : IRequestHandler<DeleteCustomerCommand>
    {
        private readonly IRepository<Customer> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteCustomerCommandHandler(IRepository<Customer> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteCustomerCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var customer = await _repository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(Customer), request.Id);
            _repository.Delete(customer);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
