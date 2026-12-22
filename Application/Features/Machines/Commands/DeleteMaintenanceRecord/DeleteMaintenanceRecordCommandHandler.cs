using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Machines.Commands.DeleteMaintenanceRecord
{
    public class DeleteMaintenanceRecordCommandHandler : IRequestHandler<DeleteMaintenanceRecordCommand>
    {
        private readonly IRepository<MaintenanceRecord> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteMaintenanceRecordCommandHandler(IRepository<MaintenanceRecord> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteMaintenanceRecordCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var record = await _repository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(MaintenanceRecord), request.Id);
            _repository.Delete(record);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
