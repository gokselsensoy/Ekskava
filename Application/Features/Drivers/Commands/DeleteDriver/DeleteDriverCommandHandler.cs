using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Drivers.Commands.DeleteDriver
{
    /// <summary>Soft delete: geçmiş puantajlar raporlarda görünmeye devam eder.</summary>
    public class DeleteDriverCommandHandler : IRequestHandler<DeleteDriverCommand>
    {
        private readonly IDriverRepository _driverRepository;
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteDriverCommandHandler(IDriverRepository driverRepository, IUserRepository userRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _driverRepository = driverRepository;
            _userRepository = userRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteDriverCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var driver = await _driverRepository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(Driver), request.Id);
            if (driver.UserId is { } userId && await _userRepository.GetByIdAsync(userId, cancellationToken) is { } user)
                _userRepository.Delete(user);
            _driverRepository.Delete(driver);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
