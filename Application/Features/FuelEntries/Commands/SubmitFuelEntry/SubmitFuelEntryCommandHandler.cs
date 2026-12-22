using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.FuelEntries.Commands.SubmitFuelEntry
{
    public class SubmitFuelEntryCommandHandler : IRequestHandler<SubmitFuelEntryCommand, Guid>
    {
        private readonly IRepository<FuelEntry> _repository;
        private readonly IRepository<Machine> _machineRepository;
        private readonly IRepository<Driver> _driverRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public SubmitFuelEntryCommandHandler(IRepository<FuelEntry> repository, IRepository<Machine> machineRepository,
            IRepository<Driver> driverRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _machineRepository = machineRepository;
            _driverRepository = driverRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(SubmitFuelEntryCommand request, CancellationToken cancellationToken)
        {
            var companyId = _currentUser.RequireCompanyId();
            var driverId = _currentUser.IsManager() ? request.DriverId : _currentUser.RequireDriverId();
            if (driverId is { } did && await _driverRepository.GetByIdAsync(did, cancellationToken) is null)
                throw new NotFoundException(nameof(Driver), did);
            if (await _machineRepository.GetByIdAsync(request.MachineId, cancellationToken) is null)
                throw new NotFoundException(nameof(Machine), request.MachineId);

            var entry = FuelEntry.Submit(companyId, driverId, request.ToDetails());

            // Patron/yöneticinin kendi girdiği kayıt onay beklemez.
            if (_currentUser.IsManager()) entry.Approve(_currentUser.UserId);
            _repository.Add(entry);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return entry.Id;
        }
    }
}
