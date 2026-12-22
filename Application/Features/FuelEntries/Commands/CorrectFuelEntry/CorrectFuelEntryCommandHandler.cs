using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.FuelEntries.Commands.CorrectFuelEntry
{
    public class CorrectFuelEntryCommandHandler : IRequestHandler<CorrectFuelEntryCommand>
    {
        private readonly IRepository<FuelEntry> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CorrectFuelEntryCommandHandler(IRepository<FuelEntry> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(CorrectFuelEntryCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var entry = await _repository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(FuelEntry), request.Id);
            entry.Correct(request.DriverId, request.ToDetails(), request.Reason);
            if (request.Approve) entry.Approve(_currentUser.UserId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
