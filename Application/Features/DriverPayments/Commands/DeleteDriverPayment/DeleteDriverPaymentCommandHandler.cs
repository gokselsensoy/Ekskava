using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.DriverPayments.Commands.DeleteDriverPayment
{
    public class DeleteDriverPaymentCommandHandler : IRequestHandler<DeleteDriverPaymentCommand>
    {
        private readonly IRepository<DriverPayment> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteDriverPaymentCommandHandler(IRepository<DriverPayment> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteDriverPaymentCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var payment = await _repository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(DriverPayment), request.Id);
            payment.EnsureNotSettled();
            _repository.Delete(payment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
