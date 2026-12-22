using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Machines.Commands.AddMaintenanceRecord
{
    public class AddMaintenanceRecordCommandHandler : IRequestHandler<AddMaintenanceRecordCommand, Guid>
    {
        private readonly IRepository<Machine> _machineRepository;
        private readonly IRepository<MaintenanceRecord> _maintenanceRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public AddMaintenanceRecordCommandHandler(IRepository<Machine> machineRepository, IRepository<MaintenanceRecord> maintenanceRepository,
            ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _machineRepository = machineRepository;
            _maintenanceRepository = maintenanceRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(AddMaintenanceRecordCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var machine = await _machineRepository.GetByIdAsync(r.MachineId, cancellationToken) ?? throw new NotFoundException(nameof(Machine), r.MachineId);
            var record = MaintenanceRecord.Create(machine.CompanyId, machine.Id, r.Date, r.Type, r.MeterReading, r.Cost, r.PerformedBy, r.Description, r.ResetsServiceCounter);

            if (r.ResetsServiceCounter) machine.RecordService(r.MeterReading!.Value);
            else if (r.MeterReading.HasValue) machine.TryAdvanceMeter(r.MeterReading.Value);

            _maintenanceRepository.Add(record);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return record.Id;
        }
    }
}
