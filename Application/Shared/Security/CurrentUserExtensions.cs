using Application.Abstractions.Services;
using Application.Exceptions;
using Domain.Enums;

namespace Application.Shared.Security
{
    public static class CurrentUserExtensions
    {
        public static Guid RequireCompanyId(this ICurrentUserService user) =>
            user.CompanyId ?? throw new UnauthorizedException();

        public static bool IsManager(this ICurrentUserService user) =>
            user.Role is UserRole.Owner or UserRole.Manager;

        public static bool IsDriver(this ICurrentUserService user) => user.Role == UserRole.Driver;

        public static void EnsureManager(this ICurrentUserService user)
        {
            if (!user.IsManager()) throw new ForbiddenAccessException();
        }

        public static void EnsureOwner(this ICurrentUserService user)
        {
            if (user.Role != UserRole.Owner) throw new ForbiddenAccessException("Bu işlemi sadece şirket sahibi yapabilir.");
        }

        public static Guid RequireDriverId(this ICurrentUserService user) =>
            user.DriverId ?? throw new ForbiddenAccessException("Hesabınız bir operatör kartına bağlı değil.");

        /// <summary>
        /// Operatör ise sadece kendi DriverId'sini döner (filtre zorunlu); yönetici ise istenen filtreyi aynen döner.
        /// </summary>
        public static Guid? ScopeDriverFilter(this ICurrentUserService user, Guid? requestedDriverId) =>
            user.IsManager() ? requestedDriverId : user.RequireDriverId();
    }
}
