using Domain.Enums;

namespace Application.Abstractions.Services
{
    public interface ICurrentUserService
    {
        Guid UserId { get; }
        Guid? CompanyId { get; }
        UserRole? Role { get; }
        /// <summary>Kullanıcı operatör ise bağlı olduğu operatör kartı.</summary>
        Guid? DriverId { get; }
        bool IsAuthenticated { get; }
    }
}
