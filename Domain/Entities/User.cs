using Domain.Exceptions;
using Domain.SeedWork;
using System.Text.RegularExpressions;

namespace Domain.Entities
{
    /// <summary>
    /// Giriş hesabı. Sistem genelinde tektir ve bir şirkete ait değildir; hangi şirkette hangi rolde
    /// çalıştığı <see cref="CompanyMember"/> ile tutulur. Böylece aynı operatör birden fazla patronla çalışabilir.
    /// - Patron / yönetici hesabı: e-posta ile giriş yapar, kullanıcı adı yoktur.
    /// - Operatör hesabı: yalnızca kullanıcı adı ile giriş yapar; e-posta hesabı tanımak içindir.
    /// </summary>
    public partial class User : FullAuditedEntity, IAggregateRoot
    {
        public string FullName { get; private set; } = default!;
        /// <summary>Sistem genelinde benzersiz.</summary>
        public string Email { get; private set; } = default!;
        /// <summary>Yalnızca operatörlerde dolu; sistem genelinde benzersiz.</summary>
        public string? Username { get; private set; }
        public string PasswordHash { get; private set; } = default!;
        public bool MustChangePassword { get; private set; }

        public bool IsOperatorAccount => Username is not null;

        private User() { }

        public static User CreateManager(string fullName, string email, string passwordHash, bool mustChangePassword) =>
            Create(fullName, email, null, passwordHash, mustChangePassword);

        public static User CreateOperator(string fullName, string email, string username, string passwordHash) =>
            Create(fullName, email, NormalizeUsername(username), passwordHash, mustChangePassword: true);

        private static User Create(string fullName, string email, string? username, string passwordHash, bool mustChangePassword)
        {
            var user = new User { Id = Guid.NewGuid(), Username = username, PasswordHash = passwordHash, MustChangePassword = mustChangePassword };
            user.Rename(fullName);
            user.ChangeEmail(email);
            return user;
        }

        public static string NormalizeEmail(string? email)
        {
            var value = (email ?? string.Empty).Trim().ToLowerInvariant();
            if (value.Length > 200 || !EmailPattern().IsMatch(value)) throw new BusinessRuleException("Geçerli bir e-posta adresi girin.");
            return value;
        }

        /// <summary>Küçük harfe çevirir, Türkçe harfleri sadeleştirir (telefon klavyesi "Mehmet" yazsa da giriş çalışır).</summary>
        public static string NormalizeUsername(string? username)
        {
            var chars = (username ?? string.Empty).Trim().Select(c => c switch
            {
                'ı' or 'I' or 'İ' => 'i',
                'ş' or 'Ş' => 's',
                'ğ' or 'Ğ' => 'g',
                'ü' or 'Ü' => 'u',
                'ö' or 'Ö' => 'o',
                'ç' or 'Ç' => 'c',
                _ => char.ToLowerInvariant(c)
            });
            var value = string.Concat(chars);
            if (!UsernamePattern().IsMatch(value))
                throw new BusinessRuleException("Kullanıcı adı 3-30 karakter olmalı; yalnızca harf, rakam, nokta, tire ve alt çizgi içerebilir.");
            return value;
        }

        public void Rename(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) throw new BusinessRuleException("Ad soyad boş olamaz.");
            FullName = fullName.Trim();
        }

        public void ChangeEmail(string email) => Email = NormalizeEmail(email);

        public void ChangeUsername(string username)
        {
            if (!IsOperatorAccount) throw new BusinessRuleException("Patron ve yönetici hesapları e-posta ile giriş yapar.");
            Username = NormalizeUsername(username);
        }

        public void ChangePassword(string newPasswordHash, bool mustChangeOnNextLogin = false)
        {
            PasswordHash = newPasswordHash;
            MustChangePassword = mustChangeOnNextLogin;
        }

        [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s.]+$")]
        private static partial Regex EmailPattern();

        [GeneratedRegex(@"^[a-z0-9._-]{3,30}$")]
        private static partial Regex UsernamePattern();
    }
}
