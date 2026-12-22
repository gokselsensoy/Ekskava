using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Repositories;
using Domain.SeedWork;
using MediatR;

namespace Application.Features.Users.Commands.ResetUserPassword
{
    public class ResetUserPasswordCommandHandler : IRequestHandler<ResetUserPasswordCommand>
    {
        private readonly IUserRepository _userRepository;
        private readonly ICompanyMemberRepository _memberRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IUnitOfWork _unitOfWork;

        public ResetUserPasswordCommandHandler(IUserRepository userRepository, ICompanyMemberRepository memberRepository, ICurrentUserService currentUser, IPasswordHasher passwordHasher, IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _memberRepository = memberRepository;
            _currentUser = currentUser;
            _passwordHasher = passwordHasher;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(ResetUserPasswordCommand request, CancellationToken cancellationToken)
        {
            var member = await _memberRepository.GetInCurrentCompanyAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(User), request.Id);
            if (member.Role == UserRole.Driver) _currentUser.EnsureManager(); else _currentUser.EnsureOwner();
            // Aksi halde bir patron, şifreyi değiştirip operatörün diğer şirketteki verisine girebilirdi.
            if (await _memberRepository.IsMemberElsewhereAsync(member.UserId, member.CompanyId, cancellationToken))
                throw new BusinessRuleException("Bu hesap başka bir şirkete de bağlı; şifresini yalnızca kendisi değiştirebilir.");
            var user = await _userRepository.GetByIdAsync(member.UserId, cancellationToken) ?? throw new NotFoundException(nameof(User), request.Id);
            user.ChangePassword(_passwordHasher.Hash(request.NewPassword), mustChangeOnNextLogin: true);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
