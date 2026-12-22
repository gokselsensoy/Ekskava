using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    public class User : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public string FullName { get; private set; } = default!;
        /// <summary>Giriş telefon numarası ile yapılır (operatörler için en pratik yöntem).</summary>
        public string PhoneNumber { get; private set; } = default!;
        public string? Email { get; private set; }
        public string PasswordHash { get; private set; } = default!;
        public UserRole Role { get; private set; }
        /// <summary>Rolü Driver olan kullanıcının bağlı olduğu operatör kartı.</summary>
        public Guid? DriverId { get; private set; }
        public DateTime? LastLoginAt { get; private set; }
        public bool MustChangePassword { get; private set; }

        private User() { }

        public static User Create(Guid companyId, string fullName, string phoneNumber, string? email, string passwordHash, UserRole role, Guid? driverId, bool mustChangePassword)
        {
            if (companyId == Guid.Empty) throw new BusinessRuleException("Şirket bilgisi boş olamaz.");
            if (string.IsNullOrWhiteSpace(fullName)) throw new BusinessRuleException("Ad soyad boş olamaz.");
            if (role == UserRole.Driver && driverId is null) throw new BusinessRuleException("Operatör kullanıcısı bir operatör kartına bağlı olmalıdır.");

            return new User
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                FullName = fullName.Trim(),
                PhoneNumber = NormalizePhone(phoneNumber),
                Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
                PasswordHash = passwordHash,
                Role = role,
                DriverId = role == UserRole.Driver ? driverId : null,
                MustChangePassword = mustChangePassword
            };
        }

        /// <summary>Telefonu sadece rakamlardan oluşan, başında 0 olmayan 10 hane formatına çevirir (5XXXXXXXXX).</summary>
        public static string NormalizePhone(string phone)
        {
            var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
            if (digits.StartsWith("90") && digits.Length == 12) digits = digits[2..];
            if (digits.StartsWith("0") && digits.Length == 11) digits = digits[1..];
            if (digits.Length != 10) throw new BusinessRuleException("Telefon numarası 10 haneli olmalıdır (5XX XXX XX XX).");
            return digits;
        }

        public void ChangePassword(string newPasswordHash, bool mustChangeOnNextLogin = false)
        {
            PasswordHash = newPasswordHash;
            MustChangePassword = mustChangeOnNextLogin;
        }

        public void Update(string fullName, string? email, UserRole role)
        {
            if (string.IsNullOrWhiteSpace(fullName)) throw new BusinessRuleException("Ad soyad boş olamaz.");
            if (Role == UserRole.Driver && role != UserRole.Driver) throw new BusinessRuleException("Operatör kullanıcısının rolü değiştirilemez.");
            if (Role != UserRole.Driver && role == UserRole.Driver) throw new BusinessRuleException("Yönetici kullanıcı operatöre çevrilemez; operatör kartından hesap açın.");
            FullName = fullName.Trim();
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
            Role = role;
        }

        public void SetActive(bool isActive) => IsActive = isActive;

        public void RecordLogin() => LastLoginAt = DateTime.UtcNow;
    }
}
