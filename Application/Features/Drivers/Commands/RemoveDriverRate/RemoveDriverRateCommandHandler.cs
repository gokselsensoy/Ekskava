using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Drivers.Commands.RemoveDriverRate
{
    public class RemoveDriverRateCommandHandler : IRequestHandler<RemoveDriverRateCommand>
    {
        private readonly IDriverRepository _driverRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public RemoveDriverRateCommandHandler(IDriverRepository driverRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _driverRepository = driverRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(RemoveDriverRateCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var driver = await _driverRepository.GetWithRatesAsync(request.DriverId, cancellationToken)
                         ?? throw new NotFoundException(nameof(Driver), request.DriverId);
            driver.RemoveRate(request.RateId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
