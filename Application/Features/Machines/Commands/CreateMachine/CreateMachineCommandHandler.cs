using Application.Abstractions.Services;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Machines.Commands.CreateMachine
{
    public class CreateMachineCommandHandler : IRequestHandler<CreateMachineCommand, Guid>
    {
        private readonly IRepository<Machine> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CreateMachineCommandHandler(IRepository<Machine> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateMachineCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var machine = Machine.Create(_currentUser.RequireCompanyId(), r.Name, r.Type, r.MeterType, r.CurrentMeterReading);
            machine.UpdateDetails(r.PlateNumber, r.Brand, r.Model, r.Year, r.SerialNumber, r.InspectionExpiryDate, r.InsuranceExpiryDate, r.Notes);
            machine.SetOwnership(r.Ownership, r.RentalSupplier, r.RentalCostPerHour);
            machine.SetPrices(r.DefaultHourlyBillingRate, r.PricePerTrip, r.PricePerM3, r.PricePerKg);
            machine.ConfigureService(r.ServiceInterval, r.LastServiceMeterReading);
            _repository.Add(machine);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return machine.Id;
        }
    }
}
