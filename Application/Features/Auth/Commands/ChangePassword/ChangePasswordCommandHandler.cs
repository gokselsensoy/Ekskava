using Application.Abstractions.Services;
using Application.Exceptions;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Auth.Commands.ChangePassword
{
    public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand>
    {
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IUnitOfWork _unitOfWork;

        public ChangePasswordCommandHandler(IUserRepository userRepository, ICurrentUserService currentUser, IPasswordHasher passwordHasher, IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _currentUser = currentUser;
            _passwordHasher = passwordHasher;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetByIdAsync(_currentUser.UserId, cancellationToken) ?? throw new UnauthorizedException();
            if (!_passwordHasher.Verify(user.PasswordHash, request.CurrentPassword))
                throw new BusinessRuleException("Mevcut şifre hatalı.");
            user.ChangePassword(_passwordHasher.Hash(request.NewPassword));
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
