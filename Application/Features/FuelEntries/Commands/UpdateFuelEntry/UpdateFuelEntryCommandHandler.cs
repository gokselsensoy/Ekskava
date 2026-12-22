using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.FuelEntries.Commands.UpdateFuelEntry
{
    public class UpdateFuelEntryCommandHandler : IRequestHandler<UpdateFuelEntryCommand>
    {
        private readonly IRepository<FuelEntry> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateFuelEntryCommandHandler(IRepository<FuelEntry> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateFuelEntryCommand request, CancellationToken cancellationToken)
        {
            var driverId = _currentUser.RequireDriverId();
            var entry = await _repository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(FuelEntry), request.Id);
            entry.UpdateByDriver(driverId, request.ToDetails());
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
