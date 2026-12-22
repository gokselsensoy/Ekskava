using Domain.Enums;
using Domain.Exceptions;
using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>
    /// Bir hesabın bir şirketteki üyeliği: rolü, operatörse bağlı olduğu operatör kartı ve o şirkette aktif olup olmadığı.
    /// Pasife alma / çıkarma yalnızca ilgili şirketi etkiler; kişinin diğer şirketlerdeki erişimi sürer.
    /// </summary>
    public class CompanyMember : FullAuditedEntity, IAggregateRoot, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public Guid UserId { get; private set; }
        public UserRole Role { get; private set; }
        public Guid? DriverId { get; private set; }
        /// <summary>Bu şirkete son giriş; birden fazla şirketi olan kişi en son kullandığı şirketle başlar.</summary>
        public DateTime? LastLoginAt { get; private set; }

        private CompanyMember() { }

        public static CompanyMember CreateManager(Guid companyId, Guid userId, UserRole role)
        {
            if (role == UserRole.Driver) throw new BusinessRuleException("Operatör hesabı bir operatör kartına bağlı olmalıdır.");
            return new CompanyMember { Id = Guid.NewGuid(), CompanyId = companyId, UserId = userId, Role = role };
        }

        public static CompanyMember CreateOperator(Driver driver, Guid userId)
        {
            driver.LinkUser(userId);
            return new CompanyMember { Id = Guid.NewGuid(), CompanyId = driver.CompanyId, UserId = userId, Role = UserRole.Driver, DriverId = driver.Id, IsActive = driver.IsActive };
        }

        public void ChangeRole(UserRole role)
        {
            if (Role == role) return;
            if (Role == UserRole.Driver) throw new BusinessRuleException("Operatör kullanıcısının rolü değiştirilemez.");
            if (role == UserRole.Driver) throw new BusinessRuleException("Yönetici kullanıcı operatöre çevrilemez; operatör kartından hesap açın.");
            Role = role;
        }

        public void SetActive(bool isActive) => IsActive = isActive;

        public void RecordLogin() => LastLoginAt = DateTime.UtcNow;
    }
}
