using Domain.Entities;

namespace Application.Abstractions.Services
{
    public interface IJwtTokenService
    {
        (string Token, DateTime ExpiresAt) CreateToken(User user, CompanyMember member);
    }
}
