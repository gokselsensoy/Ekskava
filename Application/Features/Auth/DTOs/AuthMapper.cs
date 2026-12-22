using Domain.Entities;

namespace Application.Features.Auth.DTOs
{
    internal static class AuthMapper
    {
        public static CurrentUserDto ToDto(User user, Company company) => new()
        {
            UserId = user.Id,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            Email = user.Email,
            Role = user.Role.ToString(),
            DriverId = user.DriverId,
            CompanyId = company.Id,
            CompanyName = company.Name,
            MustChangePassword = user.MustChangePassword,
            ShowEarningsToDrivers = company.ShowEarningsToDrivers
        };
    }
}
