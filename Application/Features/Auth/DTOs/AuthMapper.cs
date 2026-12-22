using Application.Abstractions.Services;
using Domain.Entities;
using Domain.Repositories;

namespace Application.Features.Auth.DTOs
{
    internal static class AuthMapper
    {
        public static CurrentUserDto ToDto(User user, UserMembership current, IEnumerable<UserMembership> all) => new()
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Username = user.Username,
            Role = current.Member.Role.ToString(),
            DriverId = current.Member.DriverId,
            CompanyId = current.Company.Id,
            CompanyName = current.Company.Name,
            Companies = all.Select(m => new CompanyOptionDto(m.Company.Id, m.Company.Name)).OrderBy(c => c.Name).ToList(),
            MustChangePassword = user.MustChangePassword,
            ShowEarningsToDrivers = current.Company.ShowEarningsToDrivers
        };

        /// <summary>Seçilen şirket için oturum açar.</summary>
        public static AuthResponse SignIn(this IJwtTokenService jwt, User user, UserMembership current, IEnumerable<UserMembership> all)
        {
            current.Member.RecordLogin();
            var (token, expiresAt) = jwt.CreateToken(user, current.Member);
            return new AuthResponse { Token = token, ExpiresAt = expiresAt, User = ToDto(user, current, all) };
        }
    }
}
