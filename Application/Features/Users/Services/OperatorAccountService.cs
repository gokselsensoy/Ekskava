using Application.Abstractions.Services;
using Application.Features.Users.DTOs;
using Application.Shared.Security;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Repositories;

namespace Application.Features.Users.Services
{
    /// <summary>
    /// Operatör kartına giriş hesabı bağlar. E-posta sistemde yoksa yeni hesap açılır (kullanıcı adı ve ilk şifreyi patron belirler);
    /// varsa kişinin mevcut hesabı şirkete bağlanır ve şifresine dokunulmaz.
    /// </summary>
    public class OperatorAccountService
    {
        private readonly IUserRepository _userRepository;
        private readonly ICompanyMemberRepository _memberRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IPasswordHasher _passwordHasher;

        public OperatorAccountService(IUserRepository userRepository, ICompanyMemberRepository memberRepository, ICurrentUserService currentUser, IPasswordHasher passwordHasher)
        {
            _userRepository = userRepository;
            _memberRepository = memberRepository;
            _currentUser = currentUser;
            _passwordHasher = passwordHasher;
        }

        public async Task<OperatorEmailStatus> CheckAsync(string email, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetByEmailAsync(User.NormalizeEmail(email), cancellationToken);
            return await StatusOfAsync(user, cancellationToken);
        }

        public async Task<User> AttachAsync(Driver driver, OperatorAccountInput input, CancellationToken cancellationToken)
        {
            var email = User.NormalizeEmail(input.Email);
            var user = await _userRepository.GetByEmailAsync(email, cancellationToken);

            switch (await StatusOfAsync(user, cancellationToken))
            {
                case OperatorEmailStatus.NotAvailable:
                    throw new BusinessRuleException("Bu e-posta bir patron veya yönetici hesabında kullanılıyor. Operatör için başka bir e-posta girin.");
                case OperatorEmailStatus.AlreadyMember:
                    throw new BusinessRuleException("Bu e-posta zaten şirketinizdeki bir operatörün hesabında kayıtlı.");
                case OperatorEmailStatus.Existing:
                    if (!string.IsNullOrEmpty(input.Password))
                        throw new BusinessRuleException("Bu e-postanın zaten bir hesabı var; şifresi değiştirilemez. Şifre girmeden hesabı bağlayın.");
                    break;
                default:
                    if (string.IsNullOrEmpty(input.Password) || input.Password.Length < 6)
                        throw new BusinessRuleException("Şifre en az 6 karakter olmalıdır.");
                    var username = User.NormalizeUsername(input.Username);
                    await EnsureUsernameFreeAsync(username, null, cancellationToken);
                    user = User.CreateOperator(driver.FullName, email, username, _passwordHasher.Hash(input.Password));
                    _userRepository.Add(user);
                    break;
            }

            _memberRepository.Add(CompanyMember.CreateOperator(driver, user!.Id));
            return user;
        }

        public async Task EnsureUsernameFreeAsync(string normalizedUsername, Guid? exceptUserId, CancellationToken cancellationToken)
        {
            var other = await _userRepository.GetByUsernameAsync(normalizedUsername, cancellationToken);
            if (other is not null && other.Id != exceptUserId)
                throw new BusinessRuleException($"\"{normalizedUsername}\" kullanıcı adı alınmış. Başka bir kullanıcı adı deneyin.");
        }

        private async Task<OperatorEmailStatus> StatusOfAsync(User? user, CancellationToken cancellationToken)
        {
            _currentUser.EnsureManager();
            if (user is null) return OperatorEmailStatus.New;
            if (await _memberRepository.GetInCurrentCompanyAsync(user.Id, cancellationToken) is not null) return OperatorEmailStatus.AlreadyMember;
            return user.IsOperatorAccount ? OperatorEmailStatus.Existing : OperatorEmailStatus.NotAvailable;
        }
    }
}
