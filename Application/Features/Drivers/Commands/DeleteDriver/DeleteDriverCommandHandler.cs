using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Drivers.Commands.DeleteDriver
{
    /// <summary>
    /// Soft delete: geçmiş puantajlar raporlarda görünmeye devam eder. Operatörün giriş hesabı silinmez,
    /// yalnızca bu şirketle bağı kesilir (başka şirkette de çalışıyor olabilir).
    /// </summary>
    public class DeleteDriverCommandHandler : IRequestHandler<DeleteDriverCommand>
    {
        private readonly IDriverRepository _driverRepository;
        private readonly ICompanyMemberRepository _memberRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public DeleteDriverCommandHandler(IDriverRepository driverRepository, ICompanyMemberRepository memberRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _driverRepository = driverRepository;
            _memberRepository = memberRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(DeleteDriverCommand request, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            var driver = await _driverRepository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(Driver), request.Id);
            if (driver.UserId is { } userId && await _memberRepository.GetInCurrentCompanyAsync(userId, cancellationToken) is { } member)
                _memberRepository.Delete(member);
            _driverRepository.Delete(driver);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
