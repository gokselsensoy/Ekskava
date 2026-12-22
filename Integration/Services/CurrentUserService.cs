using Application.Abstractions.Services;
using Domain.Enums;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Integration.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        public const string UserIdClaim = "uid";
        public const string CompanyIdClaim = "company_id";
        public const string DriverIdClaim = "driver_id";

        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

        public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

        public Guid UserId
        {
            get
            {
                var idClaim = User?.FindFirst(UserIdClaim)?.Value ?? User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                return Guid.TryParse(idClaim, out var guid) ? guid : Guid.Empty;
            }
        }

        public Guid? CompanyId => Guid.TryParse(User?.FindFirst(CompanyIdClaim)?.Value, out var guid) ? guid : null;

        public Guid? DriverId => Guid.TryParse(User?.FindFirst(DriverIdClaim)?.Value, out var guid) ? guid : null;

        public UserRole? Role => Enum.TryParse<UserRole>(User?.FindFirst(ClaimTypes.Role)?.Value, out var role) ? role : null;
    }
}
