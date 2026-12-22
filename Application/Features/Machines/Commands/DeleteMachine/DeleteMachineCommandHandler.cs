using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Machines.Commands.DeleteMachine
{
    public class DeleteMachineCommandHandler : IRequestHandler<DeleteMachineCommand>
    {
        private readonly IRepository<Machine> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteMachineCommandHandler(IRepository<Machine> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteMachineCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var machine = await _repository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(Machine), request.Id);
            _repository.Delete(machine);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
