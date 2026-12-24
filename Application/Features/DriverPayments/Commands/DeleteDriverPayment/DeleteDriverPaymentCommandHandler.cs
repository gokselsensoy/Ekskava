using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Application.Features.DriverPayments.Services;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.DriverPayments.Commands.DeleteDriverPayment
{
    public class DeleteDriverPaymentCommandHandler : IRequestHandler<DeleteDriverPaymentCommand>
    {
        private readonly IDriverPaymentRepository _repository;
        private readonly PaymentAllocationService _allocations;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteDriverPaymentCommandHandler(IDriverPaymentRepository repository, PaymentAllocationService allocations, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _allocations = allocations;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteDriverPaymentCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var payment = await _repository.GetWithAllocationsAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(DriverPayment), request.Id);
            payment.EnsureNotSettled();
            await _allocations.ReleaseAsync(payment, cancellationToken); // bağlı puantajlar yeniden "ödenmedi" olur
            _repository.Delete(payment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
