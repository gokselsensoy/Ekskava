using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Users.Commands.UpdateUser
{
    public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand>
    {
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateUserCommandHandler(IUserRepository userRepository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateUserCommand request, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(User), request.Id);
            if (user.Role == UserRole.Driver) _currentUser.EnsureManager(); else _currentUser.EnsureOwner();
            if (user.Id == _currentUser.UserId && (!request.IsActive || request.Role != user.Role))
                throw new BusinessRuleException("Kendi hesabınızın rolünü veya durumunu değiştiremezsiniz.");

            user.Update(request.FullName, request.Email, request.Role);
            user.SetActive(request.IsActive);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
