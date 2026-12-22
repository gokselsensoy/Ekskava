using Application.Abstractions.Services;
using Domain.Entities;
using Integration.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Integration.Services
{
    public class JwtTokenService : IJwtTokenService
    {
        private readonly JwtSettings _settings;

        public JwtTokenService(IOptions<JwtSettings> settings)
        {
            _settings = settings.Value;
        }

        public (string Token, DateTime ExpiresAt) CreateToken(User user, CompanyMember member)
        {
            var claims = new List<Claim>
            {
                new(CurrentUserService.UserIdClaim, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(CurrentUserService.CompanyIdClaim, member.CompanyId.ToString()),
                new(ClaimTypes.Role, member.Role.ToString()),
                new(ClaimTypes.Name, user.FullName)
            };
            if (member.DriverId is { } driverId) claims.Add(new Claim(CurrentUserService.DriverIdClaim, driverId.ToString()));

            var expires = DateTime.UtcNow.AddDays(_settings.ExpiryDays);
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
            var token = new JwtSecurityToken(_settings.Issuer, _settings.Audience, claims, DateTime.UtcNow, expires,
                new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

            return (new JwtSecurityTokenHandler().WriteToken(token), expires);
        }
    }
}
