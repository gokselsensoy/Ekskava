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
        private readonly ICompanyMemberRepository _memberRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateDriverCommandHandler(IDriverRepository driverRepository, ICompanyMemberRepository memberRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _driverRepository = driverRepository;
            _memberRepository = memberRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateDriverCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var driver = await _driverRepository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(Driver), request.Id);
            driver.Update(request.FullName, request.EmploymentType, request.SubcontractorName,
                request.LicenseInfo, request.LicenseExpiryDate, request.Notes);
            driver.IsActive = request.IsActive;

            // Pasife alınan operatör bu şirkete giriş de yapamasın.
            if (driver.UserId is { } userId && await _memberRepository.GetInCurrentCompanyAsync(userId, cancellationToken) is { } member)
                member.SetActive(request.IsActive);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
