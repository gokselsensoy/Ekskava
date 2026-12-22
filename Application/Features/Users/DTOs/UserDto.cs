namespace Application.Features.Users.DTOs
{
    public class UserDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = default!;
        public string Email { get; set; } = default!;
        /// <summary>Yalnızca operatörlerde dolu.</summary>
        public string? Username { get; set; }
        public string Role { get; set; } = default!;
        public Guid? DriverId { get; set; }
        public bool IsActive { get; set; }
        /// <summary>Hesap başka bir şirkete de bağlı: şifresi, e-postası ve kullanıcı adı buradan değiştirilemez.</summary>
        public bool IsShared { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>Operatör eklerken e-postanın durumu.</summary>
    public enum OperatorEmailStatus
    {
        /// <summary>Hesap yok: kullanıcı adı ve ilk şifre belirlenir.</summary>
        New = 1,
        /// <summary>Operatör hesabı var: yalnızca bağlanır, şifre belirlenemez.</summary>
        Existing = 2,
        /// <summary>Bu hesap zaten bu şirkette.</summary>
        AlreadyMember = 3,
        /// <summary>E-posta bir patron / yönetici hesabına ait.</summary>
        NotAvailable = 4
    }

    public record OperatorEmailCheckDto(OperatorEmailStatus Status);

    /// <summary>Operatöre açılacak / bağlanacak hesap. Mevcut hesaba bağlarken yalnızca e-posta verilir.</summary>
    public class OperatorAccountInput
    {
        public string Email { get; set; } = default!;
        public string? Username { get; set; }
        public string? Password { get; set; }
    }
}
