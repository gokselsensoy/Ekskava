using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Drivers.Commands.UpdateDriver
{
    public class UpdateDriverCommandHandler : IRequestHandler<UpdateDriverCommand>
    {
        private readonly IDriverRepository _driverRepository;
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateDriverCommandHandler(IDriverRepository driverRepository, IUserRepository userRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _driverRepository = driverRepository;
            _userRepository = userRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateDriverCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var driver = await _driverRepository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(Driver), request.Id);
            driver.Update(request.FullName, request.PhoneNumber, request.EmploymentType, request.SubcontractorName,
                request.LicenseInfo, request.LicenseExpiryDate, request.Notes);
            driver.IsActive = request.IsActive;

            // Pasife alınan operatör giriş de yapamasın.
            if (driver.UserId is { } userId && await _userRepository.GetByIdAsync(userId, cancellationToken) is { } user)
                user.SetActive(request.IsActive);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
