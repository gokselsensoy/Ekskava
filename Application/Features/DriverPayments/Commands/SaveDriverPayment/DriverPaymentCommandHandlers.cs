using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Application.Features.DriverPayments.DTOs;
using Application.Features.DriverPayments.Services;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.DriverPayments.Commands.SaveDriverPayment
{
    public class CreateDriverPaymentCommandHandler : IRequestHandler<CreateDriverPaymentCommand, Guid>
    {
        private readonly IDriverPaymentRepository _repository;
        private readonly IRepository<Driver> _driverRepository;
        private readonly PaymentAllocationService _allocations;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CreateDriverPaymentCommandHandler(IDriverPaymentRepository repository, IRepository<Driver> driverRepository, PaymentAllocationService allocations, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _driverRepository = driverRepository;
            _allocations = allocations;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateDriverPaymentCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            if (await _driverRepository.GetByIdAsync(r.DriverId, cancellationToken) is null) throw new NotFoundException(nameof(Driver), r.DriverId);
            var payment = DriverPayment.Create(_currentUser.RequireCompanyId(), r.DriverId, r.Date, r.Type, r.Amount, r.Method, r.Description);
            await _allocations.ApplyAsync(payment, r.Allocations ?? [], cancellationToken);
            _repository.Add(payment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return payment.Id;
        }
    }

    public class UpdateDriverPaymentCommandHandler : IRequestHandler<UpdateDriverPaymentCommand>
    {
        private readonly IDriverPaymentRepository _repository;
        private readonly IRepository<Driver> _driverRepository;
        private readonly PaymentAllocationService _allocations;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateDriverPaymentCommandHandler(IDriverPaymentRepository repository, IRepository<Driver> driverRepository, PaymentAllocationService allocations, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _driverRepository = driverRepository;
            _allocations = allocations;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateDriverPaymentCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var payment = await _repository.GetWithAllocationsAsync(r.Id, cancellationToken) ?? throw new NotFoundException(nameof(DriverPayment), r.Id);
            if (await _driverRepository.GetByIdAsync(r.DriverId, cancellationToken) is null) throw new NotFoundException(nameof(Driver), r.DriverId);
            // Null: istemci bağlantıları göndermedi, olduğu gibi kalsın.
            var allocations = r.Allocations ?? payment.Allocations.Select(a => new PaymentAllocationInput { WorkLogId = a.WorkLogId, Amount = a.Amount }).ToList();
            payment.EnsureNotSettled();
            await _allocations.ReleaseAsync(payment, cancellationToken);
            payment.Update(r.DriverId, r.Date, r.Type, r.Amount, r.Method, r.Description);
            await _allocations.ApplyAsync(payment, allocations, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
