using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.DriverPayments.Commands.SaveDriverPayment
{
    public class CreateDriverPaymentCommandHandler : IRequestHandler<CreateDriverPaymentCommand, Guid>
    {
        private readonly IRepository<DriverPayment> _repository;
        private readonly IRepository<Driver> _driverRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CreateDriverPaymentCommandHandler(IRepository<DriverPayment> repository, IRepository<Driver> driverRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _driverRepository = driverRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateDriverPaymentCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            if (await _driverRepository.GetByIdAsync(r.DriverId, cancellationToken) is null) throw new NotFoundException(nameof(Driver), r.DriverId);
            var payment = DriverPayment.Create(_currentUser.RequireCompanyId(), r.DriverId, r.Date, r.Type, r.Amount, r.Method, r.Description);
            _repository.Add(payment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return payment.Id;
        }
    }

    public class UpdateDriverPaymentCommandHandler : IRequestHandler<UpdateDriverPaymentCommand>
    {
        private readonly IRepository<DriverPayment> _repository;
        private readonly IRepository<Driver> _driverRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateDriverPaymentCommandHandler(IRepository<DriverPayment> repository, IRepository<Driver> driverRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _driverRepository = driverRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateDriverPaymentCommand r, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var payment = await _repository.GetByIdAsync(r.Id, cancellationToken) ?? throw new NotFoundException(nameof(DriverPayment), r.Id);
            if (await _driverRepository.GetByIdAsync(r.DriverId, cancellationToken) is null) throw new NotFoundException(nameof(Driver), r.DriverId);
            payment.Update(r.DriverId, r.Date, r.Type, r.Amount, r.Method, r.Description);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
