using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Users.Services;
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
        private readonly ICompanyMemberRepository _memberRepository;
        private readonly OperatorAccountService _operatorAccounts;
        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public UpdateUserCommandHandler(IUserRepository userRepository, ICompanyMemberRepository memberRepository, OperatorAccountService operatorAccounts,
            ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _memberRepository = memberRepository;
            _operatorAccounts = operatorAccounts;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(UpdateUserCommand request, CancellationToken cancellationToken)
        {
            // Hesaplar şirketlerden bağımsızdır; yetki her zaman bu şirketteki üyelik üzerinden aranır.
            var member = await _memberRepository.GetInCurrentCompanyAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(User), request.Id);
            if (member.Role == UserRole.Driver) _currentUser.EnsureManager(); else _currentUser.EnsureOwner();
            if (member.UserId == _currentUser.UserId && (!request.IsActive || request.Role != member.Role))
                throw new BusinessRuleException("Kendi hesabınızın rolünü veya durumunu değiştiremezsiniz.");
            var user = await _userRepository.GetByIdAsync(member.UserId, cancellationToken) ?? throw new NotFoundException(nameof(User), request.Id);

            member.ChangeRole(request.Role);
            member.SetActive(request.IsActive);

            var email = User.NormalizeEmail(request.Email);
            var username = user.IsOperatorAccount ? User.NormalizeUsername(request.Username) : null;
            if (email != user.Email || username != user.Username)
            {
                if (await _memberRepository.IsMemberElsewhereAsync(user.Id, member.CompanyId, cancellationToken))
                    throw new BusinessRuleException("Bu hesap başka bir şirkete de bağlı; e-postası ve kullanıcı adı değiştirilemez.");
                if (email != user.Email && await _userRepository.GetByEmailAsync(email, cancellationToken) is not null)
                    throw new BusinessRuleException("Bu e-posta ile kayıtlı bir hesap zaten var.");
                if (username is not null) await _operatorAccounts.EnsureUsernameFreeAsync(username, user.Id, cancellationToken);
                user.ChangeEmail(email);
                if (username is not null) user.ChangeUsername(username);
            }
            if (!user.IsOperatorAccount) user.Rename(request.FullName!);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
