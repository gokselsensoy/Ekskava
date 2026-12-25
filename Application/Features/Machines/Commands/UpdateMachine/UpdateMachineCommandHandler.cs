using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Machines.Commands.UpdateMachine
{
    public class UpdateMachineCommandHandler : IRequestHandler<UpdateMachineCommand>
    {
        private readonly IRepository<Machine> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateMachineCommandHandler(IRepository<Machine> repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateMachineCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var machine = await _repository.GetByIdAsync(r.Id, cancellationToken) ?? throw new NotFoundException(nameof(Machine), r.Id);
            machine.Rename(r.Name, r.Type);
            machine.UpdateDetails(r.PlateNumber, r.Brand, r.Model, r.Year, r.SerialNumber, r.InspectionExpiryDate, r.InsuranceExpiryDate, r.Notes);
            machine.SetOwnership(r.Ownership, r.RentalSupplier, r.RentalCostPerHour);
            machine.SetPrices(r.DefaultHourlyBillingRate, r.PricePerTrip, r.PricePerM3, r.PricePerKg);
            machine.ConfigureService(r.ServiceInterval, r.LastServiceMeterReading);
            machine.SetMeterReading(r.CurrentMeterReading);
            machine.IsActive = r.IsActive;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
